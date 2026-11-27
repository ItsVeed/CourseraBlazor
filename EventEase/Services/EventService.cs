using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using EventEase.Models;

namespace EventEase.Services;

public enum RegistrationResult
{
    Success,
    EventNotFound,
    Invalid,
    AlreadyRegistered,
    SoldOut,
    NotEnoughSeats,
}

/// <summary>
/// In-memory store for events, registrations (attendees) and check-ins. Registered as a singleton,
/// so all mutations are synchronized and readers get immutable snapshots. <see cref="Changed"/> fires after
/// every mutation so open pages (in any browser) can refresh.
/// </summary>
public class EventService
{
    private static readonly Event[] SeedEvents =
    [
        new() { Id = 1, Name = "Tech Leaders Summit", Date = new DateTime(2026, 12, 3), Location = "London, UK", Capacity = 150,
                Description = "A one-day summit for engineering and product leaders." },
        new() { Id = 2, Name = "Annual Charity Gala", Date = new DateTime(2026, 12, 12), Location = "Manchester, UK", Capacity = 80,
                Description = "An evening of dinner, music and fundraising." },
        new() { Id = 3, Name = "Q1 Sales Kickoff", Date = new DateTime(2027, 1, 15), Location = "Birmingham, UK", Capacity = 200,
                Description = "Company-wide sales kickoff and strategy sessions." },
        new() { Id = 4, Name = "Spring Networking Mixer", Date = new DateTime(2027, 3, 20), Location = "Edinburgh, UK", Capacity = 10,
                Description = "Casual networking for local professionals." },
        new() { Id = 5, Name = "Summer Team Retreat", Date = new DateTime(2027, 6, 8), Location = "Lake District, UK", Capacity = 40,
                Description = "Two days of team-building activities outdoors." },
    ];

    private readonly TimeProvider _time;
    private readonly Dictionary<int, Event> _eventsById = [];
    private readonly Dictionary<int, Attendee> _attendeesById = [];
    private readonly Dictionary<int, List<int>> _attendeeIdsByEvent = [];
    private readonly Lock _lock = new();
    private int _nextAttendeeId = 1;

    // Cached, date-sorted snapshot. Rebuilt only when events change, so GetAll() is allocation-free.
    private volatile ReadOnlyCollection<Event> _sortedEvents = ReadOnlyCollection<Event>.Empty;

    /// <param name="extraMockEvents">Number of generated events to add, for performance testing with large data sets.</param>
    /// <param name="seedDemoAttendees">Adds a few sample registrations so the attendance tracker has data to show.</param>
    /// <param name="time">Clock used for registration and check-in timestamps (injectable for tests).</param>
    public EventService(int extraMockEvents = 0, bool seedDemoAttendees = false, TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;

        foreach (var e in SeedEvents)
        {
            // Copy so per-instance edits never mutate the shared seed data.
            _eventsById[e.Id] = new Event
            {
                Id = e.Id, Name = e.Name, Date = e.Date, Location = e.Location,
                Description = e.Description, Capacity = e.Capacity,
            };
        }

        var rng = new Random(42);
        for (var i = 0; i < extraMockEvents; i++)
        {
            var id = _eventsById.Count + 1;
            _eventsById[id] = new Event
            {
                Id = id,
                Name = $"Mock Event {id}",
                Date = new DateTime(2027, 1, 1).AddDays(rng.Next(0, 730)),
                Location = $"Venue {rng.Next(1, 200)}",
                Capacity = 50,
            };
        }

        RebuildSnapshot();

        if (seedDemoAttendees)
        {
            SeedAttendees();
        }
    }

    /// <summary>Raised after any event, registration or check-in change. May fire on any thread.</summary>
    public event Action? Changed;

    /// <summary>Date-sorted, read-only snapshot. Implements ICollection&lt;T&gt; so it can feed &lt;Virtualize Items&gt; directly.</summary>
    public ReadOnlyCollection<Event> GetAll() => _sortedEvents;

    public Event? GetById(int id)
    {
        lock (_lock)
        {
            return _eventsById.GetValueOrDefault(id);
        }
    }

    /// <summary>Validates the draft and, if valid, replaces the stored event. Returns false if invalid or not found.</summary>
    public bool Update(int id, EventEditModel draft)
    {
        if (!IsValid(draft))
        {
            return false;
        }

        lock (_lock)
        {
            if (!_eventsById.TryGetValue(id, out var existing))
            {
                return false;
            }

            _eventsById[id] = draft.ApplyTo(existing);
            RebuildSnapshot();
        }

        OnChanged();
        return true;
    }

    public RegistrationResult Register(Registration registration) => Register(registration, out _);

    public RegistrationResult Register(Registration registration, out Attendee? attendee)
    {
        attendee = null;
        if (!IsValid(registration))
        {
            return RegistrationResult.Invalid;
        }

        lock (_lock)
        {
            if (!_eventsById.TryGetValue(registration.EventId, out var evt))
            {
                return RegistrationResult.EventNotFound;
            }

            var email = registration.Email.Trim();
            var existing = AttendeesFor(registration.EventId);
            if (existing.Any(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                return RegistrationResult.AlreadyRegistered;
            }

            var remaining = evt.Capacity - existing.Sum(a => a.Tickets);
            if (remaining <= 0)
            {
                return RegistrationResult.SoldOut;
            }

            if (registration.Tickets > remaining)
            {
                return RegistrationResult.NotEnoughSeats;
            }

            attendee = new Attendee
            {
                Id = _nextAttendeeId++,
                EventId = registration.EventId,
                FullName = registration.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(registration.Phone) ? null : registration.Phone.Trim(),
                Tickets = registration.Tickets,
                RegisteredAt = _time.GetUtcNow(),
            };
            Add(attendee);
        }

        OnChanged();
        return RegistrationResult.Success;
    }

    public int GetRegistrationCount(int eventId)
    {
        lock (_lock)
        {
            return _attendeeIdsByEvent.TryGetValue(eventId, out var ids) ? ids.Count : 0;
        }
    }

    public int GetSeatsRemaining(int eventId)
    {
        lock (_lock)
        {
            return _eventsById.TryGetValue(eventId, out var evt)
                ? Math.Max(0, evt.Capacity - AttendeesFor(eventId).Sum(a => a.Tickets))
                : 0;
        }
    }

    /// <summary>Attendees for an event, oldest registration first.</summary>
    public IReadOnlyList<Attendee> GetAttendees(int eventId)
    {
        lock (_lock)
        {
            return AttendeesFor(eventId).ToList();
        }
    }

    public Attendee? FindAttendee(int eventId, string email)
    {
        lock (_lock)
        {
            return AttendeesFor(eventId)
                .FirstOrDefault(a => string.Equals(a.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>Marks an attendee as checked in (or undoes it). Returns false if the attendee doesn't exist.</summary>
    public bool SetCheckedIn(int attendeeId, bool checkedIn)
    {
        lock (_lock)
        {
            if (!_attendeesById.TryGetValue(attendeeId, out var attendee))
            {
                return false;
            }

            if (attendee.IsCheckedIn == checkedIn)
            {
                return true;
            }

            _attendeesById[attendeeId] = attendee with { CheckedInAt = checkedIn ? _time.GetUtcNow() : null };
        }

        OnChanged();
        return true;
    }

    public AttendanceSummary? GetAttendanceSummary(int eventId)
    {
        lock (_lock)
        {
            return _eventsById.TryGetValue(eventId, out var evt) ? Summarize(evt) : null;
        }
    }

    /// <summary>Attendance figures for every event, in date order.</summary>
    public IReadOnlyList<AttendanceSummary> GetAttendanceSummaries()
    {
        var events = _sortedEvents;
        lock (_lock)
        {
            var result = new List<AttendanceSummary>(events.Count);
            foreach (var e in events)
            {
                result.Add(Summarize(e));
            }
            return result;
        }
    }

    // --- helpers (call with _lock held) ---

    private IEnumerable<Attendee> AttendeesFor(int eventId) =>
        _attendeeIdsByEvent.TryGetValue(eventId, out var ids) ? ids.Select(id => _attendeesById[id]) : [];

    private AttendanceSummary Summarize(Event evt)
    {
        int registrations = 0, sold = 0, checkedIn = 0;
        foreach (var a in AttendeesFor(evt.Id))
        {
            registrations++;
            sold += a.Tickets;
            if (a.IsCheckedIn)
            {
                checkedIn += a.Tickets;
            }
        }
        return new AttendanceSummary(evt, registrations, sold, checkedIn);
    }

    private void Add(Attendee attendee)
    {
        _attendeesById[attendee.Id] = attendee;
        if (!_attendeeIdsByEvent.TryGetValue(attendee.EventId, out var ids))
        {
            _attendeeIdsByEvent[attendee.EventId] = ids = [];
        }
        ids.Add(attendee.Id);
    }

    private void SeedAttendees()
    {
        (int EventId, string Name, string Email, int Tickets, bool CheckedIn)[] demo =
        [
            (1, "Grace Hopper", "grace@example.com", 2, true),
            (1, "Alan Turing", "alan@example.com", 1, true),
            (1, "Katherine Johnson", "katherine@example.com", 3, false),
            (2, "Ada Lovelace", "ada@example.com", 2, false),
            (2, "Tim Berners-Lee", "tim@example.com", 4, false),
            (4, "Margaret Hamilton", "margaret@example.com", 5, false),
            (4, "Linus Torvalds", "linus@example.com", 4, false),
        ];

        lock (_lock)
        {
            var now = _time.GetUtcNow();
            foreach (var d in demo)
            {
                Add(new Attendee
                {
                    Id = _nextAttendeeId++,
                    EventId = d.EventId,
                    FullName = d.Name,
                    Email = d.Email,
                    Tickets = d.Tickets,
                    RegisteredAt = now,
                    CheckedInAt = d.CheckedIn ? now : null,
                });
            }
        }
    }

    private void RebuildSnapshot() =>
        _sortedEvents = _eventsById.Values.OrderBy(e => e.Date).ThenBy(e => e.Id).ToList().AsReadOnly();

    private void OnChanged() => Changed?.Invoke();

    private static bool IsValid(object model) =>
        Validator.TryValidateObject(model, new ValidationContext(model), null, validateAllProperties: true);
}
