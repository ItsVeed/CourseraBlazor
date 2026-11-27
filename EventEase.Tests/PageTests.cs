using Bunit;
using EventEase.Components.Pages;

namespace EventEase.Tests;

public class PageTests : EventEaseTestContext
{
    [Fact]
    public void NotFound_page_shows_message_with_path()
    {
        var cut = Render<NotFound>(p => p.Add(c => c.Path, "does/not/exist"));

        Assert.Contains("Page not found", cut.Find("h1").TextContent);
        Assert.Contains("/does/not/exist", cut.Markup);
        Assert.NotNull(cut.Find("a[href='events']"));
    }

    [Fact]
    public void EventDetails_with_unknown_id_shows_not_found()
    {
        var cut = Render<EventDetails>(p => p.Add(c => c.Id, 999));

        Assert.Equal("Event not found", cut.Find("h1").TextContent);
    }

    [Fact]
    public void Register_with_unknown_id_shows_not_found()
    {
        var cut = Render<Register>(p => p.Add(c => c.Id, 999));

        Assert.Equal("Event not found", cut.Find("h1").TextContent);
    }

    [Fact]
    public void EventAttendance_with_unknown_id_shows_not_found()
    {
        var cut = Render<EventAttendance>(p => p.Add(c => c.Id, 999));

        Assert.Equal("Event not found", cut.Find("h1").TextContent);
    }

    [Fact]
    public void EventDetails_saves_valid_edit_to_service()
    {
        var cut = Render<EventDetails>(p => p.Add(c => c.Id, 2));

        cut.Find("#name-2").Input("Renamed Gala");
        cut.Find("form").Submit();

        Assert.Equal("Renamed Gala", EventService.GetById(2)!.Name);
        Assert.Equal("Renamed Gala", cut.Find("h1").TextContent);
    }

    [Fact]
    public void EventDetails_does_not_save_invalid_edit()
    {
        var cut = Render<EventDetails>(p => p.Add(c => c.Id, 2));

        cut.Find("#name-2").Input("");
        cut.Find("form").Submit();

        Assert.Equal("Annual Charity Gala", EventService.GetById(2)!.Name);
    }

    [Fact]
    public void EventDetails_records_view_in_session()
    {
        Render<EventDetails>(p => p.Add(c => c.Id, 3));

        Assert.Equal([3], Session.RecentlyViewed);
        Assert.Equal([3], SessionStore.Stored!.RecentlyViewed);
    }

    [Fact]
    public void EventDetails_shows_seats_left_and_hides_register_when_sold_out()
    {
        EventService.Register(ValidRegistration(4, "a@example.com", tickets: 5));
        EventService.Register(ValidRegistration(4, "b@example.com", tickets: 5)); // capacity 10

        var cut = Render<EventDetails>(p => p.Add(c => c.Id, 4));

        Assert.Contains("Sold out", cut.Markup);
        Assert.Empty(cut.FindAll("a[href='events/4/register']"));
    }
}
