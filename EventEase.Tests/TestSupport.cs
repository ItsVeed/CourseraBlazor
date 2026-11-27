using Bunit;
using EventEase.Models;
using EventEase.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventEase.Tests;

/// <summary>In-memory stand-in for browser session storage.</summary>
public sealed class InMemorySessionStore : ISessionStore
{
    public SessionSnapshot? Stored { get; set; }
    public bool ThrowOnLoad { get; set; }
    public bool ThrowOnSave { get; set; }
    public int SaveCount { get; private set; }

    public Task<SessionSnapshot?> LoadAsync() =>
        ThrowOnLoad ? throw new InvalidOperationException("storage unavailable") : Task.FromResult(Stored);

    public Task SaveAsync(SessionSnapshot snapshot)
    {
        if (ThrowOnSave)
        {
            throw new InvalidOperationException("storage unavailable");
        }
        SaveCount++;
        Stored = snapshot;
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        Stored = null;
        return Task.CompletedTask;
    }
}

/// <summary>bUnit context with the app's services registered against in-memory fakes.</summary>
public abstract class EventEaseTestContext : BunitContext
{
    protected EventService EventService { get; } = new();
    protected InMemorySessionStore SessionStore { get; } = new();
    protected UserSessionState Session { get; }

    protected EventEaseTestContext()
    {
        Session = NewSession(SessionStore);
        Services.AddSingleton(EventService);
        Services.AddSingleton<ISessionStore>(SessionStore);
        Services.AddSingleton(Session);
    }

    public static UserSessionState NewSession(ISessionStore store, TimeProvider? time = null) =>
        new(store, time ?? TimeProvider.System, NullLogger<UserSessionState>.Instance);

    public static Registration ValidRegistration(int eventId, string email = "ada@example.com", int tickets = 1) => new()
    {
        EventId = eventId,
        FullName = "Ada Lovelace",
        Email = email,
        Tickets = tickets,
        AcceptTerms = true,
    };
}

/// <summary>Manually advanced clock for deterministic timestamps.</summary>
public sealed class FakeTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset now = start;

    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan by) => now += by;
}
