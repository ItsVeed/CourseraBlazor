using Bunit;
using EventEase.Components.Shared;
using EventEase.Models;

namespace EventEase.Tests;

public class EventCardTests : BunitContext
{
    private static Event SampleEvent() => new()
    {
        Id = 7,
        Name = "Original Name",
        Date = new DateTime(2027, 5, 1),
        Location = "Original Venue",
    };

    private IRenderedComponent<EventCard> RenderEditable(Event evt, Func<EventEditModel, Task<bool>> onSave) =>
        Render<EventCard>(p => p
            .Add(c => c.Event, evt)
            .Add(c => c.Editable, true)
            .Add(c => c.OnSave, onSave));

    [Fact]
    public void Displays_name_date_and_location()
    {
        var cut = Render<EventCard>(p => p.Add(c => c.Event, SampleEvent()));

        Assert.Contains("Original Name", cut.Find(".card-title").TextContent);
        Assert.Contains("Sat, 1 May 2027", cut.Markup);
        Assert.Contains("Original Venue", cut.Markup);
        Assert.NotNull(cut.Find("a[href='events/7']"));
        Assert.NotNull(cut.Find("a[href='events/7/register']"));
    }

    [Fact]
    public void Null_event_renders_placeholder_instead_of_throwing()
    {
        var cut = Render<EventCard>(p => p.Add(c => c.Event, (Event?)null));

        Assert.Contains("Event unavailable", cut.Markup);
    }

    [Fact]
    public void Typing_updates_preview_live_without_changing_source_event()
    {
        var evt = SampleEvent();
        var cut = RenderEditable(evt, _ => Task.FromResult(true));

        cut.Find("#name-7").Input("Live Preview Name");

        Assert.Equal("Live Preview Name", cut.Find(".card-title").TextContent);
        Assert.Equal("Original Name", evt.Name);
    }

    [Theory]
    [InlineData("", "Event name is required.")]
    [InlineData("   ", "Event name is required.")]
    [InlineData("ab", "Event name must be at least 3 characters.")]
    [InlineData(" a ", "Event name must be at least 3 characters.")]
    public void Invalid_name_shows_error_and_is_not_saved(string name, string expectedError)
    {
        var saved = false;
        var cut = RenderEditable(SampleEvent(), _ => { saved = true; return Task.FromResult(true); });

        cut.Find("#name-7").Input(name);
        cut.Find("form").Submit();

        Assert.Contains(expectedError, cut.Markup);
        Assert.False(saved);
    }

    [Fact]
    public void Too_long_name_shows_error_and_is_not_saved()
    {
        var saved = false;
        var cut = RenderEditable(SampleEvent(), _ => { saved = true; return Task.FromResult(true); });

        cut.Find("#name-7").Input(new string('x', 101));
        cut.Find("form").Submit();

        Assert.Contains("100 characters or fewer", cut.Markup);
        Assert.False(saved);
    }

    [Fact]
    public void Empty_location_shows_error_and_is_not_saved()
    {
        var saved = false;
        var cut = RenderEditable(SampleEvent(), _ => { saved = true; return Task.FromResult(true); });

        cut.Find("#location-7").Input("");
        cut.Find("form").Submit();

        Assert.Contains("Location is required.", cut.Markup);
        Assert.False(saved);
    }

    [Fact]
    public void Cleared_date_shows_required_error_and_is_not_saved()
    {
        var saved = false;
        var cut = RenderEditable(SampleEvent(), _ => { saved = true; return Task.FromResult(true); });

        cut.Find("#date-7").Change("");
        cut.Find("form").Submit();

        Assert.Contains("Event date is required.", cut.Markup);
        Assert.False(saved);
    }

    [Fact]
    public void Out_of_range_date_shows_error_and_is_not_saved()
    {
        var saved = false;
        var cut = RenderEditable(SampleEvent(), _ => { saved = true; return Task.FromResult(true); });

        cut.Find("#date-7").Change("1999-12-31");
        cut.Find("form").Submit();

        Assert.Contains("Event date must be between", cut.Markup);
        Assert.False(saved);
    }

    [Fact]
    public void Valid_edit_is_passed_to_OnSave()
    {
        EventEditModel? savedDraft = null;
        var cut = RenderEditable(SampleEvent(), d => { savedDraft = d; return Task.FromResult(true); });

        cut.Find("#name-7").Input("New Name");
        cut.Find("#date-7").Change("2027-08-15");
        cut.Find("#location-7").Input("New Venue");
        cut.Find("form").Submit();

        Assert.NotNull(savedDraft);
        Assert.Equal("New Name", savedDraft!.Name);
        Assert.Equal(new DateTime(2027, 8, 15), savedDraft.Date);
        Assert.Equal("New Venue", savedDraft.Location);
        Assert.Contains("Saved.", cut.Markup);
    }

    [Fact]
    public void Reset_restores_original_values()
    {
        var cut = RenderEditable(SampleEvent(), _ => Task.FromResult(true));

        cut.Find("#name-7").Input("Something Else");
        cut.Find("button[type=button]").Click();

        Assert.Equal("Original Name", cut.Find(".card-title").TextContent);
        Assert.Equal("Original Name", cut.Find("#name-7").GetAttribute("value"));
    }
}
