using System.Security.Claims;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Services;

namespace Veyra.Web.Api.Endpoints;

public static class ResellerEndpoints
{
    public static RouteGroupBuilder MapResellerEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/reseller").RequireAuthorization("RequireReseller");

        group.MapPost("/add-silk", async (ResellerAddSilkRequest req, ClaimsPrincipal user, ResellerService reseller, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var res = await reseller.TransferSilkAsync(jid.Value, req, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        });

        group.MapGet("/logs", async (int? page, int? pageSize, ClaimsPrincipal user, ResellerService reseller, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var isAdmin = user.IsInRole("Admin");
            var logs = await reseller.GetLogsAsync(isAdmin ? null : jid.Value, page ?? 1, pageSize ?? 25, ct);
            return Results.Ok(ApiResult<object>.Ok(logs));
        });

        group.MapGet("/char-search", async (string? q, string? query, string? search, int? limit, ResellerService reseller, CancellationToken ct) =>
        {
            var term = (q ?? query ?? search)?.Trim() ?? string.Empty;
            if (term.Length < 2)
                return Results.Ok(ApiResult<object>.Ok(Array.Empty<object>()));
            return Results.Ok(ApiResult<object>.Ok(await reseller.SearchCharactersAsync(term, limit ?? 20, ct)));
        });

        return api;
    }
}
