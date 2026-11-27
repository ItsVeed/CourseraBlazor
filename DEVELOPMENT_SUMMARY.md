# EventEase: Development Summary

This summarizes how EventEase was built across the three activities, and how an AI coding assistant was used at each step.

> **Note:** this code was generated with an AI coding assistant (Claude Code), not Microsoft Copilot. The sections below describe what the AI did and what was verified. If your submission needs to describe Copilot specifically, use the "Your Copilot notes" section at the end for your own experience reviewing and refining this code with Copilot in Visual Studio.

## Activity 1: Foundation

**Built:** Blazor Web App (.NET 9, Interactive Server), `Event` model with mock data in `EventService`, reusable `EventCard` component (name, date, location), and routing between Event List (`/events`), Event Details (`/events/{id}`) and Registration (`/events/{id}/register`), with a catch-all not-found page and `NavLink` navigation.

**How AI helped:** scaffolded the project, proposed the component/model/service structure, generated binding syntax (`@bind`, `@bind:event="oninput"`) and route templates with `{Id:int}` constraints, and checked every route with HTTP requests.

## Activity 2: Debugging & optimization

| Problem | Root cause | Fix |
|---|---|---|
| Invalid data accepted in the Event Card | Inputs bound directly to the shared event, with no validation | Edit a validated draft (`EventEditModel`, DataAnnotations + `IValidatableObject`); save only when valid; re-validated on the server |
| Typing in the card's text fields threw an error | `@bind-Value:event="oninput"` on `InputText` binds to a parameter that doesn't exist | Custom `InputTextLive` component |
| Heading stale after save | `Func` callbacks don't trigger a parent re-render | Explicit `StateHasChanged()` |
| Not-found pages returned HTTP 200; ids ≤ 0 accepted | No status handling; loose route constraint | `int:min(1)`, shared `NotFoundMessage` sets 404, `ErrorBoundary` in the layout |
| Slow list with large data | All cards rendered; list re-sorted on every call | `Virtualize`, cached sorted snapshot, dictionary lookups |

**Measured (10,000 events, `/events`):** 5.2 MB / 140–550 ms → 5 KB / 3–15 ms.

**How AI helped:** found the defects by reading the code, wrote a bUnit test suite (32 tests). Those tests exposed the two runtime bugs above, which reading the code had missed. It also measured before/after performance.

## Activity 3: Advanced features & production readiness

**Registration form:** full name (length + allowed characters), email, optional phone, ticket count (1–5), required terms checkbox. Errors are handled without exceptions: duplicate email, not enough seats, sold out, unknown event. Server-side errors appear next to the relevant field and clear when it is edited. The form is pre-filled from the user's session.

**User session tracker (state management):** `UserSessionState` is scoped per user connection and tracks the user, their registrations and recently viewed events. It is persisted to encrypted `ProtectedSessionStorage`, so the session survives page reloads. Unreadable or tampered storage starts a fresh session instead of failing. The top bar shows the current session, and `/session` shows details and an "End session" option.

**Attendance tracker:** each event has a capacity. Registrations become `Attendee` records with check-in timestamps. `/attendance` shows totals and per-event booked/checked-in figures (virtualized for large data). `/events/{id}/attendance` has an attendee list with search and Check in / Undo. Pages subscribe to `EventService.Changed`, so they update live across browsers.

**Production readiness:** removed unused `@using` imports and the unused `coverlet.collector` test package, enabled `TreatWarningsAsErrors`, added a `/healthz` health check, made demo data configurable, and verified with `dotnet publish -c Release`. Deployment notes are in `README.md`.

**Bug found by tests:** `[Phone]` rejects an empty string, so clearing the optional phone field blocked registration. Fixed by normalizing a blank phone number to `null`.

**Testing:** 71 automated tests in total, all passing, plus HTTP smoke tests against the published Release build.

**Verified results:** all routes return the expected status (404 for invalid paths). With 10,000 events, `/events` and `/attendance` respond in about 3–25 ms with pages of about 7–8 KB.

## Your Copilot notes

_Describe how you used Microsoft Copilot in Visual Studio. For example: prompts you used to review or explain this code, suggestions you accepted or rejected, and anything Copilot caught or got wrong._

- 
