using Bunit;
using EventEase.Components.Pages;
using EventEase.Services;

namespace EventEase.Tests;

public class AttendanceServiceTests
{
    [Fact]
    public void Check_in_and_undo_update_summary()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 9, 30, 0, TimeSpan.Zero));
        var service = new EventService(time: time);
        service.Register(EventEaseTestContext.ValidRegistration(1, "a@example.com", tickets: 3), out var a);
        service.Register(EventEaseTestContext.ValidRegistration(1, "b@example.com", tickets: 1), out _);

        Assert.True(service.SetCheckedIn(a!.Id, true));
        var summary = service.GetAttendanceSummary(1)!;

        Assert.Equal(2, summary.Registrations);
        Assert.Equal(4, summary.TicketsSold);
        Assert.Equal(3, summary.TicketsCheckedIn);
        Assert.Equal(75, summary.AttendanceRate);
        Assert.Equal(150 - 4, summary.SeatsRemaining);
        Assert.Equal(time.GetUtcNow(), service.GetAttendees(1)[0].CheckedInAt);

        Assert.True(service.SetCheckedIn(a.Id, false));
        Assert.Equal(0, service.GetAttendanceSummary(1)!.TicketsCheckedIn);
    }

    [Fact]
    public void Check_in_for_unknown_attendee_returns_false()
    {
        Assert.False(new EventService().SetCheckedIn(12345, true));
    }

    [Fact]
    public void Capacity_is_enforced()
    {
        var service = new EventService(); // event 4 has capacity 10
        RegistrationResult Book(string email, int tickets) =>
            service.Register(EventEaseTestContext.ValidRegistration(4, email, tickets));

        Assert.Equal(RegistrationResult.Success, Book("a@example.com", 5));
        Assert.Equal(RegistrationResult.Success, Book("b@example.com", 3));
        Assert.Equal(RegistrationResult.NotEnoughSeats, Book("c@example.com", 3));
        Assert.Equal(RegistrationResult.Success, Book("c@example.com", 2));
        Assert.Equal(RegistrationResult.SoldOut, Book("d@example.com", 1));
        Assert.Equal(0, service.GetSeatsRemaining(4));
    }

    [Fact]
    public void Changed_fires_for_registration_check_in_and_update()
    {
        var service = new EventService();
        var count = 0;
        service.Changed += () => count++;

        service.Register(EventEaseTestContext.ValidRegistration(1), out var a);
        service.SetCheckedIn(a!.Id, true);
        service.SetCheckedIn(a.Id, true); // no-op: already checked in
        service.Update(1, new() { Name = "Renamed", Date = new DateTime(2027, 1, 1), Location = "Leeds" });
        service.Register(EventEaseTestContext.ValidRegistration(1)); // duplicate: rejected, no change

        Assert.Equal(3, count);
    }

    [Fact]
    public void Demo_seed_adds_sample_attendees()
    {
        var service = new EventService(seedDemoAttendees: true);

        Assert.Equal(3, service.GetRegistrationCount(1));
        Assert.True(service.GetAttendanceSummaries().Sum(s => s.TicketsCheckedIn) > 0);
    }

    [Fact]
    public void Summaries_cover_all_events_in_date_order()
    {
        var summaries = new EventService(extraMockEvents: 1000).GetAttendanceSummaries();

        Assert.Equal(1005, summaries.Count);
        Assert.True(summaries.Zip(summaries.Skip(1)).All(p => p.First.Event.Date <= p.Second.Event.Date));
    }
}

public class AttendancePageTests : EventEaseTestContext
{
    [Fact]
    public void EventAttendance_check_in_button_updates_status_and_stats()
    {
        EventService.Register(ValidRegistration(1, "ada@example.com", tickets: 2));
        var cut = Render<EventAttendance>(p => p.Add(c => c.Id, 1));

        Assert.Contains("Not arrived", cut.Markup);
        cut.Find("tbody button").Click();

        cut.WaitForAssertion(() => Assert.Contains("Checked in", cut.Find("tbody .badge").TextContent));
        Assert.Contains("100%", cut.Markup);
        Assert.True(EventService.GetAttendees(1)[0].IsCheckedIn);

        cut.Find("tbody button").Click();
        cut.WaitForAssertion(() => Assert.Contains("Not arrived", cut.Markup));
    }

    [Fact]
    public void EventAttendance_search_filters_attendees()
    {
        EventService.Register(ValidRegistration(1, "ada@example.com"));
        EventService.Register(new() { EventId = 1, FullName = "Grace Hopper", Email = "grace@example.com", Tickets = 1, AcceptTerms = true });
        var cut = Render<EventAttendance>(p => p.Add(c => c.Id, 1));

        cut.Find("#attendeeSearch").Input("grace");

        Assert.Single(cut.FindAll("tbody tr"));
        Assert.Contains("Grace Hopper", cut.Find("tbody").TextContent);

        cut.Find("#attendeeSearch").Input("zzz");
        Assert.Contains("No attendees match", cut.Markup);
    }

    [Fact]
    public void EventAttendance_updates_live_when_someone_registers_elsewhere()
    {
        var cut = Render<EventAttendance>(p => p.Add(c => c.Id, 1));
        Assert.Contains("No one has registered yet", cut.Markup);

        EventService.Register(ValidRegistration(1)); // e.g. from another user's browser

        cut.WaitForAssertion(() => Assert.Contains("Ada Lovelace", cut.Markup));
    }

    [Fact]
    public void Attendance_overview_shows_totals()
    {
        EventService.Register(ValidRegistration(1, "a@example.com", tickets: 2), out var a);
        EventService.Register(ValidRegistration(2, "b@example.com", tickets: 2));
        EventService.SetCheckedIn(a!.Id, true);

        var cut = Render<Attendance>();

        var stats = cut.FindAll(".stat-value").Select(e => e.TextContent).ToList();
        Assert.Equal(["5", "2", "4", "50%"], stats);
    }
}
