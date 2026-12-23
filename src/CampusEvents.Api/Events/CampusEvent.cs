using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Api.Events;

public record CampusEvent(int Id, string Title, string Venue, DateTimeOffset StartsAt, int Capacity, int Registered)
{
    public int SpotsLeft => Capacity - Registered;
}

public record CreateEventRequest(
    [property: Required, StringLength(80, MinimumLength = 3)] string Title,
    [property: Required, StringLength(60, MinimumLength = 2)] string Venue,
    DateTimeOffset StartsAt,
    [property: Range(1, 5000)] int Capacity);
