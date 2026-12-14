using Ecommerce.Application.Common;
using Ecommerce.Domain.Security;

namespace Ecommerce.Application.Security;

public sealed record RateLimitSettingsView(int LoginMaxFailures, int LoginWindowMinutes, int LoginBlockMinutes,
    int RegisterPerHour, int ChatMessagesPerMinute, int RefreshPerMinute, DateTime? UpdatedAt);

public interface IRateLimitSettingsStore
{
    Task<RateLimitSettings> GetAsync(bool tracking, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}

/// <summary>
/// The current limits in memory (read on every limited request). Version changes on every update, so request
/// limiters keyed with it start fresh with the new numbers.
/// </summary>
public sealed class RateLimitSettingsCache
{
    private volatile Snapshot current = new(new RateLimitSettingsView(5, 15, 15, 5, 20, 30, null), 0);

    public RateLimitSettingsView Current => current.Settings;
    public int Version => current.Version;

    public void Set(RateLimitSettingsView settings) => current = new(settings, current.Version + 1);

    private sealed record Snapshot(RateLimitSettingsView Settings, int Version);
}

/// <summary>Admin management of request limits (brute-force protection and flooding).</summary>
public sealed class RateLimitSettingsService(IRateLimitSettingsStore store, RateLimitSettingsCache cache, TimeProvider clock)
{
    public async Task<RateLimitSettingsView> GetAsync(CancellationToken ct) => View(await store.GetAsync(false, ct));

    /// <summary>Loads the saved limits into memory (at startup).</summary>
    public async Task LoadAsync(CancellationToken ct) => cache.Set(await GetAsync(ct));

    public async Task<Outcome<RateLimitSettingsView>> UpdateAsync(RateLimitSettingsView x, CancellationToken ct)
    {
        if (x.LoginMaxFailures is < 1 or > 100 || x.LoginWindowMinutes is < 1 or > 1440 || x.LoginBlockMinutes is < 1 or > 1440
            || x.RegisterPerHour is < 1 or > 10_000 || x.ChatMessagesPerMinute is < 1 or > 10_000 || x.RefreshPerMinute is < 1 or > 10_000)
            return Outcome<RateLimitSettingsView>.Fail(FailureKind.Invalid, "invalid_rate_limits", "RateLimitsInvalid");
        var s = await store.GetAsync(true, ct);
        s.LoginMaxFailures = x.LoginMaxFailures;
        s.LoginWindowMinutes = x.LoginWindowMinutes;
        s.LoginBlockMinutes = x.LoginBlockMinutes;
        s.RegisterPerHour = x.RegisterPerHour;
        s.ChatMessagesPerMinute = x.ChatMessagesPerMinute;
        s.RefreshPerMinute = x.RefreshPerMinute;
        s.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await store.SaveAsync(ct);
        var view = View(s);
        cache.Set(view);
        return Outcome<RateLimitSettingsView>.Success(view);
    }

    private static RateLimitSettingsView View(RateLimitSettings s) => new(s.LoginMaxFailures, s.LoginWindowMinutes,
        s.LoginBlockMinutes, s.RegisterPerHour, s.ChatMessagesPerMinute, s.RefreshPerMinute, s.UpdatedAt);
}
