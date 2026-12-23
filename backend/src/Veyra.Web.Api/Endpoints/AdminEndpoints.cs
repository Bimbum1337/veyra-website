using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Api.Endpoints;

public static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin-panel").RequireAuthorization("RequireAdmin");

        // Overview & Stats
        admin.MapGet("/home", async (
            IAccountRepository accounts,
            IShardRepository shard,
            IVanguardRepository vanguard,
            CancellationToken ct) =>
        {
            var onlineTask = shard.GetOnlinePlayerCountAsync(ct);
            var totalAccountsTask = accounts.GetTotalAccountsAsync(ct);
            var totalCharsTask = shard.GetTotalCharacterCountAsync(ct);
            var totalGuildsTask = shard.GetTotalGuildCountAsync(ct);
            var financialTask = vanguard.GetFinancialStatsAsync(ct);

            await Task.WhenAll(onlineTask, totalAccountsTask, totalCharsTask, totalGuildsTask, financialTask);

            return Results.Ok(ApiResult<object>.Ok(new
            {
                onlinePlayers = onlineTask.Result,
                totalAccounts = totalAccountsTask.Result,
                totalCharacters = totalCharsTask.Result,
                totalGuilds = totalGuildsTask.Result,
                financial = financialTask.Result
            }));
        });

        admin.MapGet("/stats/financial", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetFinancialStatsAsync(ct))));

        admin.MapGet("/logs/reseller", async (int? page, int? pageSize, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetResellerLogsAsync(null, page ?? 1, pageSize ?? 25, ct))));

        admin.MapGet("/logs/donate", async (string? status, int? page, int? pageSize, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetAllDonateOrdersAsync(status, page ?? 1, pageSize ?? 25, ct))));

        // News CRUD
        admin.MapGet("/news", async (string? category, int? page, int? pageSize, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetNewsAsync(category, page ?? 1, pageSize ?? 25, ct))));
        admin.MapPost("/news", async (NewsUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { newsId = await vanguard.UpsertNewsAsync(req, ct) })));
        admin.MapPut("/news/{id:int}", async (int id, NewsUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { newsId = await vanguard.UpsertNewsAsync(req with { NewsId = id }, ct) })));
        admin.MapDelete("/news/{id:int}", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.DeleteNewsAsync(id, ct);
            return Results.Ok(ApiResult<object>.Ok(new { deleted = true }));
        });

        // Downloads CRUD
        admin.MapGet("/downloads", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetDownloadsAsync(ct))));
        admin.MapPost("/downloads", async (DownloadUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { linkId = await vanguard.UpsertDownloadAsync(req, ct) })));
        admin.MapPut("/downloads/{id:int}", async (int id, DownloadUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { linkId = await vanguard.UpsertDownloadAsync(req with { LinkId = id }, ct) })));
        admin.MapDelete("/downloads/{id:int}", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.DeleteDownloadAsync(id, ct);
            return Results.Ok(ApiResult<object>.Ok(new { deleted = true }));
        });

        // Settings CRUD
        admin.MapGet("/settings", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetSettingsAsync(ct))));
        admin.MapPost("/settings", async (SettingUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Key))
                return Results.BadRequest(ApiResult<object>.Fail("Setting key is required."));
            await vanguard.UpsertSettingAsync(req.Key.Trim(), req.Value ?? string.Empty, ct);
            return Results.Ok(ApiResult<object>.Ok(new { saved = true }));
        });
        admin.MapPut("/settings", async (Dictionary<string, string> settings, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            foreach (var kv in settings)
                await vanguard.UpsertSettingAsync(kv.Key.Trim(), kv.Value ?? string.Empty, ct);
            return Results.Ok(ApiResult<object>.Ok(new { count = settings.Count }));
        });

        // Ranking Tabs CRUD
        admin.MapGet("/ranking-tabs", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetRankingTabsAsync(enabledOnly: false, ct))));
        admin.MapPost("/ranking-tabs", async (RankingTabUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { tabId = await vanguard.UpsertRankingTabAsync(req, ct) })));
        admin.MapPut("/ranking-tabs/{id:int}", async (int id, RankingTabUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { tabId = await vanguard.UpsertRankingTabAsync(req with { TabId = id }, ct) })));
        admin.MapDelete("/ranking-tabs/{id:int}", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.DeleteRankingTabAsync(id, ct);
            return Results.Ok(ApiResult<object>.Ok(new { deleted = true }));
        });

        // CMS Pages CRUD
        admin.MapGet("/pages", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetPagesAsync(activeOnly: false, ct))));
        admin.MapPost("/pages", async (CmsPageUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { pageId = await vanguard.UpsertPageAsync(req, ct) })));
        admin.MapPut("/pages/{id:int}", async (int id, CmsPageUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { pageId = await vanguard.UpsertPageAsync(req with { PageId = id }, ct) })));
        admin.MapDelete("/pages/{id:int}", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.DeletePageAsync(id, ct);
            return Results.Ok(ApiResult<object>.Ok(new { deleted = true }));
        });

        // Streams CRUD
        admin.MapGet("/streams", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetStreamsAsync(ct))));
        admin.MapPost("/streams", async (StreamUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { streamId = await vanguard.UpsertStreamAsync(req, ct) })));
        admin.MapPut("/streams/{id:int}", async (int id, StreamUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(new { streamId = await vanguard.UpsertStreamAsync(req with { StreamId = id }, ct) })));
        admin.MapDelete("/streams/{id:int}", async (int id, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.DeleteStreamAsync(id, ct);
            return Results.Ok(ApiResult<object>.Ok(new { deleted = true }));
        });

        // Donation Providers CRUD
        admin.MapGet("/donation-providers", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetDonateProvidersAsync(enabledOnly: false, ct))));
        admin.MapPost("/donation-providers", async (DonateProviderUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.UpsertDonateProviderAsync(req, ct);
            return Results.Ok(ApiResult<object>.Ok(new { saved = true }));
        });
        admin.MapPut("/donation-providers/{code}", async (string code, DonateProviderUpsertRequest req, IVanguardRepository vanguard, CancellationToken ct) =>
        {
            await vanguard.UpsertDonateProviderAsync(req with { ProviderCode = code }, ct);
            return Results.Ok(ApiResult<object>.Ok(new { saved = true }));
        });

        // GM Inspector
        admin.MapGet("/players", async (string? q, string? query, string? search, int? page, int? pageSize, IShardRepository shard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await shard.SearchAdminPlayersAsync(q ?? query ?? search, page ?? 1, pageSize ?? 25, ct))));

        admin.MapGet("/players/detail", async (int? charId, int? id, IShardRepository shard, CancellationToken ct) =>
        {
            var resolvedCharId = charId ?? id ?? 0;
            if (resolvedCharId <= 0)
                return Results.BadRequest(ApiResult<object>.Fail("Valid charId is required."));
            var detail = await shard.GetAdminPlayerInspectionAsync(resolvedCharId, ct);
            return detail is not null
                ? Results.Ok(ApiResult<object>.Ok(detail))
                : Results.NotFound(ApiResult<object>.Fail("Player not found."));
        });

        admin.MapGet("/items/search", async (string? q, string? query, string? search, int? limit, IShardRepository shard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await shard.SearchRefItemsAsync(q ?? query ?? search ?? string.Empty, limit ?? 50, ct))));

        admin.MapGet("/items/pet-inventory", async (int? cosId, int? petId, int? id, IShardRepository shard, CancellationToken ct) =>
        {
            var resolvedCosId = cosId ?? petId ?? id ?? 0;
            if (resolvedCosId <= 0)
                return Results.BadRequest(ApiResult<object>.Fail("Valid cosId is required."));
            return Results.Ok(ApiResult<object>.Ok(await shard.GetPetInventoryAsync(resolvedCosId, ct)));
        });

        admin.MapGet("/players/logs", async (int? charId, int? id, int? limit, IShardLogRepository logs, CancellationToken ct) =>
        {
            var resolvedCharId = charId ?? id ?? 0;
            if (resolvedCharId <= 0)
                return Results.BadRequest(ApiResult<object>.Fail("Valid charId is required."));
            return Results.Ok(ApiResult<object>.Ok(await logs.GetRecentCharLogsAsync(resolvedCharId, limit ?? 50, ct)));
        });

        admin.MapPost("/players/items/add", async (AdminAddItemRequest req, IShardRepository shard, CancellationToken ct) =>
        {
            if (req.CharId <= 0 || req.RefItemId <= 0 || req.Quantity <= 0)
                return Results.BadRequest(ApiResult<object>.Fail("Valid charId, refItemId, and positive quantity are required."));
            var ok = await shard.AddItemToInventoryAsync(req.CharId, req.RefItemId, req.Quantity, req.OptLevel, ct);
            return ok
                ? Results.Ok(ApiResult<object>.Ok(new { added = true }))
                : Results.BadRequest(ApiResult<object>.Fail("Failed to add item (inventory may be full)."));
        });

        admin.MapPost("/players/items/delete", async (AdminDeleteItemRequest req, IShardRepository shard, CancellationToken ct) =>
        {
            var normalizedLoc = (req.Location ?? "inventory").Trim().ToLowerInvariant() switch
            {
                "avatar" => "avatar",
                "chest" or "storage" => "chest",
                _ => "inventory"
            };
            var ok = await shard.DeleteItemFromPlayerAsync(req.CharId, req.ItemId64, normalizedLoc, ct);
            return ok
                ? Results.Ok(ApiResult<object>.Ok(new { deleted = true }))
                : Results.NotFound(ApiResult<object>.Fail("Item not found in specified location."));
        });

        return api;
    }
}
