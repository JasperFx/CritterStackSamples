using Bobcat;
using Bobcat.Xunit;
using Marten;
using Wolverine.Bobcat.Http;
using Wolverine.Http;

namespace IncidentService.Tests;

/// <summary>
/// The incident lifecycle as Bobcat specifications: the same host and the same Marten reset as
/// <see cref="IntegrationContext" />, with the Given/When/Then vocabulary of WolverineFx.Bobcat.
/// </summary>
[Collection("integration")]
public abstract class IncidentSpec(AppFixture fixture) : WolverineHttpSpec(fixture.Host), IAsyncLifetime
{
    protected static readonly Guid Agent = Guid.NewGuid();

    /// <summary>
    /// An incident was logged. Who logged it, about what and for whom doesn't matter to any rule
    /// after it, so the spec says only that it happened: the partial object is built with every
    /// member filled.
    /// </summary>
    protected static Specified<IncidentLogged> Logged => Specify<IncidentLogged>();

    public async ValueTask InitializeAsync() => await AlbaHost.ResetAllMartenDataAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

[BobcatFeature("Logging an incident")]
public class logging_an_incident(AppFixture fixture) : IncidentSpec(fixture)
{
    [BobcatSpec(typeof(LogIncident))]
    public async Task a_new_incident_starts_its_own_stream()
    {
        var customer = Guid.NewGuid();
        var contact = new Contact(ContactChannel.Email, EmailAddress: "ann@example.com");

        // The route comes from LogIncident's endpoint; the id is minted by the endpoint itself
        var response = await WhenPosted<CreationResponse<Guid>>(new LogIncident(customer, contact, "It's broken", Agent));

        ThenResponseIs(201);
        ThenEvents(new IncidentLogged(customer, contact, "It's broken", Agent));
        await ThenStreamIsStarted<Incident>(response!.Value);
        await ThenReadModel<Incident>(response.Value, Specify<Incident>()
            .With(x => x.Status, IncidentStatus.Pending)
            .With(x => x.Category, null));
    }
}

[BobcatFeature("Categorising an incident")]
public class categorising_an_incident(AppFixture fixture) : IncidentSpec(fixture)
{
    [BobcatSpec(typeof(CategoriseIncident))]
    public async Task an_open_incident_is_categorised()
    {
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged);

        await WhenPosted(new CategoriseIncident(IncidentCategory.Database, Agent, 1), $"/api/incidents/{theIncident}/category");

        ThenResponseIs(204);
        ThenEvents(new IncidentCategorised(theIncident, IncidentCategory.Database, Agent));
        await ThenReadModel<Incident>(theIncident, Specify<Incident>().With(x => x.Category, IncidentCategory.Database));
    }

    [BobcatSpec(typeof(CategoriseIncident))]
    public async Task a_closed_incident_is_refused()
    {
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged, new IncidentClosed(Agent));

        await WhenPosted(new CategoriseIncident(IncidentCategory.Database, Agent, 2), $"/api/incidents/{theIncident}/category");

        ThenRefusedWith("Incident is already closed");
        ThenNoEvents();
    }

    [BobcatSpec(typeof(CategoriseIncident))]
    public async Task a_command_issued_against_an_older_version_is_a_conflict()
    {
        // The command's Version is the stream version the client saw. The incident has moved on since
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged, new IncidentCategorised(theIncident, IncidentCategory.Network, Agent));

        await WhenPosted(new CategoriseIncident(IncidentCategory.Database, Agent, 1), $"/api/incidents/{theIncident}/category");

        ThenResponseIs(409);
        ThenNoEvents();
    }
}

[BobcatFeature("Closing an incident")]
public class closing_an_incident(AppFixture fixture) : IncidentSpec(fixture)
{
    [BobcatSpec(typeof(CloseIncident))]
    public async Task an_open_incident_is_closed_and_archived_later()
    {
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged);

        await WhenPosted(new CloseIncident(Agent, 1), $"/api/incidents/{theIncident}/close");

        ThenResponseIs(200);
        ThenEvents(new IncidentClosed(Agent));
        ThenMessageScheduled<ArchiveIncident>(TimeSpan.FromDays(3));
    }

    [BobcatSpec(typeof(CloseIncident))]
    public async Task closing_a_closed_incident_appends_nothing_and_archives_nothing()
    {
        // The conditional append: the endpoint returns no events when the incident is already closed
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged, new IncidentClosed(Agent));

        await WhenPosted(new CloseIncident(Agent, 2), $"/api/incidents/{theIncident}/close");

        ThenResponseIs(200);
        ThenNoEvents();
        ThenNoMessageScheduled<ArchiveIncident>();
    }
}

[BobcatFeature("Archiving an incident")]
public class archiving_an_incident(AppFixture fixture) : IncidentSpec(fixture)
{
    [BobcatSpec(typeof(ArchiveIncident))]
    public async Task three_days_after_closing_the_incident_is_archived()
    {
        var theIncident = Guid.NewGuid();
        await GivenEvents<Incident>(theIncident, Logged);

        await WhenPosted(new CloseIncident(Agent, 1), $"/api/incidents/{theIncident}/close");

        // Play the scheduled ArchiveIncident now instead of waiting three days
        await WhenScheduledMessagesAreExecuted();

        ThenHandled<ArchiveIncident>();
        await ThenNoReadModel<Incident>(theIncident);
    }
}
