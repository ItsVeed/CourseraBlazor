using Bunit;
using EventEase.Components.Pages;
using EventEase.Components.Shared;
using EventEase.Models;

namespace EventEase.Tests;

public class UserSessionStateTests
{
    [Fact]
    public async Task Session_survives_a_reload()
    {
        var store = new InMemorySessionStore();
        var first = EventEaseTestContext.NewSession(store);
        await first.AddRegistrationAsync(2, "Ada Lovelace", "ada@example.com");
        await first.TrackViewAsync(5);

        // A page reload creates a new circuit and therefore a new scoped UserSessionState.
        var reloaded = EventEaseTestContext.NewSession(store);
        await reloaded.EnsureLoadedAsync();

        Assert.True(reloaded.IsKnownUser);
        Assert.Equal("Ada Lovelace", reloaded.UserName);
        Assert.Equal([2], reloaded.RegisteredEventIds);
        Assert.Equal([5], reloaded.RecentlyViewed);
        Assert.Equal(first.SessionStarted, reloaded.SessionStarted);
    }

    [Fact]
    public async Task Recently_viewed_is_most_recent_first_without_duplicates_and_capped()
    {
        var session = EventEaseTestContext.NewSession(new InMemorySessionStore());

        foreach (var id in new[] { 1, 2, 3, 4, 5, 6, 2 })
        {
            await session.TrackViewAsync(id);
        }

        Assert.Equal([2, 6, 5, 4, 3], session.RecentlyViewed);
    }

    [Fact]
    public async Task Repeated_view_of_same_event_does_not_save_again()
    {
        var store = new InMemorySessionStore();
        var session = EventEaseTestContext.NewSession(store);

        await session.TrackViewAsync(1);
        await session.TrackViewAsync(1);

        Assert.Equal(1, store.SaveCount);
    }

    [Fact]
    public async Task Registering_twice_for_same_event_is_recorded_once()
    {
        var session = EventEaseTestContext.NewSession(new InMemorySessionStore());

        await session.AddRegistrationAsync(1, "Ada", "ada@example.com");
        await session.AddRegistrationAsync(1, "Ada", "ada@example.com");

        Assert.Equal([1], session.RegisteredEventIds);
    }

    [Fact]
    public async Task EndSession_clears_state_and_storage()
    {
        var store = new InMemorySessionStore();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 20, 9, 0, 0, TimeSpan.Zero));
        var session = EventEaseTestContext.NewSession(store, time);
        await session.AddRegistrationAsync(1, "Ada", "ada@example.com");
        time.Advance(TimeSpan.FromHours(1));

        await session.EndSessionAsync();

        Assert.False(session.IsKnownUser);
        Assert.Empty(session.RegisteredEventIds);
        Assert.Null(store.Stored);
        Assert.Equal(time.GetUtcNow(), session.SessionStarted);
    }

    [Fact]
    public async Task Unreadable_storage_starts_a_fresh_session()
    {
        var session = EventEaseTestContext.NewSession(new InMemorySessionStore { ThrowOnLoad = true });

        await session.EnsureLoadedAsync();

        Assert.True(session.IsLoaded);
        Assert.False(session.IsKnownUser);
    }

    [Fact]
    public async Task Failed_save_keeps_in_memory_state()
    {
        var session = EventEaseTestContext.NewSession(new InMemorySessionStore { ThrowOnSave = true });

        await session.SetUserAsync("Ada", "ada@example.com");

        Assert.Equal("Ada", session.UserName);
    }

    [Fact]
    public async Task Malformed_snapshot_is_sanitized()
    {
        var store = new InMemorySessionStore
        {
            Stored = new SessionSnapshot
            {
                UserName = "Ada",
                Email = "ada@example.com",
                SessionStarted = DateTimeOffset.UtcNow.AddDays(10), // in the future - ignored
                RegisteredEventIds = [1, 1, -4, 0, 2],
                RecentlyViewed = [9, 8, 7, 6, 5, 4, 3],
            },
        };
        var session = EventEaseTestContext.NewSession(store);

        await session.EnsureLoadedAsync();

        Assert.Equal([1, 2], session.RegisteredEventIds);
        Assert.Equal(UserSessionStateLimits.Max, session.RecentlyViewed.Count);
        Assert.True(session.SessionStarted <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Changed_fires_on_load_and_updates()
    {
        var session = EventEaseTestContext.NewSession(new InMemorySessionStore());
        var count = 0;
        session.Changed += () => count++;

        await session.EnsureLoadedAsync();
        await session.TrackViewAsync(1);

        Assert.Equal(2, count);
    }

    private static class UserSessionStateLimits
    {
        public const int Max = Services.UserSessionState.MaxRecentlyViewed;
    }
}

public class SessionUiTests : EventEaseTestContext
{
    [Fact]
    public void SessionTracker_shows_guest_then_user_after_registration()
    {
        var tracker = Render<SessionTracker>();
        tracker.WaitForAssertion(() => Assert.Contains("Guest", tracker.Markup));

        var form = Render<Register>(p => p.Add(c => c.Id, 1));
        form.Find("#fullName").Change("Ada Lovelace");
        form.Find("#email").Change("ada@example.com");
        form.Find("#acceptTerms").Change(true);
        form.Find("form").Submit();

        tracker.WaitForAssertion(() =>
        {
            Assert.Contains("Signed in as", tracker.Markup);
            Assert.Contains("Ada Lovelace", tracker.Markup);
            Assert.Contains("1 registration", tracker.Markup);
        });
    }

    [Fact]
    public void MySession_lists_registrations_with_live_check_in_status()
    {
        EventService.Register(ValidRegistration(1), out var attendee);
        SessionStore.Stored = new() { UserName = "Ada Lovelace", Email = "ada@example.com", RegisteredEventIds = [1], SessionStarted = DateTimeOffset.UtcNow };

        var cut = Render<MySession>();
        cut.WaitForAssertion(() => Assert.Contains("Tech Leaders Summit", cut.Markup));
        Assert.Contains("Registered", cut.Find(".badge").TextContent);

        EventService.SetCheckedIn(attendee!.Id, true);

        cut.WaitForAssertion(() => Assert.Contains("Checked in", cut.Find(".badge").TextContent));
    }

    [Fact]
    public void MySession_can_start_and_end_a_session()
    {
        var cut = Render<MySession>();
        cut.WaitForAssertion(() => Assert.Contains("Start your session", cut.Markup));

        cut.Find("#profileName").Change("Grace Hopper");
        cut.Find("#profileEmail").Change("grace@example.com");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("grace@example.com", cut.Markup));
        Assert.Equal("Grace Hopper", Session.UserName);

        cut.Find("button.btn-outline-danger").Click();

        cut.WaitForAssertion(() => Assert.Contains("Start your session", cut.Markup));
        Assert.Null(SessionStore.Stored);
    }

    [Fact]
    public void MySession_profile_form_validates_input()
    {
        var cut = Render<MySession>();
        cut.WaitForAssertion(() => Assert.Contains("Start your session", cut.Markup));

        cut.Find("#profileEmail").Change("nope");
        cut.Find("form").Submit();

        Assert.Contains("Please enter your name.", cut.Markup);
        Assert.Contains("Please enter a valid email address.", cut.Markup);
        Assert.False(Session.IsKnownUser);
    }
}
