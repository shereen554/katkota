namespace Ecommerce.Domain.Security;

/// <summary>
/// Request limits managed by the Admin (one row, Id = 1). Login throttling blocks an IP + email pair after
/// LoginMaxFailures wrong passwords within LoginWindowMinutes, for LoginBlockMinutes.
/// </summary>
public class RateLimitSettings
{
    public const int SingletonId = 1;
    public int Id { get; set; } = SingletonId;
    public int LoginMaxFailures { get; set; } = 5;
    public int LoginWindowMinutes { get; set; } = 15;
    public int LoginBlockMinutes { get; set; } = 15;
    /// <summary>New accounts per IP per hour.</summary>
    public int RegisterPerHour { get; set; } = 5;
    /// <summary>Chat messages per user per minute.</summary>
    public int ChatMessagesPerMinute { get; set; } = 20;
    /// <summary>Token refreshes per IP per minute.</summary>
    public int RefreshPerMinute { get; set; } = 30;
    public DateTime? UpdatedAt { get; set; }
}
