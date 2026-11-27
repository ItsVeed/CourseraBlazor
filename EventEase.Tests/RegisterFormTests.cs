using Bunit;
using EventEase.Components.Pages;

namespace EventEase.Tests;

public class RegisterFormTests : EventEaseTestContext
{
    private IRenderedComponent<Register> RenderForm(int eventId = 2) => Render<Register>(p => p.Add(c => c.Id, eventId));

    private static void Fill(IRenderedComponent<Register> cut, string name = "Ada Lovelace", string email = "ada@example.com",
        string phone = "", string tickets = "1", bool terms = true)
    {
        cut.Find("#fullName").Change(name);
        cut.Find("#email").Change(email);
        cut.Find("#phone").Change(phone);
        cut.Find("#tickets").Change(tickets);
        cut.Find("#acceptTerms").Change(terms);
    }

    [Fact]
    public void Valid_submission_shows_confirmation_and_updates_session()
    {
        var cut = RenderForm();

        Fill(cut, tickets: "2", phone: "+44 7700 900123");
        cut.Find("form").Submit();

        Assert.Equal("You're registered!", cut.Find("h1").TextContent);
        Assert.Contains("2 tickets", cut.Markup);
        var attendee = Assert.Single(EventService.GetAttendees(2));
        Assert.Equal("+44 7700 900123", attendee.Phone);
        Assert.Equal("Ada Lovelace", Session.UserName);
        Assert.Equal([2], Session.RegisteredEventIds);
        Assert.Equal([2], SessionStore.Stored!.RegisteredEventIds);
    }

    [Fact]
    public void Empty_form_shows_all_required_errors()
    {
        var cut = RenderForm();

        cut.Find("form").Submit();

        Assert.Contains("Please enter your full name.", cut.Markup);
        Assert.Contains("Please enter your email address.", cut.Markup);
        Assert.Contains("You must accept the terms and conditions.", cut.Markup);
        Assert.Empty(EventService.GetAttendees(2));
    }

    [Theory]
    [InlineData("A", "between 2 and 100")]
    [InlineData("R2-D2", "can only contain letters")]
    [InlineData("<script>", "can only contain letters")]
    public void Invalid_name_is_rejected(string name, string expected)
    {
        var cut = RenderForm();

        Fill(cut, name: name);
        cut.Find("form").Submit();

        Assert.Contains(expected, cut.Markup);
        Assert.Empty(EventService.GetAttendees(2));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("ada@")]
    public void Invalid_email_is_rejected(string email)
    {
        var cut = RenderForm();

        Fill(cut, email: email);
        cut.Find("form").Submit();

        Assert.Contains("Please enter a valid email address.", cut.Markup);
    }

    [Fact]
    public void Invalid_phone_is_rejected()
    {
        var cut = RenderForm();

        Fill(cut, phone: "call me maybe");
        cut.Find("form").Submit();

        Assert.Contains("Please enter a valid phone number.", cut.Markup);
    }

    [Theory]
    [InlineData("0", "between 1 and 5")]
    [InlineData("6", "between 1 and 5")]
    [InlineData("abc", "whole number of tickets")]
    public void Invalid_ticket_count_is_rejected(string tickets, string expected)
    {
        var cut = RenderForm();

        Fill(cut, tickets: tickets);
        cut.Find("form").Submit();

        Assert.Contains(expected, cut.Markup);
        Assert.Empty(EventService.GetAttendees(2));
    }

    [Fact]
    public void Terms_not_accepted_is_rejected()
    {
        var cut = RenderForm();

        Fill(cut, terms: false);
        cut.Find("form").Submit();

        Assert.Contains("You must accept the terms and conditions.", cut.Markup);
    }

    [Fact]
    public void Duplicate_email_shows_error_and_clears_when_email_changes()
    {
        EventService.Register(ValidRegistration(2));
        var cut = RenderForm();

        Fill(cut, email: "ADA@example.com");
        cut.Find("form").Submit();
        Assert.Contains("already registered", cut.Markup);

        cut.Find("#email").Change("someone.else@example.com");
        Assert.DoesNotContain("already registered", cut.Markup);
        cut.Find("form").Submit();
        Assert.Equal("You're registered!", cut.Find("h1").TextContent);
    }

    [Fact]
    public void Requesting_more_tickets_than_remain_shows_seats_left()
    {
        EventService.Register(ValidRegistration(4, "a@example.com", tickets: 5));
        EventService.Register(ValidRegistration(4, "b@example.com", tickets: 3)); // 2 of 10 left
        var cut = RenderForm(4);

        Fill(cut, tickets: "3");
        cut.Find("form").Submit();

        Assert.Contains("Only 2 seats are left", cut.Markup);
        Assert.Equal(2, EventService.GetSeatsRemaining(4));
    }

    [Fact]
    public void Sold_out_event_shows_message_instead_of_form()
    {
        EventService.Register(ValidRegistration(4, "a@example.com", tickets: 5));
        EventService.Register(ValidRegistration(4, "b@example.com", tickets: 5));

        var cut = RenderForm(4);

        Assert.Contains("This event is sold out", cut.Markup);
        Assert.Empty(cut.FindAll("form"));
    }

    [Fact]
    public void Form_is_prefilled_from_existing_session()
    {
        SessionStore.Stored = new() { UserName = "Grace Hopper", Email = "grace@example.com", SessionStarted = DateTimeOffset.UtcNow };

        var cut = RenderForm();

        cut.WaitForAssertion(() => Assert.Equal("Grace Hopper", cut.Find("#fullName").GetAttribute("value")));
        Assert.Equal("grace@example.com", cut.Find("#email").GetAttribute("value"));
    }
}
