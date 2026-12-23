using System.ComponentModel.DataAnnotations;
using CampusEvents.Api.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IEventStore, InMemoryEventStore>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

// Set by the CI/CD pipeline at build time (see Dockerfile), so you can see which commit is live.
var version = Environment.GetEnvironmentVariable("APP_VERSION") ?? "dev";

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/version", () => Results.Ok(new { version }));

var events = app.MapGroup("/api/events").WithTags("Events");

events.MapGet("/", (IEventStore store, TimeProvider clock, bool upcoming = false) =>
    Results.Ok(store.All(upcoming, clock.GetUtcNow())));

events.MapGet("/{id:int}", (int id, IEventStore store) =>
    store.Get(id) is { } e ? Results.Ok(e) : Results.NotFound());

events.MapPost("/", (CreateEventRequest request, IEventStore store, TimeProvider clock) =>
{
    var errors = Validate(request);
    if (request.StartsAt <= clock.GetUtcNow())
        errors["startsAt"] = ["The event must start in the future."];
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var created = store.Add(request);
    return Results.Created($"/api/events/{created.Id}", created);
});

events.MapPost("/{id:int}/register", (int id, IEventStore store) => store.Register(id) switch
{
    RegisterResult.Registered => Results.Ok(store.Get(id)),
    RegisterResult.Full => Results.Conflict(new { error = "This event is full." }),
    _ => Results.NotFound(),
});

events.MapDelete("/{id:int}", (int id, IEventStore store) =>
    store.Delete(id) ? Results.NoContent() : Results.NotFound());

app.Run();

static Dictionary<string, string[]> Validate(object model)
{
    var results = new List<ValidationResult>();
    Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
    return results
        .SelectMany(r => r.MemberNames.Select(m => (Member: char.ToLowerInvariant(m[0]) + m[1..], r.ErrorMessage)))
        .GroupBy(x => x.Member)
        .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? "Invalid").ToArray());
}

public partial class Program; // lets the tests start the app
