using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class ResellerService
{
    private const byte LedgerCurrencySilk = 1;
    private const short LedgerReasonResellerTransfer = 11;

    private readonly IAccountRepository _accountRepo;
    private readonly IPortalRepository _portalRepo;
    private readonly IShardRepository _shardRepo;
    private readonly IVanguardRepository _vanguardRepo;

    public ResellerService(
        IAccountRepository accountRepo,
        IPortalRepository portalRepo,
        IShardRepository shardRepo,
        IVanguardRepository vanguardRepo)
    {
        _accountRepo = accountRepo;
        _portalRepo = portalRepo;
        _shardRepo = shardRepo;
        _vanguardRepo = vanguardRepo;
    }

    public async Task<ApiResult<object>> TransferSilkAsync(int resellerJid, ResellerAddSilkRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.CharName))
            return ApiResult<object>.Fail("Target character name is required.");

        if (req.Amount <= 0 || req.Amount > 1_000_000)
            return ApiResult<object>.Fail("Silk amount must be strictly greater than 0 and at most 1,000,000.");

        var reseller = await _accountRepo.GetByJidAsync(resellerJid, ct);
        if (reseller is null)
            return ApiResult<object>.Fail("Reseller account not found.");

        if (reseller.Role is not ("Reseller" or "Admin"))
            return ApiResult<object>.Fail("Account is not authorized as a reseller.");

        var targetChar = await _shardRepo.FindCharacterByNameAsync(req.CharName.Trim(), ct);
        if (targetChar is null)
            return ApiResult<object>.Fail("Target character not found.");

        var targetUser = await _accountRepo.GetByJidAsync(targetChar.UserJid, ct);
        if (targetUser is null)
            return ApiResult<object>.Fail("Target account not found.");

        // Non-admin resellers deduct from their own silk balance
        if (reseller.Role == "Reseller")
        {
            if (reseller.SilkOwn < req.Amount)
                return ApiResult<object>.Fail("Insufficient reseller Silk balance.");

            await _accountRepo.AddSilkAsync(reseller.Jid, -req.Amount, 0, reason: 2, ct);
        }

        var before = targetUser.SilkOwn;
        var after = await _accountRepo.AddSilkAsync(targetUser.Jid, req.Amount, 0, reason: 1, ct);

        if (targetUser.PortalJid > 0)
            await _portalRepo.LogSilkChangeAsync(targetUser.PortalJid, req.Amount, after, silkType: 3, sellingTypeId: 2, ct);

        await _vanguardRepo.RecordResellerTransferAsync(
            resellerJid,
            targetUser.Jid,
            targetChar.CharName,
            req.Amount,
            req.Note,
            ct);

        await _vanguardRepo.RecordEconomyLedgerAsync(
            userJid: targetUser.Jid,
            charId: targetChar.CharId,
            currencyKind: LedgerCurrencySilk,
            delta: req.Amount,
            balanceBefore: before,
            balanceAfter: after,
            reasonCode: LedgerReasonResellerTransfer,
            featureCode: "reseller",
            refId: resellerJid,
            performedBy: reseller.Username,
            ct: ct);

        return ApiResult<object>.Ok(new
        {
            targetCharName = targetChar.CharName,
            amount = req.Amount,
            targetBalance = after
        }, $"Transferred {req.Amount} Silk to {targetChar.CharName}.");
    }

    public Task<PagedResult<ResellerTransferLog>> GetLogsAsync(int? resellerJid, int page, int pageSize, CancellationToken ct = default) =>
        _vanguardRepo.GetResellerLogsAsync(resellerJid, page, pageSize, ct);

    public Task<IReadOnlyList<CharacterBasicRow>> SearchCharactersAsync(string query, int limit = 20, CancellationToken ct = default) =>
        _shardRepo.SearchCharactersAsync(query, limit, ct);
}
