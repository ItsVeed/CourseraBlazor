using EventEase.Components;
using EventEase.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton(TimeProvider.System);

// Shared, in-memory event/attendance store.
// EventEase:MockEventCount adds generated events for performance testing; EventEase:SeedDemoAttendees adds sample registrations.
builder.Services.AddSingleton(sp => new EventService(
    extraMockEvents: builder.Configuration.GetValue("EventEase:MockEventCount", 0),
    seedDemoAttendees: builder.Configuration.GetValue("EventEase:SeedDemoAttendees", true),
    time: sp.GetRequiredService<TimeProvider>()));

// Per-user session state (one per circuit), persisted to encrypted browser session storage.
builder.Services.AddScoped<ISessionStore, BrowserSessionStore>();
builder.Services.AddScoped<UserSessionState>();

builder.Services.AddHealthChecks();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. See https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/healthz");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
