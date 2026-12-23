using System.Net;
using System.Net.Http.Json;
using CampusEvents.Api.Events;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusEvents.Api.Tests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object NewEvent(int capacity = 1, int daysAhead = 7) => new
    {
        title = "Intro to Git workshop",
        venue = "Lab 3",
        startsAt = DateTimeOffset.UtcNow.AddDays(daysAhead),
        capacity,
    };

    [Fact]
    public async Task Health_and_version_respond()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);
        var v = await _client.GetFromJsonAsync<Dictionary<string, string>>("/version");
        Assert.False(string.IsNullOrEmpty(v!["version"]));
    }

    [Fact]
    public async Task Create_get_register_delete_flow()
    {
        var created = await _client.PostAsJsonAsync("/api/events", NewEvent(capacity: 1));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var e = await created.Content.ReadFromJsonAsync<CampusEvent>();
        Assert.Equal($"/api/events/{e!.Id}", created.Headers.Location!.ToString());

        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync($"/api/events/{e.Id}/register", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsync($"/api/events/{e.Id}/register", null)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/events/{e.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/events/{e.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("", "Lab 3", 10, 7)]       // missing title
    [InlineData("Talk", "Lab 3", 0, 7)]    // capacity too small
    [InlineData("Talk", "Lab 3", 10, -1)]  // in the past
    public async Task Invalid_events_are_rejected(string title, string venue, int capacity, int daysAhead)
    {
        var res = await _client.PostAsJsonAsync("/api/events",
            new { title, venue, capacity, startsAt = DateTimeOffset.UtcNow.AddDays(daysAhead) });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Swagger_is_available()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }
}
