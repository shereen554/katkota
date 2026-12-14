using System.Security.Claims;
using System.Threading.RateLimiting;
using Ecommerce.Application.Security;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Security;

/// <summary>
/// Login throttling (brute-force protection): counts wrong passwords per IP + email. After LoginMaxFailures within
/// LoginWindowMinutes that pair is blocked for LoginBlockMinutes. Blocking by IP + email means a stranger cannot
/// lock a real user out from the user's own device. In memory: resets when the API restarts.
/// </summary>
public sealed class LoginThrottle(IMemoryCache cache, RateLimitSettingsCache settings, TimeProvider clock)
{
    private sealed class Entry
    {
        public int Failures;
        public DateTimeOffset WindowEndsAt;
        public DateTimeOffset? BlockedUntil;
    }

    private static string Key(string? ip, string email) => $"login:{ip}:{email.Trim().ToUpperInvariant()}";

    /// <summary>Seconds until the block ends, or null when not blocked.</summary>
    public int? RetryAfterSeconds(string? ip, string email)
    {
        if (!cache.TryGetValue(Key(ip, email), out Entry? e) || e!.BlockedUntil is not { } until) return null;
        var left = until - clock.GetUtcNow();
        return left > TimeSpan.Zero ? (int)Math.Ceiling(left.TotalSeconds) : null;
    }

    public void RecordFailure(string? ip, string email)
    {
        var s = settings.Current;
        var now = clock.GetUtcNow();
        var key = Key(ip, email);
        lock (this)
        {
            var e = cache.TryGetValue(key, out Entry? found) ? found : null;
            var expired = e is null || (e.BlockedUntil is null && e.WindowEndsAt <= now) || (e.BlockedUntil is { } b0 && b0 <= now);
            if (expired || e is null) e = new Entry { WindowEndsAt = now.AddMinutes(s.LoginWindowMinutes) };
            e.Failures++;
            if (e.Failures >= s.LoginMaxFailures) e.BlockedUntil = now.AddMinutes(s.LoginBlockMinutes);
            var expires = e.BlockedUntil is { } b && b > e.WindowEndsAt ? b : e.WindowEndsAt;
            cache.Set(key, e, expires);
        }
    }

    public void Reset(string? ip, string email) => cache.Remove(Key(ip, email));
}

/// <summary>Fixed-window request limits for registration, token refresh, password reset and chat messages.</summary>
public static class RequestLimits
{
    public const string Register = "register";
    public const string Refresh = "refresh";
    public const string Chat = "chat";
    public const string PasswordReset = "password-reset";
    /// <summary>Forgot/reset password requests allowed per IP in <see cref="PasswordResetWindowMinutes"/>.</summary>
    public const int PasswordResetPerWindow = 10;
    public const int PasswordResetWindowMinutes = 15;

    public static IServiceCollection AddRequestLimits(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<RateLimitSettingsCache>();
        services.AddSingleton<LoginThrottle>();
        services.AddSingleton<PasswordResetThrottle>();
        services.AddRateLimiter(options =>
        {
            // The settings version is part of each key, so new limits apply right after the Admin changes them.
            options.AddPolicy(Register, context => Window(context, $"reg:{Ip(context)}",
                s => s.RegisterPerHour, TimeSpan.FromHours(1)));
            options.AddPolicy(Refresh, context => Window(context, $"ref:{Ip(context)}",
                s => s.RefreshPerMinute, TimeSpan.FromMinutes(1)));
            options.AddPolicy(PasswordReset, context => RateLimitPartition.GetFixedWindowLimiter($"pwd:{Ip(context)}",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = PasswordResetPerWindow, Window = TimeSpan.FromMinutes(PasswordResetWindowMinutes),
                    QueueLimit = 0, AutoReplenishment = true
                }));
            options.AddPolicy(Chat, context => Window(context,
                $"chat:{context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Ip(context)}",
                s => s.ChatMessagesPerMinute, TimeSpan.FromMinutes(1)));
            options.OnRejected = async (rejected, ct) =>
            {
                var retry = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var after) ? (int)Math.Ceiling(after.TotalSeconds) : 60;
                await Errors.ApiErrors.WriteAsync(rejected.HttpContext, StatusCodes.Status429TooManyRequests, "too_many_requests",
                    "TooManyRequests", retry, Math.Max(1, (int)Math.Ceiling(retry / 60.0)));
            };
        });
        return services;
    }

    public static string? Ip(HttpContext context) => context.Connection.RemoteIpAddress?.ToString();

    private static RateLimitPartition<string> Window(HttpContext context, string key,
        Func<RateLimitSettingsView, int> limit, TimeSpan window)
    {
        var cache = context.RequestServices.GetRequiredService<RateLimitSettingsCache>();
        var permits = limit(cache.Current);
        return RateLimitPartition.GetFixedWindowLimiter($"{key}:v{cache.Version}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits, Window = window, QueueLimit = 0, AutoReplenishment = true
        });
    }
}
