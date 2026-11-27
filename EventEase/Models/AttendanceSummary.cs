namespace EventEase.Models;

/// <summary>Participation figures for one event.</summary>
public sealed record AttendanceSummary(Event Event, int Registrations, int TicketsSold, int TicketsCheckedIn)
{
    public int Capacity => Event.Capacity;

    public int SeatsRemaining => Math.Max(0, Capacity - TicketsSold);

    /// <summary>Percentage of capacity that has been booked (0–100).</summary>
    public int PercentSold => Capacity == 0 ? 0 : (int)Math.Round(TicketsSold * 100.0 / Capacity);

    /// <summary>Percentage of booked tickets that have checked in (0–100).</summary>
    public int AttendanceRate => TicketsSold == 0 ? 0 : (int)Math.Round(TicketsCheckedIn * 100.0 / TicketsSold);
}
