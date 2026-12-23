using CampusEvents.Api.Events;

namespace CampusEvents.Api.Tests;

public class EventStoreTests
{
    private static CreateEventRequest Req(int capacity = 2, int daysAhead = 5) =>
        new("Hackathon", "Main Hall", DateTimeOffset.UtcNow.AddDays(daysAhead), capacity);

    [Fact]
    public void Add_assigns_increasing_ids_and_trims_text()
    {
        var store = new InMemoryEventStore();
        var a = store.Add(Req() with { Title = "  Career Day  " });
        var b = store.Add(Req());
        Assert.Equal("Career Day", a.Title);
        Assert.True(b.Id > a.Id);
    }

    [Fact]
    public void Register_stops_at_capacity()
    {
        var store = new InMemoryEventStore();
        var e = store.Add(Req(capacity: 2));
        Assert.Equal(RegisterResult.Registered, store.Register(e.Id));
        Assert.Equal(RegisterResult.Registered, store.Register(e.Id));
        Assert.Equal(RegisterResult.Full, store.Register(e.Id));
        Assert.Equal(0, store.Get(e.Id)!.SpotsLeft);
    }

    [Fact]
    public void Register_is_safe_under_concurrency()
    {
        var store = new InMemoryEventStore();
        var e = store.Add(Req(capacity: 100));
        var results = new System.Collections.Concurrent.ConcurrentBag<RegisterResult>();
        Parallel.For(0, 500, _ => results.Add(store.Register(e.Id)));
        Assert.Equal(100, results.Count(r => r == RegisterResult.Registered));
        Assert.Equal(100, store.Get(e.Id)!.Registered);
    }

    [Fact]
    public void All_filters_upcoming_and_sorts_by_date()
    {
        var store = new InMemoryEventStore();
        store.Add(Req(daysAhead: 10) with { Title = "Later" });
        store.Add(Req(daysAhead: -3) with { Title = "Past" });
        store.Add(Req(daysAhead: 1) with { Title = "Soon" });
        var upcoming = store.All(upcomingOnly: true, DateTimeOffset.UtcNow);
        Assert.Equal(new[] { "Soon", "Later" }, upcoming.Select(e => e.Title));
        Assert.Equal(3, store.All(false, DateTimeOffset.UtcNow).Count);
    }

    [Fact]
    public void Unknown_ids_are_handled()
    {
        var store = new InMemoryEventStore();
        Assert.Null(store.Get(99));
        Assert.False(store.Delete(99));
        Assert.Equal(RegisterResult.NotFound, store.Register(99));
    }
}
