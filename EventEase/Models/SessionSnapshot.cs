namespace EventEase.Models;

/// <summary>Serializable copy of a user's session, persisted in browser session storage.</summary>
public sealed class SessionSnapshot
{
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public DateTimeOffset SessionStarted { get; set; }
    public int[] RegisteredEventIds { get; set; } = [];
    public int[] RecentlyViewed { get; set; } = [];
}
