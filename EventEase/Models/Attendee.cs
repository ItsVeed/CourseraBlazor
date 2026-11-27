namespace EventEase.Models;

/// <summary>A stored, immutable registration. Check-in creates a new copy via <c>with</c>.</summary>
public sealed record Attendee
{
    public required int Id { get; init; }
    public required int EventId { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
    public required int Tickets { get; init; }
    public required DateTimeOffset RegisteredAt { get; init; }
    public DateTimeOffset? CheckedInAt { get; init; }

    public bool IsCheckedIn => CheckedInAt is not null;
}
