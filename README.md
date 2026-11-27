# EventEase

A Blazor (.NET 9, Interactive Server) web app for browsing, registering for and tracking attendance at corporate and social events.

## Features

| Area | What it does | Where |
|---|---|---|
| Event list | Virtualized list of events (fast with 10,000+ items) | `Components/Pages/EventList.razor` |
| Event card | Reusable card; validated two-way-bound edit mode with Save/Reset | `Components/Shared/EventCard.razor` |
| Event details | Description, seats left, inline editing, links to register/attendance | `Components/Pages/EventDetails.razor` |
| Registration form | Name, email, optional phone, tickets (1–5), terms; capacity, duplicate and sold-out handling | `Components/Pages/Register.razor`, `Models/Registration.cs` |
| User session tracker | Per-user state (who you are, registrations, recently viewed) persisted to encrypted browser session storage, so it survives reloads | `Services/UserSessionState.cs`, `Components/Shared/SessionTracker.razor`, `Components/Pages/MySession.razor` |
| Attendance tracker | Overview of bookings/check-ins for all events, per-event attendee list with search and check-in; updates live across browsers | `Components/Pages/Attendance.razor`, `Components/Pages/EventAttendance.razor` |
| Routing & errors | `int:min(1)` route constraints, catch-all 404 page with real 404 status, `ErrorBoundary` in the layout | `Components/Pages/NotFound.razor`, `Components/Shared/NotFoundMessage.razor`, `Components/Layout/MainLayout.razor` |
| Health check | `GET /healthz` returns `Healthy` | `Program.cs` |

Routes: `/` · `/events` · `/events/{id}` · `/events/{id}/register` · `/events/{id}/attendance` · `/attendance` · `/session` · `/healthz`

## Run locally

```bash
dotnet run --project EventEase
```

Then open the URL printed in the console. Or open `EventEase.sln` in Visual Studio and press F5.

## Test

```bash
dotnet test
```

71 xUnit + bUnit tests cover the event card validation, registration form rules, session persistence, attendance tracking, routing/not-found handling and service performance.

## Configuration

`EventEase/appsettings.json`:

| Setting | Default | Purpose |
|---|---|---|
| `EventEase:MockEventCount` | `0` | Adds generated events, for performance testing (e.g. `10000`) |
| `EventEase:SeedDemoAttendees` | `true` | Adds sample registrations so the attendance tracker has data |

Any setting can be overridden with an environment variable, e.g. `EventEase__MockEventCount=10000`.

## Deploy

```bash
dotnet publish EventEase/EventEase.csproj -c Release -o publish
```

The `publish/` folder is a framework-dependent app (requires the ASP.NET Core 9 runtime) that runs with `dotnet EventEase.dll` behind IIS (a `web.config` is included), as a Linux service behind a reverse proxy, or on Azure App Service (`az webapp up --runtime "DOTNETCORE:9.0"` from the `EventEase` folder).

Production notes:
- Blazor Server keeps a live connection per user: enable **WebSockets** and, when scaling out, **sticky sessions** (ARR affinity on App Service), or use Azure SignalR Service.
- Data is held **in memory** (`EventService`) and resets when the app restarts. Replace it with a database (e.g. EF Core) before real use.
- Session storage is encrypted with ASP.NET Core Data Protection. On multiple servers, configure a shared Data Protection key store.
- There is no authentication: the attendance pages are open to anyone. Add authentication/authorization before exposing check-in to the public.

## Project layout

```
EventEase/            Blazor app
  Components/         Layout, pages and shared components
  Models/             Event, Registration, Attendee, AttendanceSummary, session/profile models
  Services/           EventService (data + attendance), UserSessionState, session storage
EventEase.Tests/      xUnit + bUnit tests
```
