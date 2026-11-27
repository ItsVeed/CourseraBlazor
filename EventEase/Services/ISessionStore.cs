using EventEase.Models;

namespace EventEase.Services;

/// <summary>Persists the user's session between page loads. Abstracted so it can be faked in tests.</summary>
public interface ISessionStore
{
    Task<SessionSnapshot?> LoadAsync();
    Task SaveAsync(SessionSnapshot snapshot);
    Task ClearAsync();
}
