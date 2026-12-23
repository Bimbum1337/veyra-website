using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;
using Veyra.Web.Domain.Enums;

namespace Veyra.Web.Api.Endpoints;

public static class RankingEndpoints
{
    public static RouteGroupBuilder MapRankingEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/ranking/tabs", async (IVanguardRepository vanguard, CancellationToken ct) =>
            Results.Ok(ApiResult<object>.Ok(await vanguard.GetRankingTabsAsync(enabledOnly: true, ct))))
            .CacheOutput("PortalShort");

        api.MapGet("/ranking", async (
            string? tab,
            string? code,
            string? search,
            int? page,
            int? pageSize,
            IShardRepository shard,
            CancellationToken ct) =>
        {
            var rawCode = tab ?? code ?? "itempoints";
            if (!RankingKindExtensions.TryParseCode(rawCode, out var kind))
                return Results.BadRequest(ApiResult<object>.Fail($"Unknown ranking tab '{rawCode}'."));

            var result = await shard.GetRankingsAsync(kind, search, page ?? 1, pageSize ?? 25, ct);
            return Results.Ok(ApiResult<object>.Ok(new
            {
                kind = kind.ToCode(),
                result.Items,
                result.TotalCount,
                result.Page,
                result.PageSize,
                result.TotalPages
            }));
        }).CacheOutput("RankingsCache");

        api.MapGet("/ranking/player", async (string? name, string? charName, IShardRepository shard, CancellationToken ct) =>
        {
            var target = (name ?? charName)?.Trim();
            if (string.IsNullOrWhiteSpace(target))
                return Results.BadRequest(ApiResult<object>.Fail("Character name is required."));

            var profile = await shard.GetCharacterProfileAsync(target, ct);
            return profile is not null
                ? Results.Ok(ApiResult<object>.Ok(profile))
                : Results.NotFound(ApiResult<object>.Fail("Character not found."));
        });

        api.MapGet("/ranking/compare", async (
            string? left,
            string? right,
            CharacterCompareService compareSvc,
            CancellationToken ct) =>
        {
            var (result, error, statusCode) = await compareSvc.CompareAsync(left, right, ct);
            if (result is not null)
                return Results.Ok(ApiResult<object>.Ok(result));
            return Results.Json(ApiResult<object>.Fail(error ?? "Comparison failed."), statusCode: statusCode);
        });

        api.MapGet("/guild/detail", async (string? name, string? guildName, IShardRepository shard, CancellationToken ct) =>
        {
            var target = (name ?? guildName)?.Trim();
            if (string.IsNullOrWhiteSpace(target))
                return Results.BadRequest(ApiResult<object>.Fail("Guild name is required."));

            var detail = await shard.GetGuildDetailAsync(target, ct);
            return detail is not null
                ? Results.Ok(ApiResult<object>.Ok(detail))
                : Results.NotFound(ApiResult<object>.Fail("Guild not found."));
        });

        api.MapGet("/union/detail", async (int? id, int? unionId, IShardRepository shard, CancellationToken ct) =>
        {
            var target = id ?? unionId ?? 0;
            if (target <= 0)
                return Results.BadRequest(ApiResult<object>.Fail("Valid union ID is required."));

            var detail = await shard.GetUnionDetailAsync(target, ct);
            return detail is not null
                ? Results.Ok(ApiResult<object>.Ok(detail))
                : Results.NotFound(ApiResult<object>.Fail("Union not found."));
        });

        return api;
    }
}
