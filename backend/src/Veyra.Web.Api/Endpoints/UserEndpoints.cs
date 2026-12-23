using System.Security.Claims;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;

namespace Veyra.Web.Api.Endpoints;

public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/user/dashboard", async (
            ClaimsPrincipal user,
            IAccountRepository accounts,
            IShardRepository shard,
            IVanguardRepository vanguard,
            CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();

            var account = await accounts.GetByJidAsync(jid.Value, ct);
            if (account is null) return Results.NotFound(ApiResult<object>.Fail("Account not found."));

            var charsTask = shard.GetCharactersByUserJidAsync(jid.Value, ct);
            var ordersTask = vanguard.GetDonateOrdersByUserAsync(jid.Value, 10, ct);
            var votesTask = vanguard.GetVoteSitesForUserAsync(jid.Value, ct);
            await Task.WhenAll(charsTask, ordersTask, votesTask);

            return Results.Ok(ApiResult<object>.Ok(new
            {
                user = AuthService.MapUserSummary(account),
                characters = charsTask.Result,
                recentDonations = ordersTask.Result,
                voteSites = votesTask.Result
            }));
        }).RequireAuthorization("RequireUser");

        api.MapPost("/characters", async (ClaimsPrincipal user, IShardRepository shard, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var chars = await shard.GetCharactersByUserJidAsync(jid.Value, ct);
            return Results.Ok(ApiResult<object>.Ok(chars));
        }).RequireAuthorization("RequireUser");

        api.MapGet("/vote", async (ClaimsPrincipal user, VoteService voteSvc, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            var sites = await voteSvc.GetSitesAsync(jid, ct);
            return Results.Ok(ApiResult<object>.Ok(sites));
        });

        api.MapPost("/vote/submit", async (VoteSubmitRequest req, ClaimsPrincipal user, HttpContext ctx, VoteService voteSvc, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var res = await voteSvc.SubmitVoteAsync(jid.Value, req.SiteCode, ctx.GetClientIp(), ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireAuthorization("RequireUser");

        api.MapGet("/postback/{site}", async (string site, HttpContext ctx, VoteService voteSvc, CancellationToken ct) =>
        {
            var query = ctx.Request.CollectQueryAndForm();
            var res = await voteSvc.ProcessPostbackAsync(site, query, ctx.GetClientIp(), ct);
            return res.Success ? Results.Ok(res) : Results.Json(res, statusCode: StatusCodes.Status403Forbidden);
        });

        api.MapGet("/donation", async (ClaimsPrincipal user, DonationService donationSvc, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            return Results.Ok(ApiResult<object>.Ok(await donationSvc.GetDonationOverviewAsync(jid, ct)));
        });

        api.MapPost("/donation/init", async (
            DonationInitRequest req,
            ClaimsPrincipal user,
            HttpContext ctx,
            DonationService donationSvc,
            CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();

            var apiBaseUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
            var res = await donationSvc.InitiateDonationAsync(jid.Value, req, apiBaseUrl, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireAuthorization("RequireUser");

        api.MapGet("/donation/callback/{provider}", async (string provider, HttpContext ctx, DonationService donationSvc, CancellationToken ct) =>
        {
            var dict = ctx.Request.CollectQueryAndForm();
            var headers = ctx.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            var res = await donationSvc.HandleCallbackOrWebhookAsync(provider, dict, string.Empty, headers, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        });

        api.MapPost("/donation/webhook/{provider}", async (string provider, HttpContext ctx, DonationService donationSvc, CancellationToken ct) =>
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, leaveOpen: true);
            var rawBody = await reader.ReadToEndAsync(ct);
            ctx.Request.Body.Position = 0;

            IFormCollection? form = null;
            if (ctx.Request.HasFormContentType)
                form = await ctx.Request.ReadFormAsync(ct);

            var dict = ctx.Request.CollectQueryAndForm(form);
            var headers = ctx.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            var res = await donationSvc.HandleCallbackOrWebhookAsync(provider, dict, rawBody, headers, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        });

        return api;
    }
}
