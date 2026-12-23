using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Application.Services;

public sealed class AuthService
{
    public const byte TokenKindEmailVerification = 1;
    public const byte TokenKindPasswordReset = 2;

    private readonly IAccountRepository _accountRepo;
    private readonly IPortalRepository _portalRepo;
    private readonly IVanguardRepository _vanguardRepo;
    private readonly IJwtTokenService _jwtService;
    private readonly ICaptchaService _captchaService;
    private readonly IEmailSender _emailSender;
    private readonly VeyraOptions _options;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IAccountRepository accountRepo,
        IPortalRepository portalRepo,
        IVanguardRepository vanguardRepo,
        IJwtTokenService jwtService,
        ICaptchaService captchaService,
        IEmailSender emailSender,
        IOptions<VeyraOptions> options,
        ILogger<AuthService> logger)
    {
        _accountRepo = accountRepo;
        _portalRepo = portalRepo;
        _vanguardRepo = vanguardRepo;
        _jwtService = jwtService;
        _captchaService = captchaService;
        _emailSender = emailSender;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ApiResult<LoginResponse>> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrEmpty(req.Password))
            return ApiResult<LoginResponse>.Fail("Username and password are required.");

        if (_options.RequireCaptcha && !string.IsNullOrEmpty(req.CaptchaToken))
        {
            if (!_captchaService.ValidateAndConsume(req.CaptchaToken, req.CaptchaCode))
                return ApiResult<LoginResponse>.Fail("Invalid or expired captcha code.");
        }

        var user = await _accountRepo.GetByUsernameAsync(req.Username.Trim(), ct);
        if (user is null)
            return ApiResult<LoginResponse>.Fail("Invalid username or password.");

        var passwordMd5 = SecurityHelpers.ComputeMd5Hex(req.Password);
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(user.PasswordHash, passwordMd5))
            return ApiResult<LoginResponse>.Fail("Invalid username or password.");

        if (user.Active == 0)
            return ApiResult<LoginResponse>.Fail("Account is suspended or inactive.");

        var (token, expiresAtUtc, _) = _jwtService.CreateToken(user.Jid, user.Username, user.Role);
        var summary = MapUserSummary(user);
        return ApiResult<LoginResponse>.Ok(new LoginResponse(token, expiresAtUtc, summary));
    }

    public async Task<ApiResult<object>> RegisterAsync(RegisterRequest req, string clientIp, CancellationToken ct = default)
    {
        if (!SecurityHelpers.IsValidUsername(req.Username))
            return ApiResult<object>.Fail("Username must be 3-24 characters (letters, numbers, underscore only).");

        if (!SecurityHelpers.IsValidPassword(req.Password))
            return ApiResult<object>.Fail("Password must be between 6 and 64 characters.");

        if (!SecurityHelpers.IsValidEmail(req.Email))
            return ApiResult<object>.Fail("A valid email address is required.");

        if (_options.RequireCaptcha && !_captchaService.ValidateAndConsume(req.CaptchaToken, req.CaptchaCode))
            return ApiResult<object>.Fail("Invalid or expired captcha code.");

        var country = string.IsNullOrWhiteSpace(req.CountryCode) ? "US" : req.CountryCode.Trim().ToUpperInvariant();
        if (country.Length > 2) country = country[..2];

        var safeIp = SecurityHelpers.SanitizeIpv4(clientIp);
        var passwordMd5 = SecurityHelpers.ComputeMd5Hex(req.Password);

        var code = await _accountRepo.RegisterUserAsync(
            req.Username.Trim(),
            passwordMd5,
            req.Email.Trim().ToLowerInvariant(),
            country,
            safeIp,
            ct);

        if (code != 0)
        {
            var errMsg = code switch
            {
                -1000 or -2001 => "That username is already registered.",
                -2000 => "That email address is already in use.",
                _ => $"Registration failed (code {code})."
            };
            return ApiResult<object>.Fail(errMsg);
        }

        // Send verification email using trusted server FrontendUrl ONLY
        try
        {
            var created = await _accountRepo.GetByUsernameAsync(req.Username.Trim(), ct);
            if (created is not null)
            {
                await SendVerificationEmailAsync(created, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Registration succeeded for {Username}, but failed to send verification email.", req.Username);
        }

        return ApiResult<object>.Ok(new { username = req.Username.Trim() }, "Account created successfully.");
    }

    public async Task<ApiResult<object>> VerifyEmailAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return ApiResult<object>.Fail("Verification token is required.");

        var hash = SecurityHelpers.HashToken(token);
        var userJid = await _vanguardRepo.ConsumeAccountTokenAsync(TokenKindEmailVerification, hash, ct);
        if (!userJid.HasValue)
            return ApiResult<object>.Fail("Verification token is invalid or expired.");

        return ApiResult<object>.Ok(new { verified = true }, "Email verified successfully.");
    }

    public async Task<ApiResult<object>> ResendVerificationAsync(int jid, CancellationToken ct = default)
    {
        var user = await _accountRepo.GetByJidAsync(jid, ct);
        if (user is null)
            return ApiResult<object>.Fail("Account not found.");

        if (string.IsNullOrWhiteSpace(user.Email))
            return ApiResult<object>.Fail("No email address associated with this account.");

        await SendVerificationEmailAsync(user, ct);
        return ApiResult<object>.Ok(new { sent = true }, "Verification email sent.");
    }

    public async Task<ApiResult<object>> ForgotPasswordAsync(ForgotPasswordRequest req, CancellationToken ct = default)
    {
        if (!SecurityHelpers.IsValidEmail(req.Email))
            return ApiResult<object>.Fail("A valid email address is required.");

        if (_options.RequireCaptcha && !string.IsNullOrEmpty(req.CaptchaToken))
        {
            if (!_captchaService.ValidateAndConsume(req.CaptchaToken, req.CaptchaCode))
                return ApiResult<object>.Fail("Invalid or expired captcha code.");
        }

        // Always return success message to prevent email enumeration
        var user = await _accountRepo.GetByEmailAsync(req.Email.Trim(), ct);
        if (user is not null && !string.IsNullOrWhiteSpace(user.Email))
        {
            var (plain, hash) = SecurityHelpers.GenerateUrlSafeToken();
            await _vanguardRepo.StoreAccountTokenAsync(user.Jid, TokenKindPasswordReset, hash, TimeSpan.FromHours(1), ct);

            // Trusted server FrontendUrl ONLY
            var baseUrl = _options.FrontendUrl.TrimEnd('/');
            var resetLink = $"{baseUrl}/reset-password?token={Uri.EscapeDataString(plain)}";
            var body = $"""
                <h2>Veyra Online — Password Reset</h2>
                <p>Hello <strong>{System.Net.WebUtility.HtmlEncode(user.Username)}</strong>,</p>
                <p>Click the link below to reset your password. This link expires in 1 hour.</p>
                <p><a href="{resetLink}">{resetLink}</a></p>
                <p>If you did not request this reset, you can safely ignore this email.</p>
                """;
            await _emailSender.SendAsync(user.Email, "Veyra Online — Reset Your Password", body, ct);
        }

        return ApiResult<object>.Ok(new { sent = true }, "If an account matches that email, a password reset link has been sent.");
    }

    public async Task<ApiResult<object>> ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Token))
            return ApiResult<object>.Fail("Reset token is required.");

        if (!SecurityHelpers.IsValidPassword(req.NewPassword))
            return ApiResult<object>.Fail("New password must be between 6 and 64 characters.");

        var hash = SecurityHelpers.HashToken(req.Token);
        var userJid = await _vanguardRepo.ConsumeAccountTokenAsync(TokenKindPasswordReset, hash, ct);
        if (!userJid.HasValue)
            return ApiResult<object>.Fail("Reset token is invalid or expired.");

        var user = await _accountRepo.GetByJidAsync(userJid.Value, ct);
        if (user is null)
            return ApiResult<object>.Fail("Account not found.");

        var newMd5 = SecurityHelpers.ComputeMd5Hex(req.NewPassword);
        // Sync BOTH TB_User AND GB_JoymaxPortal.MU_User
        await _accountRepo.UpdatePasswordAsync(user.Jid, newMd5, ct);
        if (user.PortalJid > 0)
            await _portalRepo.UpdatePasswordAsync(user.PortalJid, newMd5, ct);

        return ApiResult<object>.Ok(new { reset = true }, "Password has been reset successfully.");
    }

    public async Task<ApiResult<object>> ChangePasswordAsync(int jid, ChangePasswordRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(req.CurrentPassword) || !SecurityHelpers.IsValidPassword(req.NewPassword))
            return ApiResult<object>.Fail("Current password and valid new password (6-64 chars) are required.");

        var user = await _accountRepo.GetByJidAsync(jid, ct);
        if (user is null)
            return ApiResult<object>.Fail("Account not found.");

        var currentMd5 = SecurityHelpers.ComputeMd5Hex(req.CurrentPassword);
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(user.PasswordHash, currentMd5))
            return ApiResult<object>.Fail("Current password is incorrect.");

        var newMd5 = SecurityHelpers.ComputeMd5Hex(req.NewPassword);
        await _accountRepo.UpdatePasswordAsync(user.Jid, newMd5, ct);
        if (user.PortalJid > 0)
            await _portalRepo.UpdatePasswordAsync(user.PortalJid, newMd5, ct);

        return ApiResult<object>.Ok(new { updated = true }, "Password updated successfully.");
    }

    public async Task<ApiResult<object>> ChangeEmailAsync(int jid, ChangeEmailRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(req.CurrentPassword) || !SecurityHelpers.IsValidEmail(req.NewEmail))
            return ApiResult<object>.Fail("Current password and valid new email address are required.");

        var user = await _accountRepo.GetByJidAsync(jid, ct);
        if (user is null)
            return ApiResult<object>.Fail("Account not found.");

        var currentMd5 = SecurityHelpers.ComputeMd5Hex(req.CurrentPassword);
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(user.PasswordHash, currentMd5))
            return ApiResult<object>.Fail("Current password is incorrect.");

        var normalizedEmail = req.NewEmail.Trim().ToLowerInvariant();
        var existing = await _accountRepo.GetByEmailAsync(normalizedEmail, ct);
        if (existing is not null && existing.Jid != user.Jid)
            return ApiResult<object>.Fail("That email address is already registered to another account.");

        await _portalRepo.UpdateEmailAsync(user.PortalJid, normalizedEmail, ct);
        return ApiResult<object>.Ok(new { email = normalizedEmail }, "Email address updated successfully.");
    }

    public void Logout(string? jti, DateTime? expiresAtUtc)
    {
        if (!string.IsNullOrWhiteSpace(jti))
        {
            _jwtService.RevokeToken(jti, expiresAtUtc ?? DateTime.UtcNow.AddHours(_options.JwtExpiryHours));
        }
    }

    private async Task SendVerificationEmailAsync(AccountUser user, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(user.Email)) return;
        var (plain, hash) = SecurityHelpers.GenerateUrlSafeToken();
        await _vanguardRepo.StoreAccountTokenAsync(user.Jid, TokenKindEmailVerification, hash, TimeSpan.FromHours(24), ct);

        var baseUrl = _options.FrontendUrl.TrimEnd('/');
        var verifyLink = $"{baseUrl}/verify-email?token={Uri.EscapeDataString(plain)}";
        var body = $"""
            <h2>Welcome to Veyra Online</h2>
            <p>Hello <strong>{System.Net.WebUtility.HtmlEncode(user.Username)}</strong>,</p>
            <p>Please verify your email address by clicking the link below:</p>
            <p><a href="{verifyLink}">{verifyLink}</a></p>
            """;
        await _emailSender.SendAsync(user.Email, "Veyra Online — Verify Your Email", body, ct);
    }

    public static UserSummary MapUserSummary(AccountUser user) => new(
        user.Jid,
        user.Username,
        user.Email,
        user.Role,
        user.SilkOwn,
        user.SilkGift,
        user.SilkPoint,
        user.SilkOwnPremium,
        user.VipLevel,
        user.VipExpireDate,
        user.CountryCode,
        user.RegDate);
}
