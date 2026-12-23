using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class VoteService
{
    private const byte LedgerCurrencySilk = 1;
    private const short LedgerReasonVote = 12;

    private readonly IVanguardRepository _vanguardRepo;
    private readonly IAccountRepository _accountRepo;
    private readonly IPortalRepository _portalRepo;
    private readonly VeyraOptions _options;

    public VoteService(
        IVanguardRepository vanguardRepo,
        IAccountRepository accountRepo,
        IPortalRepository portalRepo,
        IOptions<VeyraOptions> options)
    {
        _vanguardRepo = vanguardRepo;
        _accountRepo = accountRepo;
        _portalRepo = portalRepo;
        _options = options.Value;
    }

    public Task<IReadOnlyList<VoteSiteStatus>> GetSitesAsync(int? userJid, CancellationToken ct = default) =>
        _vanguardRepo.GetVoteSitesForUserAsync(userJid, ct);

    public async Task<ApiResult<object>> SubmitVoteAsync(int userJid, string siteCode, string clientIp, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(siteCode))
            return ApiResult<object>.Fail("Vote site code is required.");

        var site = await _vanguardRepo.GetVoteSiteByCodeAsync(siteCode.Trim(), ct);
        if (site is null || !site.IsEnabled)
            return ApiResult<object>.Fail("Vote site not found or disabled.");

        var nextAllowed = await _vanguardRepo.GetLastVoteNextAtAsync(userJid, site.SiteCode, ct);
        if (nextAllowed.HasValue && nextAllowed.Value > DateTime.UtcNow)
            return ApiResult<object>.Fail($"You can vote again at {nextAllowed.Value:u}.");

        var redirectUrl = BuildVoteRedirectUrl(site, userJid);
        return ApiResult<object>.Ok(new
        {
            siteCode = site.SiteCode,
            voteUrl = redirectUrl,
            rewardSilk = site.RewardSilk,
            cooldownHours = site.CooldownHours
        });
    }

    public async Task<ApiResult<object>> ProcessPostbackAsync(string siteCode, IDictionary<string, string> query, string sourceIp, CancellationToken ct = default)
    {
        var site = await _vanguardRepo.GetVoteSiteByCodeAsync(siteCode.Trim(), ct);
        if (site is null || !site.IsEnabled)
            return ApiResult<object>.Fail("Vote site not found.");

        if (_options.TrustPostbackSourceIp)
        {
            var allowed = await _vanguardRepo.IsVotePostbackSourceAllowedAsync(site.SiteCode, sourceIp, ct);
            if (!allowed)
                return ApiResult<object>.Fail("Unauthorized postback source IP.");
        }

        var paramName = string.IsNullOrWhiteSpace(site.PostbackParameter) ? "custom" : site.PostbackParameter;
        if (!query.TryGetValue(paramName, out var userIdentifier) || string.IsNullOrWhiteSpace(userIdentifier))
        {
            query.TryGetValue("custom", out userIdentifier);
        }

        if (string.IsNullOrWhiteSpace(userIdentifier) || !int.TryParse(userIdentifier, out var userJid) || userJid <= 0)
            return ApiResult<object>.Fail("Invalid user identifier in postback.");

        var nextAllowed = await _vanguardRepo.GetLastVoteNextAtAsync(userJid, site.SiteCode, ct);
        if (nextAllowed.HasValue && nextAllowed.Value > DateTime.UtcNow)
            return ApiResult<object>.Ok(new { credited = false, reason = "cooldown_active" });

        var reward = Math.Max(0, site.RewardSilk);
        var ipHash = SecurityHelpers.HashIpAddress(sourceIp);
        var transferId = Guid.NewGuid();

        await _vanguardRepo.RecordVoteAsync(userJid, site.SiteCode, ipHash, Math.Max(1, site.CooldownHours), transferId, ct);

        if (reward > 0)
        {
            var user = await _accountRepo.GetByJidAsync(userJid, ct);
            var before = user?.SilkOwn ?? 0;
            var after = await _accountRepo.AddSilkAsync(userJid, reward, 0, reason: 1, ct);
            if (user is not null && user.PortalJid > 0)
                await _portalRepo.LogSilkChangeAsync(user.PortalJid, reward, after, silkType: 3, sellingTypeId: 2, ct);

            await _vanguardRepo.RecordEconomyLedgerAsync(
                userJid: userJid,
                charId: null,
                currencyKind: LedgerCurrencySilk,
                delta: reward,
                balanceBefore: before,
                balanceAfter: after,
                reasonCode: LedgerReasonVote,
                featureCode: $"vote:{site.SiteCode}",
                refId: 0,
                performedBy: site.SiteCode,
                ct: ct);
        }

        return ApiResult<object>.Ok(new { credited = true, rewardSilk = reward });
    }

    private static string BuildVoteRedirectUrl(VoteSiteRow site, int userJid)
    {
        var sep = site.VoteUrl.Contains('?') ? '&' : '?';
        var paramName = string.IsNullOrWhiteSpace(site.PostbackParameter) ? "custom" : site.PostbackParameter;
        return $"{site.VoteUrl}{sep}{Uri.EscapeDataString(paramName)}={userJid}";
    }
}
