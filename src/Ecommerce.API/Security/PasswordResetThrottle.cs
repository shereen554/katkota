using Microsoft.Extensions.Caching.Memory;

namespace Ecommerce.API.Security;

/// <summary>
/// Password reset protection, per email (in memory, resets when the API restarts):
/// a new code at most once every <see cref="CooldownSeconds"/>, and after <see cref="MaxWrongCodes"/> wrong codes
/// within <see cref="BlockMinutes"/> minutes, resetting is blocked for that email until the window ends.
/// The IP limit (RequestLimits.PasswordReset) applies as well.
/// </summary>
public sealed class PasswordResetThrottle(IMemoryCache cache, TimeProvider clock)
{
    public const int CooldownSeconds = 60;
    public const int MaxWrongCodes = 5;
    public const int BlockMinutes = 15;

    private sealed class Failures
    {
        public int Count;
        public DateTimeOffset Until;
    }

    private static string Email(string email) => email.Trim().ToUpperInvariant();

    /// <summary>Seconds to wait before another code can be sent, or null when one may be sent now (starts the cooldown).</summary>
    public int? TryStartCooldown(string email)
    {
        var key = $"reset-send:{Email(email)}";
        var now = clock.GetUtcNow();
        lock (this)
        {
            if (cache.TryGetValue(key, out DateTimeOffset until) && until > now)
                return (int)Math.Ceiling((until - now).TotalSeconds);
            cache.Set(key, now.AddSeconds(CooldownSeconds), TimeSpan.FromSeconds(CooldownSeconds));
            return null;
        }
    }

    /// <summary>Seconds until wrong-code blocking ends, or null.</summary>
    public int? RetryAfterSeconds(string email)
    {
        if (!cache.TryGetValue($"reset-fail:{Email(email)}", out Failures? f) || f!.Count < MaxWrongCodes) return null;
        var left = f.Until - clock.GetUtcNow();
        return left > TimeSpan.Zero ? (int)Math.Ceiling(left.TotalSeconds) : null;
    }

    public void RecordFailure(string email)
    {
        var key = $"reset-fail:{Email(email)}";
        var now = clock.GetUtcNow();
        lock (this)
        {
            if (!cache.TryGetValue(key, out Failures? f) || f!.Until <= now)
                f = new Failures { Until = now.AddMinutes(BlockMinutes) };
            f.Count++;
            cache.Set(key, f, f.Until);
        }
    }

    public void Reset(string email) => cache.Remove($"reset-fail:{Email(email)}");
}
