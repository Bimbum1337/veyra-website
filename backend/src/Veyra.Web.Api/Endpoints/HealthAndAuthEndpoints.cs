using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;

namespace Veyra.Web.Api.Endpoints;

public static class EndpointHelpers
{
    public static int? GetUserJid(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var jid) ? jid : null;
    }

    public static string GetClientIp(this HttpContext ctx) =>
        SecurityHelpers.SanitizeIpv4(ctx.Connection.RemoteIpAddress?.ToString());

    public static Dictionary<string, string> CollectQueryAndForm(this HttpRequest req, IFormCollection? form = null)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in req.Query)
            dict[kv.Key] = kv.Value.ToString();
        if (form is not null)
        {
            foreach (var kv in form)
                dict[kv.Key] = kv.Value.ToString();
        }
        return dict;
    }
}

public static class HealthAndAuthEndpoints
{
    public static RouteGroupBuilder MapHealthAndAuthEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/health", (ISroLocalizationProvider loc) => Results.Ok(new
        {
            status = "ok",
            service = "Veyra.Web.Api",
            localizationKeys = loc.Count,
            utc = DateTime.UtcNow
        }));

        api.MapGet("/captcha", (HttpContext ctx, ICaptchaService captcha) =>
        {
            var challenge = captcha.Generate();
            var raw = challenge.ImageBase64;
            var comma = raw.IndexOf(',');
            var b64 = comma >= 0 ? raw[(comma + 1)..] : raw;
            var bytes = Convert.FromBase64String(b64);
            ctx.Response.Headers["X-Captcha-ID"] = challenge.Token;
            ctx.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            return Results.File(bytes, "image/png");
        }).RequireRateLimiting("auth");

        api.MapPost("/login", async (LoginRequest req, AuthService auth, CancellationToken ct) =>
        {
            var res = await auth.LoginAsync(req, ct);
            return res.Success ? Results.Ok(res) : Results.Json(res, statusCode: StatusCodes.Status401Unauthorized);
        }).RequireRateLimiting("auth");

        api.MapPost("/register", async (RegisterRequest req, HttpContext ctx, AuthService auth, CancellationToken ct) =>
        {
            var res = await auth.RegisterAsync(req, ctx.GetClientIp(), ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireRateLimiting("auth");

        api.MapPost("/logout", (ClaimsPrincipal user, AuthService auth) =>
        {
            var jti = user.FindFirstValue(JwtRegisteredClaimNames.Jti);
            var expClaim = user.FindFirstValue(JwtRegisteredClaimNames.Exp);
            DateTime? exp = long.TryParse(expClaim, out var epoch)
                ? DateTimeOffset.FromUnixTimeSeconds(epoch).UtcDateTime
                : null;
            auth.Logout(jti, exp);
            return Results.Ok(ApiResult<object>.Ok(new { loggedOut = true }, "Logged out."));
        }).RequireAuthorization("RequireUser");

        api.MapPost("/account/verify-email", async (VerifyEmailRequest req, AuthService auth, CancellationToken ct) =>
        {
            var res = await auth.VerifyEmailAsync(req.Token, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        });

        api.MapPost("/account/resend-verification", async (ClaimsPrincipal user, AuthService auth, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var res = await auth.ResendVerificationAsync(jid.Value, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireAuthorization("RequireUser").RequireRateLimiting("auth");

        api.MapPost("/account/forgot-password", async (ForgotPasswordRequest req, AuthService auth, CancellationToken ct) =>
        {
            var res = await auth.ForgotPasswordAsync(req, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireRateLimiting("auth");

        api.MapPost("/account/reset-password", async (ResetPasswordRequest req, AuthService auth, CancellationToken ct) =>
        {
            var res = await auth.ResetPasswordAsync(req, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireRateLimiting("auth");

        api.MapPost("/account/password", async (ChangePasswordRequest req, ClaimsPrincipal user, AuthService auth, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var res = await auth.ChangePasswordAsync(jid.Value, req, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireAuthorization("RequireUser");

        api.MapPost("/account/email", async (ChangeEmailRequest req, ClaimsPrincipal user, AuthService auth, CancellationToken ct) =>
        {
            var jid = user.GetUserJid();
            if (!jid.HasValue) return Results.Unauthorized();
            var res = await auth.ChangeEmailAsync(jid.Value, req, ct);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        }).RequireAuthorization("RequireUser");

        return api;
    }
}
