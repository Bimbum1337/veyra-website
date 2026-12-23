using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Veyra.Web.Api.Endpoints;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Application.Services;
using Veyra.Web.Infrastructure.Data;
using Veyra.Web.Infrastructure.Localization;
using Veyra.Web.Infrastructure.Payments;
using Veyra.Web.Infrastructure.Repositories;
using Veyra.Web.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Bind configuration options
builder.Services.Configure<VeyraOptions>(builder.Configuration.GetSection(VeyraOptions.SectionName));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
var veyraOptions = builder.Configuration.GetSection(VeyraOptions.SectionName).Get<VeyraOptions>() ?? new VeyraOptions();

// Core services
builder.Services.AddMemoryCache();
builder.Services.AddOutputCache(opts =>
{
    opts.AddBasePolicy(p => p.NoCache());
    opts.AddPolicy("PortalShort", p => p.Expire(TimeSpan.FromSeconds(30)));
    opts.AddPolicy("RankingsCache", p => p.Expire(TimeSpan.FromSeconds(45)).SetVaryByQuery("tab", "code", "search", "page", "pageSize"));
});

builder.Services.AddHttpClient("payments", c =>
{
    c.Timeout = TimeSpan.FromSeconds(20);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("VeyraWebBackend/1.0");
});

// Forwarded headers for reverse proxy (Nginx / Cloudflare)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("VeyraCors", policy =>
    {
        var origins = veyraOptions.AllowedOrigins is { Length: > 0 }
            ? veyraOptions.AllowedOrigins
            : ["https://play-veyra.online", "http://localhost:5173"];
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("X-Captcha-ID");
    });
});

// Rate limiter
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", o =>
    {
        o.PermitLimit = 20;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "global";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 180,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

// DI registrations
builder.Services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
builder.Services.AddSingleton<ISroLocalizationProvider, SroLocalizationProvider>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<ICaptchaService, ImageSharpCaptchaService>();
builder.Services.AddSingleton<IEmailSender, MailKitEmailSender>();
builder.Services.AddSingleton<IPaymentGatewayFactory, PaymentGatewayFactory>();

builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IPortalRepository, PortalRepository>();
builder.Services.AddScoped<IShardRepository, ShardRepository>();
builder.Services.AddScoped<IShardLogRepository, ShardLogRepository>();
builder.Services.AddScoped<IVanguardRepository, VanguardRepository>();
builder.Services.AddScoped<ITournamentRepository, TournamentRepository>();

builder.Services.AddScoped<EventScheduleService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DonationService>();
builder.Services.AddScoped<VoteService>();
builder.Services.AddScoped<ResellerService>();
builder.Services.AddScoped<AlchemyRateService>();
builder.Services.AddScoped<CharacterCompareService>();
builder.Services.AddScoped<QuickSearchService>();

// JWT Authentication + Authorization Policies
var jwtSecret = veyraOptions.JwtSecret;
if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException("Veyra:JwtSecret must be at least 32 characters. Set env var Veyra__JwtSecret.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = veyraOptions.JwtIssuer,
            ValidateAudience = true,
            ValidAudience = veyraOptions.JwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = ctx =>
            {
                var jti = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                var jwtSvc = ctx.HttpContext.RequestServices.GetRequiredService<IJwtTokenService>();
                if (!string.IsNullOrWhiteSpace(jti) && jwtSvc.IsRevoked(jti))
                {
                    ctx.Fail("Token has been revoked.");
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("RequireUser", p => p.RequireAuthenticatedUser())
    .AddPolicy("RequireReseller", p => p.RequireRole("Reseller", "Admin"))
    .AddPolicy("RequireAdmin", p => p.RequireRole("Admin"));

// JSON options
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
});

var app = builder.Build();

app.UseForwardedHeaders();

// Global JSON exception handler
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
        if (feature?.Error is not null)
            logger.LogError(feature.Error, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            success = false,
            error = "An internal server error occurred."
        });
    });
});

app.UseCors("VeyraCors");
app.UseRateLimiter();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

// Warm up localization dictionary at startup
_ = app.Services.GetRequiredService<ISroLocalizationProvider>();

// Map all /web/api/* endpoints
var api = app.MapGroup("/web/api");
api.MapHealthAndAuthEndpoints();
api.MapPortalEndpoints();
api.MapRankingEndpoints();
api.MapExplorerEndpoints();
api.MapUserEndpoints();
api.MapResellerEndpoints();
api.MapAdminEndpoints();

app.Run();
