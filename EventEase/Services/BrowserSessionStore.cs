using EventEase.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace EventEase.Services;

/// <summary>
/// Stores the session in the browser's sessionStorage, encrypted and signed with ASP.NET Core Data Protection
/// so it can't be read or tampered with client-side. Survives page reloads; cleared when the tab closes.
/// Requires JS interop, so it must not be used during prerendering.
/// </summary>
public sealed class BrowserSessionStore(ProtectedSessionStorage storage) : ISessionStore
{
    private const string Key = "eventease.session";

    public async Task<SessionSnapshot?> LoadAsync()
    {
        var result = await storage.GetAsync<SessionSnapshot>(Key);
        return result.Success ? result.Value : null;
    }

    public async Task SaveAsync(SessionSnapshot snapshot) => await storage.SetAsync(Key, snapshot);

    public async Task ClearAsync() => await storage.DeleteAsync(Key);
}
