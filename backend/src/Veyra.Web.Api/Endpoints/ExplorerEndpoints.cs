using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;

namespace Veyra.Web.Api.Endpoints;

public static class ExplorerEndpoints
{
    public static RouteGroupBuilder MapExplorerEndpoints(this RouteGroupBuilder api)
    {
        // Grand Bazaar / Consignment (_OpenMarket with SQL OFFSET/FETCH)
        api.MapGet("/consignment/list", async (
            string? search,
            int? degree,
            string? itemType,
            string? category,
            string? sort,
            int? page,
            int? pageSize,
            IShardRepository shard,
            CancellationToken ct) =>
        {
            var result = await shard.GetConsignmentListingsAsync(search, degree, itemType ?? category, sort, page ?? 1, pageSize ?? 24, ct);
            return Results.Ok(ApiResult<object>.Ok(result));
        });

        // Drop Tracker
        api.MapGet("/drop/search", async (
            string? query,
            string? q,
            int? mobId,
            int? limit,
            IShardRepository shard,
            CancellationToken ct) =>
        {
            var searchText = (query ?? q)?.Trim();
            IReadOnlyList<int> refItemIds = [];

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var matched = await shard.SearchRefItemsAsync(searchText, 40, ct);
                refItemIds = matched.Select(m => m.RefItemId).ToList();
                if (refItemIds.Count == 0 && (mobId is null or <= 0))
                    return Results.Ok(ApiResult<object>.Ok(Array.Empty<object>()));
            }

            var drops = await shard.SearchDropsByRefItemIdsAsync(refItemIds, mobId, Math.Clamp(limit ?? 120, 1, 150), ct);
            return Results.Ok(ApiResult<object>.Ok(drops));
        });

        api.MapGet("/drop/mobs", async (string? search, int? limit, IShardRepository shard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await shard.GetDropMobsAsync(search, limit ?? 100, ct))));

        // Live logs from SILKROAD_R_VANGUARD
        api.MapGet("/unique-history", async (string? search, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetKillLogsAsync(killKind: 3, search, page ?? 1, pageSize ?? limit ?? 25, ct))));

        api.MapGet("/pvp-log", async (string? search, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetKillLogsAsync(killKind: 1, search, page ?? 1, pageSize ?? limit ?? 25, ct))));

        api.MapGet("/job-log", async (string? search, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetKillLogsAsync(killKind: 2, search, page ?? 1, pageSize ?? limit ?? 25, ct))));

        api.MapGet("/sox-log", async (string? search, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetSoxDropsAsync(search, page ?? 1, pageSize ?? limit ?? 25, ct))));

        api.MapGet("/global-history", async (string? search, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetGlobalChatsAsync(search, page ?? 1, pageSize ?? limit ?? 30, ct))));

        // PvP Tournament (Vanguard_Events vw_PVP_* — graceful empty snapshot if unavailable)
        api.MapGet("/pvp/tournament", async (ITournamentRepository tournaments, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await tournaments.GetActiveSnapshotAsync(ct))));

        api.MapGet("/pvp/tournament-detail", async (int? id, int? tournamentId, ITournamentRepository tournaments, CancellationToken ct) =>
        {
            var tid = id ?? tournamentId ?? 0;
            if (tid <= 0) return Results.BadRequest(ApiResult<object>.Fail("Valid tournament ID required."));
            return Results.Ok(ApiResult<object>.Ok(await tournaments.GetTournamentDetailAsync(tid, ct)));
        });

        api.MapGet("/pvp/leaderboard", async (int? limit, ITournamentRepository tournaments, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await tournaments.GetLeaderboardAsync(limit ?? 50, ct))));

        api.MapGet("/pvp/history", async (int? limit, ITournamentRepository tournaments, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await tournaments.GetHistoryAsync(limit ?? 30, ct))));

        // Phase 2 expansion endpoints
        api.MapGet("/uniques/board", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetUniqueBoardAsync(ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/alchemy/rates", async (AlchemyRateService alchemySvc, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await alchemySvc.GetRatesAsync(ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/search/quick", async (string? q, QuickSearchService searchSvc, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await searchSvc.SearchAsync(q, ct))));

        return api;
    }
}
