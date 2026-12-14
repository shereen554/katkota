using Ecommerce.API.Contracts;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Ecommerce.API.Authorization;
using Ecommerce.API.Security;
using Microsoft.AspNetCore.RateLimiting;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AccountService accounts, JwtTokens tokens, LoginThrottle throttle,
    PasswordResetThrottle resetThrottle) : ControllerBase
{
    [AllowAnonymous]
    [EndpointSummary("Register a customer account")]
    [EndpointDescription("Create a user with the Customer role. Registration does not sign the user in; call login next. Email must be unique. Password requires 8–128 characters, including uppercase, lowercase, and a digit.")]
    [ProducesResponseType(typeof(UserResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 500)]
    [HttpPost("register")]
    [EnableRateLimiting(RequestLimits.Register)]
    [ProducesResponseType(typeof(ApiErrorResponse), 429)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await accounts.RegisterAsync(request.FullName, request.Email, request.Password, ct);
        if (result.Error is { } error)
            return Errors.ApiErrors.Result(HttpContext,
                error.Kind == Ecommerce.Application.Common.FailureKind.Unexpected ? 500 : 400, error.Code, error.MessageKey);
        return StatusCode(201, result.Value);
    }

    [AllowAnonymous]
    [EndpointSummary("Sign in")]
    [EndpointDescription("Sign in and return a JWT access token and a rotating opaque refresh token. Access tokens expire after 15 minutes. After too many wrong passwords for the same email from the same device, login is blocked for a while: 429 {code: too_many_attempts, retryAfterSeconds} with a Retry-After header (limits are set by the Admin).")]
    [ProducesResponseType(typeof(ApiErrorResponse), 429)]
    [ProducesResponseType(typeof(TokenResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(401)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var ip = RequestLimits.Ip(HttpContext);
        if (throttle.RetryAfterSeconds(ip, request.Email) is { } wait) return TooManyAttempts(wait);
        var principal = await accounts.LoginAsync(request.Email, request.Password);
        if (principal is null)
        {
            throttle.RecordFailure(ip, request.Email);
            return throttle.RetryAfterSeconds(ip, request.Email) is { } blocked
                ? TooManyAttempts(blocked)
                : Errors.ApiErrors.Result(HttpContext, 401, "invalid_credentials", "LoginFailed");
        }
        throttle.Reset(ip, request.Email);
        return Ok(new TokenResponse("Bearer", tokens.Create(principal.Principal), JwtTokens.LifetimeSeconds, principal.RefreshToken));
    }

    private ObjectResult TooManyAttempts(int seconds) => Errors.ApiErrors.Result(HttpContext, 429, "too_many_attempts",
        "LoginBlocked", null, seconds, Math.Max(1, (int)Math.Ceiling(seconds / 60.0)));

    [AllowAnonymous]
    [EndpointSummary("Refresh tokens")]
    [EndpointDescription("Submit refreshToken in the JSON body without an Authorization header. Replace stored tokens with the new response. An expired/invalid token or ineligible user returns 401.")]
    [ProducesResponseType(typeof(TokenResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(401)]
    [HttpPost("refresh")]
    [EnableRateLimiting(RequestLimits.Refresh)]
    [ProducesResponseType(typeof(ApiErrorResponse), 429)]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var principal = await accounts.RefreshAsync(request.RefreshToken);
        return principal is null ? Errors.ApiErrors.Result(HttpContext, 401, "invalid_refresh_token", "RefreshTokenInvalid") : Ok(new TokenResponse("Bearer", tokens.Create(principal.Principal), JwtTokens.LifetimeSeconds, principal.RefreshToken));
    }

    [AllowAnonymous]
    [EndpointSummary("Forgot password: send a reset code")]
    [EndpointDescription("Send a 6-digit code to the account's email, valid for about 6 minutes. Always returns 204, whether or not the email has an account, so the screen should always say 'If an account exists, a code was sent'. One code per email every 60 seconds: asking again sooner returns 429 {code: too_many_requests, retryAfterSeconds}. Requests per IP are limited too. Note: until an email provider is connected, the email is only written to the server log.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 429)]
    [HttpPost("forgot-password")]
    [EnableRateLimiting(RequestLimits.PasswordReset)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (resetThrottle.TryStartCooldown(request.Email) is { } wait)
            return Errors.ApiErrors.Result(HttpContext, 429, "too_many_requests", "TooManyRequests", null, wait,
                Math.Max(1, (int)Math.Ceiling(wait / 60.0)));
        await accounts.ForgotPasswordAsync(request.Email, ct);
        return NoContent();
    }

    [AllowAnonymous]
    [EndpointSummary("Reset password with the emailed code")]
    [EndpointDescription("Set a new password using the 6-digit code from forgot-password. Same password rules as registration. Returns 204; the user then signs in with the new password. Every refresh token of the account stops working (other devices are signed out) and any login block is cleared. A wrong, expired or already used code, or an unknown email, returns 400 {code: invalid_reset_code}. After 5 wrong codes for an email, reset is blocked for 15 minutes: 429 too_many_attempts with retryAfterSeconds.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 429)]
    [HttpPost("reset-password")]
    [EnableRateLimiting(RequestLimits.PasswordReset)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        if (resetThrottle.RetryAfterSeconds(request.Email) is { } wait) return TooManyAttempts(wait);
        var result = await accounts.ResetPasswordAsync(request.Email, request.Code, request.NewPassword);
        if (result.Error is { } error)
        {
            if (error.Code == "invalid_reset_code") resetThrottle.RecordFailure(request.Email);
            return Errors.ApiErrors.Result(HttpContext, 400, error.Code, error.MessageKey);
        }
        resetThrottle.Reset(request.Email);
        return NoContent();
    }

    [Authorize]
    [EndpointSummary("Get the current user")]
    [EndpointDescription("Return the authenticated user's ID, full name, email, current roles and the Companies they belong to (companies: id, name, isActive; empty for Customers and usually for Admins). A Company user uses a companyId from this list in every /api/companies/{companyId}/... screen; inactive Companies cannot be managed. Admins can open any Company from GET /api/companies. Returns 401 if the user no longer exists or is inactive.")]
    [ProducesResponseType(typeof(CurrentUserResponse), 200)]
    [ProducesResponseType(401)]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var account = await accounts.MeAsync(User);
        return account is null ? Errors.ApiErrors.Result(HttpContext, 401, "unauthorized", "Unauthorized") : Ok(account);
    }
}
