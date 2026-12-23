using System.Collections.Concurrent;

namespace CampusEvents.Api.Events;

public interface IEventStore
{
    IReadOnlyList<CampusEvent> All(bool upcomingOnly, DateTimeOffset now);
    CampusEvent? Get(int id);
    CampusEvent Add(CreateEventRequest request);
    bool Delete(int id);
    RegisterResult Register(int id);
}

public enum RegisterResult { Registered, NotFound, Full }

/// <summary>Thread-safe in-memory store. Swap for EF Core + a database in production.</summary>
public class InMemoryEventStore : IEventStore
{
    private readonly ConcurrentDictionary<int, CampusEvent> _events = new();
    private readonly object _lock = new();
    private int _nextId;

    public IReadOnlyList<CampusEvent> All(bool upcomingOnly, DateTimeOffset now) =>
        _events.Values.Where(e => !upcomingOnly || e.StartsAt >= now).OrderBy(e => e.StartsAt).ToList();

    public CampusEvent? Get(int id) => _events.GetValueOrDefault(id);

    public CampusEvent Add(CreateEventRequest r)
    {
        var e = new CampusEvent(Interlocked.Increment(ref _nextId), r.Title.Trim(), r.Venue.Trim(), r.StartsAt, r.Capacity, 0);
        _events[e.Id] = e;
        return e;
    }

    public bool Delete(int id) => _events.TryRemove(id, out _);

    public RegisterResult Register(int id)
    {
        lock (_lock) // stops two people taking the last spot at the same time
        {
            if (!_events.TryGetValue(id, out var e)) return RegisterResult.NotFound;
            if (e.SpotsLeft <= 0) return RegisterResult.Full;
            _events[id] = e with { Registered = e.Registered + 1 };
            return RegisterResult.Registered;
        }
    }
}
