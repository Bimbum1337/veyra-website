using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class DonationService
{
    private const byte LedgerCurrencySilk = 1;
    private const short LedgerReasonDonation = 10;

    private readonly IVanguardRepository _vanguardRepo;
    private readonly IAccountRepository _accountRepo;
    private readonly IPortalRepository _portalRepo;
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly VeyraOptions _options;
    private readonly ILogger<DonationService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public DonationService(
        IVanguardRepository vanguardRepo,
        IAccountRepository accountRepo,
        IPortalRepository portalRepo,
        IPaymentGatewayFactory gatewayFactory,
        IOptions<VeyraOptions> options,
        ILogger<DonationService> logger)
    {
        _vanguardRepo = vanguardRepo;
        _accountRepo = accountRepo;
        _portalRepo = portalRepo;
        _gatewayFactory = gatewayFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<object> GetDonationOverviewAsync(int? userJid, CancellationToken ct = default)
    {
        var providers = await _vanguardRepo.GetDonateProvidersAsync(enabledOnly: true, ct);
        var mappedProviders = providers.Select(p => new
        {
            p.ProviderCode,
            p.DisplayName,
            p.SortOrder,
            Packages = ParsePackages(p.PackagesJson)
        }).ToList();

        IReadOnlyList<DonateOrder> orders = userJid.HasValue
            ? await _vanguardRepo.GetDonateOrdersByUserAsync(userJid.Value, 50, ct)
            : [];

        return new { providers = mappedProviders, orders };
    }

    public async Task<ApiResult<DonationInitResult>> InitiateDonationAsync(
        int userJid,
        DonationInitRequest req,
        string apiBaseUrl,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.ProviderCode) || string.IsNullOrWhiteSpace(req.PackageId))
            return ApiResult<DonationInitResult>.Fail("Provider and package are required.");

        var provider = await _vanguardRepo.GetDonateProviderByCodeAsync(req.ProviderCode.Trim().ToLowerInvariant(), ct);
        if (provider is null || !provider.IsEnabled)
            return ApiResult<DonationInitResult>.Fail("Payment provider is not available.");

        var packages = ParsePackages(provider.PackagesJson);
        var package = packages.FirstOrDefault(p => string.Equals(p.Id, req.PackageId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (package is null)
            return ApiResult<DonationInitResult>.Fail("Selected package was not found.");

        if (package.AmountUsd <= 0 || package.Silk <= 0)
            return ApiResult<DonationInitResult>.Fail("Package amount must be strictly greater than zero.");

        var order = new DonateOrder(
            OrderId: Guid.NewGuid(),
            UserJid: userJid,
            ProviderCode: provider.ProviderCode,
            ExternalId: null,
            PackageId: package.Id,
            AmountUsd: package.AmountUsd,
            SilkAmount: package.Silk,
            BonusSilk: Math.Max(0, package.Bonus),
            Status: "Pending",
            CreatedAtUtc: DateTime.UtcNow,
            CompletedAtUtc: null);

        await _vanguardRepo.CreateDonateOrderAsync(order, ct);

        var callbackUrl = $"{apiBaseUrl.TrimEnd('/')}/web/api/donation/callback/{provider.ProviderCode}";
        var returnUrl = $"{_options.FrontendUrl.TrimEnd('/')}/dashboard/donate?order={order.OrderId}";

        var initResult = await _gatewayFactory.InitiateAsync(provider, order, package, callbackUrl, returnUrl, req, ct);

        // E-Pin providers (e.g., MaxiCard / HipoCard) may verify & complete synchronously
        if (string.Equals(initResult.Status, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            var credited = await CompleteOrderIdempotentlyAsync(order.OrderId, initResult.Message, ct);
            return ApiResult<DonationInitResult>.Ok(initResult with { SilkCredited = credited });
        }

        if (string.Equals(initResult.Status, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            await _vanguardRepo.UpdateDonateOrderStatusAsync(order.OrderId, "Failed", null, ct);
            return ApiResult<DonationInitResult>.Fail(initResult.Message ?? "Payment initiation failed.");
        }

        return ApiResult<DonationInitResult>.Ok(initResult);
    }

    public async Task<ApiResult<object>> HandleCallbackOrWebhookAsync(
        string providerCode,
        IDictionary<string, string> queryOrForm,
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken ct = default)
    {
        var provider = await _vanguardRepo.GetDonateProviderByCodeAsync(providerCode.Trim().ToLowerInvariant(), ct);
        if (provider is null)
            return ApiResult<object>.Fail("Unknown payment provider.");

        DonateOrder? order = null;
        if (queryOrForm.TryGetValue("orderId", out var oidStr) ||
            queryOrForm.TryGetValue("custom", out oidStr) ||
            queryOrForm.TryGetValue("invoice_id", out oidStr) ||
            queryOrForm.TryGetValue("merchant_oid", out oidStr))
        {
            if (Guid.TryParse(oidStr, out var parsedOrderId))
                order = await _vanguardRepo.GetDonateOrderByIdAsync(parsedOrderId, ct);
        }

        var verification = await _gatewayFactory.VerifyCallbackAsync(provider, order, queryOrForm, rawBody, headers, ct);
        if (!verification.Success)
        {
            _logger.LogWarning("Donation callback verification failed for provider {Provider}: {Msg}", providerCode, verification.Message);
            return ApiResult<object>.Fail(verification.Message ?? "Callback verification failed.");
        }

        Guid targetOrderId;
        if (order is not null)
        {
            targetOrderId = order.OrderId;
        }
        else if (!string.IsNullOrWhiteSpace(verification.OrderId) && Guid.TryParse(verification.OrderId, out var vOrderId))
        {
            targetOrderId = vOrderId;
        }
        else
        {
            return ApiResult<object>.Fail("Could not resolve order ID from payment callback.");
        }

        var credited = await CompleteOrderIdempotentlyAsync(targetOrderId, verification.ExternalId, ct);
        return ApiResult<object>.Ok(new { orderId = targetOrderId, silkCredited = credited, status = "Completed" });
    }

    /// <summary>
    /// Atomically transitions Pending -> Completed and credits Silk + Bonus into SK_Silk, APH_ChangedSilk, and Economy.Ledger.
    /// </summary>
    public async Task<int> CompleteOrderIdempotentlyAsync(Guid orderId, string? externalId, CancellationToken ct = default)
    {
        var order = await _vanguardRepo.GetDonateOrderByIdAsync(orderId, ct);
        if (order is null || order.SilkAmount <= 0 || order.AmountUsd <= 0)
            return 0;

        // Idempotent atomic DB transition (only succeeds if Status was 'Pending')
        var transitioned = await _vanguardRepo.TryCompleteDonateOrderAsync(orderId, externalId, ct);
        if (!transitioned)
        {
            _logger.LogInformation("Duplicate completion ignored for donate order {OrderId}", orderId);
            return 0;
        }

        var totalSilk = order.SilkAmount + Math.Max(0, order.BonusSilk);
        var user = await _accountRepo.GetByJidAsync(order.UserJid, ct);
        var balanceBefore = user?.SilkOwn ?? 0;

        var remained = await _accountRepo.AddSilkAsync(order.UserJid, totalSilk, 0, reason: 1, ct);
        if (user is not null && user.PortalJid > 0)
        {
            await _portalRepo.LogSilkChangeAsync(user.PortalJid, totalSilk, remained, silkType: 3, sellingTypeId: 2, ct);
        }

        await _vanguardRepo.RecordEconomyLedgerAsync(
            userJid: order.UserJid,
            charId: null,
            currencyKind: LedgerCurrencySilk,
            delta: totalSilk,
            balanceBefore: balanceBefore,
            balanceAfter: remained,
            reasonCode: LedgerReasonDonation,
            featureCode: $"donate:{order.ProviderCode}",
            refId: orderId.GetHashCode(),
            performedBy: order.ProviderCode,
            ct: ct);

        return totalSilk;
    }

    public static IReadOnlyList<DonatePackage> ParsePackages(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<DonatePackage>>(json, JsonOpts) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
