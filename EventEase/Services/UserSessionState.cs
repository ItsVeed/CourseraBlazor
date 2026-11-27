using EventEase.Models;

namespace EventEase.Services;

/// <summary>
/// Per-user session state (registered as scoped, so one instance per browser connection/circuit).
/// Tracks who the user is, what they registered for and what they recently viewed, and persists it through
/// <see cref="ISessionStore"/> so the session continues across page reloads.
/// </summary>
/// <remarks>
/// Loading needs JS interop, so call <see cref="EnsureLoadedAsync"/> (or any mutator) only from
/// <c>OnAfterRenderAsync</c> or event handlers - never while prerendering.
/// </remarks>
public sealed class UserSessionState(ISessionStore store, TimeProvider time, ILogger<UserSessionState> logger)
{
    public const int MaxRecentlyViewed = 5;

    private readonly List<int> _registeredEventIds = [];
    private readonly List<int> _recentlyViewed = [];
    private Task? _loadTask;

    public bool IsLoaded { get; private set; }
    public string? UserName { get; private set; }
    public string? Email { get; private set; }
    public DateTimeOffset SessionStarted { get; private set; } = time.GetUtcNow();
    public IReadOnlyList<int> RegisteredEventIds => _registeredEventIds;

    /// <summary>Most recent first, at most <see cref="MaxRecentlyViewed"/> entries.</summary>
    public IReadOnlyList<int> RecentlyViewed => _recentlyViewed;

    public bool IsKnownUser => !string.IsNullOrWhiteSpace(Email);

    /// <summary>Raised whenever the session changes (including when it finishes loading).</summary>
    public event Action? Changed;

    /// <summary>Restores the persisted session once; later calls return the same task.</summary>
    public Task EnsureLoadedAsync() => _loadTask ??= LoadAsync();

    public async Task SetUserAsync(string name, string email)
    {
        await EnsureLoadedAsync();
        UserName = name.Trim();
        Email = email.Trim();
        await SaveAsync();
    }

    public async Task AddRegistrationAsync(int eventId, string name, string email)
    {
        await EnsureLoadedAsync();
        UserName = name.Trim();
        Email = email.Trim();
        if (!_registeredEventIds.Contains(eventId))
        {
            _registeredEventIds.Add(eventId);
        }
        await SaveAsync();
    }

    public async Task TrackViewAsync(int eventId)
    {
        await EnsureLoadedAsync();
        if (_recentlyViewed.Count > 0 && _recentlyViewed[0] == eventId)
        {
            return; // already the most recent - avoid a needless save
        }

        _recentlyViewed.Remove(eventId);
        _recentlyViewed.Insert(0, eventId);
        if (_recentlyViewed.Count > MaxRecentlyViewed)
        {
            _recentlyViewed.RemoveRange(MaxRecentlyViewed, _recentlyViewed.Count - MaxRecentlyViewed);
        }
        await SaveAsync();
    }

    /// <summary>Forgets the user and starts a fresh session.</summary>
    public async Task EndSessionAsync()
    {
        await EnsureLoadedAsync();
        UserName = null;
        Email = null;
        _registeredEventIds.Clear();
        _recentlyViewed.Clear();
        SessionStarted = time.GetUtcNow();

        try
        {
            await store.ClearAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not clear the stored user session.");
        }

        Changed?.Invoke();
    }

    private async Task LoadAsync()
    {
        try
        {
            if (await store.LoadAsync() is { } snapshot)
            {
                Apply(snapshot);
            }
        }
        catch (Exception ex)
        {
            // Tampered/undecryptable data, storage unavailable, etc. - start a fresh session rather than failing.
            logger.LogWarning(ex, "Could not restore the user session; starting a new one.");
        }

        IsLoaded = true;
        Changed?.Invoke();
    }

    private void Apply(SessionSnapshot snapshot)
    {
        UserName = snapshot.UserName;
        Email = snapshot.Email;
        if (snapshot.SessionStarted != default && snapshot.SessionStarted <= time.GetUtcNow())
        {
            SessionStarted = snapshot.SessionStarted;
        }

        _registeredEventIds.Clear();
        _registeredEventIds.AddRange((snapshot.RegisteredEventIds ?? []).Where(id => id > 0).Distinct());
        _recentlyViewed.Clear();
        _recentlyViewed.AddRange((snapshot.RecentlyViewed ?? []).Where(id => id > 0).Distinct().Take(MaxRecentlyViewed));
    }

    private async Task SaveAsync()
    {
        Changed?.Invoke();
        try
        {
            await store.SaveAsync(new SessionSnapshot
            {
                UserName = UserName,
                Email = Email,
                SessionStarted = SessionStarted,
                RegisteredEventIds = [.. _registeredEventIds],
                RecentlyViewed = [.. _recentlyViewed],
            });
        }
        catch (Exception ex)
        {
            // In-memory state is still correct for this connection; only reload continuity is affected.
            logger.LogWarning(ex, "Could not persist the user session.");
        }
    }
}
