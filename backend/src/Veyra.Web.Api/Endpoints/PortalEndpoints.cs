using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;
using Veyra.Web.Domain.Enums;

namespace Veyra.Web.Api.Endpoints;

public static class PortalEndpoints
{
    public static RouteGroupBuilder MapPortalEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/home", async (
            IAccountRepository accounts,
            IShardRepository shard,
            IVanguardRepository vanguard,
            EventScheduleService scheduleSvc,
            CancellationToken ct) =>
        {
            var settingsTask = vanguard.GetSettingsAsync(ct);
            var onlineTask = shard.GetOnlinePlayerCountAsync(ct);
            var totalAccountsTask = accounts.GetTotalAccountsAsync(ct);
            var totalCharsTask = shard.GetTotalCharacterCountAsync(ct);
            var totalGuildsTask = shard.GetTotalGuildCountAsync(ct);
            var latestNewsTask = vanguard.GetNewsAsync(null, 1, 6, ct);
            var fortressesTask = shard.GetFortressOwnershipAsync(ct);
            var scheduleTask = scheduleSvc.GetScheduleAsync(ct);
            var topPlayersTask = shard.GetRankingsAsync(RankingKind.Level, null, 1, 5, ct);
            var topGuildsTask = shard.GetRankingsAsync(RankingKind.Guild, null, 1, 5, ct);
            var streamsTask = vanguard.GetStreamsAsync(ct);

            await Task.WhenAll(settingsTask, onlineTask, totalAccountsTask, totalCharsTask, totalGuildsTask,
                latestNewsTask, fortressesTask, scheduleTask, topPlayersTask, topGuildsTask, streamsTask);

            return Results.Ok(ApiResult<object>.Ok(new
            {
                serverTime = DateTime.UtcNow,
                settings = settingsTask.Result,
                stats = new
                {
                    onlinePlayers = onlineTask.Result,
                    totalAccounts = totalAccountsTask.Result,
                    totalCharacters = totalCharsTask.Result,
                    totalGuilds = totalGuildsTask.Result,
                },
                news = latestNewsTask.Result.Items,
                fortresses = fortressesTask.Result,
                events = scheduleTask.Result.Take(8),
                topPlayers = topPlayersTask.Result.Items,
                topGuilds = topGuildsTask.Result.Items,
                streams = streamsTask.Result
            }));
        }).CacheOutput("PortalShort");

        api.MapGet("/download", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetDownloadsAsync(ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/news", async (string? category, int? page, int? pageSize, int? limit, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetNewsAsync(category, page ?? 1, pageSize ?? limit ?? 12, ct))));

        api.MapGet("/news/detail", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            var article = await vanguard.GetNewsByIdAsync(id, ct);
            return article is not null
                ? Results.Ok(ApiResult<object>.Ok(article))
                : Results.NotFound(ApiResult<object>.Fail("News article not found."));
        });

        api.MapGet("/news/categories", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetNewsCategoriesAsync(ct))));

        api.MapGet("/pages", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetPagesAsync(activeOnly: true, ct))));

        api.MapGet("/pages/{slug}", async (string slug, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            var page = await vanguard.GetPageBySlugAsync(slug, ct);
            return page is not null
                ? Results.Ok(ApiResult<object>.Ok(page))
                : Results.NotFound(ApiResult<object>.Fail("Page not found."));
        });

        api.MapGet("/streams", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetStreamsAsync(ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/event-schedule", async (EventScheduleService scheduleSvc, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await scheduleSvc.GetScheduleAsync(ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/map/players", async (IShardRepository shard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await shard.GetOnlineMapPlayersAsync(ct))));

        return api;
    }
}
