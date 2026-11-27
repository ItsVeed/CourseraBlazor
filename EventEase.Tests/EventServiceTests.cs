using System.Diagnostics;
using EventEase.Models;
using EventEase.Services;
using Xunit.Abstractions;

namespace EventEase.Tests;

public class EventServiceTests(ITestOutputHelper output)
{
    [Fact]
    public void GetAll_returns_events_sorted_by_date()
    {
        var events = new EventService(extraMockEvents: 500).GetAll();

        Assert.Equal(505, events.Count);
        Assert.True(events.Zip(events.Skip(1)).All(p => p.First.Date <= p.Second.Date));
    }

    [Fact]
    public void GetAll_returns_cached_snapshot_until_data_changes()
    {
        var service = new EventService();
        var first = service.GetAll();

        Assert.Same(first, service.GetAll());

        service.Update(1, new EventEditModel { Name = "Changed", Date = new DateTime(2027, 1, 1), Location = "X" });
        Assert.NotSame(first, service.GetAll());
    }

    [Fact]
    public void GetById_returns_null_for_unknown_id()
    {
        var service = new EventService();

        Assert.NotNull(service.GetById(1));
        Assert.Null(service.GetById(0));
        Assert.Null(service.GetById(-1));
        Assert.Null(service.GetById(int.MaxValue));
    }

    [Theory]
    [InlineData(null, "2027-01-01", "Venue")]
    [InlineData("  ", "2027-01-01", "Venue")]
    [InlineData("Ok name", null, "Venue")]
    [InlineData("Ok name", "1900-01-01", "Venue")]
    [InlineData("Ok name", "2027-01-01", "")]
    public void Update_rejects_invalid_drafts(string? name, string? date, string? location)
    {
        var service = new EventService();
        var draft = new EventEditModel
        {
            Name = name,
            Date = date is null ? null : DateTime.Parse(date),
            Location = location,
        };

        Assert.False(service.Update(1, draft));
        Assert.Equal("Tech Leaders Summit", service.GetById(1)!.Name);
    }

    [Fact]
    public void Update_trims_values_and_rejects_unknown_id()
    {
        var service = new EventService();
        var draft = new EventEditModel { Name = "  Trimmed  ", Date = new DateTime(2027, 2, 2), Location = " Leeds " };

        Assert.True(service.Update(1, draft));
        Assert.Equal("Trimmed", service.GetById(1)!.Name);
        Assert.Equal("Leeds", service.GetById(1)!.Location);
        Assert.False(service.Update(999, draft));
    }

    [Fact]
    public void Register_rejects_duplicates_invalid_and_unknown_events()
    {
        var service = new EventService();

        Assert.Equal(RegistrationResult.Success,
            service.Register(new Registration { EventId = 1, FullName = "Ada", Email = "a@example.com", AcceptTerms = true }));
        Assert.Equal(RegistrationResult.AlreadyRegistered,
            service.Register(new Registration { EventId = 1, FullName = "Ada", Email = " A@Example.com ", AcceptTerms = true }));
        Assert.Equal(RegistrationResult.Invalid,
            service.Register(new Registration { EventId = 1, FullName = "", Email = "bad" }));
        Assert.Equal(RegistrationResult.EventNotFound,
            service.Register(new Registration { EventId = 999, FullName = "Ada", Email = "a@example.com", AcceptTerms = true }));
        Assert.Equal(1, service.GetRegistrationCount(1));
    }

    [Fact]
    public void Large_dataset_lookups_and_listing_are_fast()
    {
        var service = new EventService(extraMockEvents: 100_000);

        var sw = Stopwatch.StartNew();
        for (var i = 0; i < 10_000; i++)
        {
            _ = service.GetAll();
            _ = service.GetById(i * 7 % 100_000 + 1);
        }
        sw.Stop();

        output.WriteLine($"10,000 GetAll + GetById calls over 100,005 events: {sw.Elapsed.TotalMilliseconds:F1} ms");
        Assert.True(sw.ElapsedMilliseconds < 500, $"Took {sw.ElapsedMilliseconds} ms");
    }
}
