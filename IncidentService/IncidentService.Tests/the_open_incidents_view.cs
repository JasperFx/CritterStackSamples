using Alba;
using JasperFx.Core;
using Marten;
using Marten.Events;
using Wolverine.Http;

namespace IncidentService.Tests;

// GET /api/incidents/open reads IncidentSummary, which Marten's async daemon builds
// in the background. A test has to wait for the daemon before it reads
public class the_open_incidents_view(AppFixture fixture) : IntegrationContext(fixture)
{
    private async Task<Guid> logAsync(string description)
    {
        var command = new LogIncident(Guid.NewGuid(), new Contact(ContactChannel.Email), description, Guid.NewGuid());
        var result = await Scenario(x => x.Post.Json(command).ToUrl("/api/incidents"));
        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }

    #region sample_force_daemon_catch_up

    [Fact]
    public async Task wait_for_everything_the_daemon_has_to_do()
    {
        await logAsync("No dial tone");
        await logAsync("Printer on fire");

        // Runs every async projection up to the last event in the store, and hands
        // back any exception a projection threw on the way
        var errors = await Host.ForceAllMartenDaemonActivityToCatchUpAsync(TestContext.Current.CancellationToken);
        errors.ShouldBeEmpty();

        var open = await Host.GetAsJson<IncidentSummary[]>("/api/incidents/open");
        open!.Select(x => x.Description).ShouldBe(["No dial tone", "Printer on fire"]);
    }

    #endregion

    #region sample_wait_for_non_stale

    [Fact]
    public async Task wait_for_the_projections_to_stop_being_stale()
    {
        await logAsync("No dial tone");

        // Waits until every async projection has reached the last event in the store
        await Store.WaitForNonStaleProjectionDataAsync(5.Seconds());

        var open = await Host.GetAsJson<IncidentSummary[]>("/api/incidents/open");
        open!.ShouldHaveSingleItem().Description.ShouldBe("No dial tone");
    }

    #endregion

    #region sample_wait_for_own_events

    [Fact]
    public async Task wait_for_only_the_events_this_test_appended()
    {
        var incidentId = Guid.NewGuid();

        // Arrange through the event store itself, not through the API
        await using var session = Store.LightweightSession();
        session.Events.StartStream<Incident>(incidentId,
            new IncidentLogged(Guid.NewGuid(), new Contact(ContactChannel.Phone), "Screen is cracked", Guid.NewGuid()),
            new IncidentCategorised(incidentId, IncidentCategory.Hardware, Guid.NewGuid()));
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Wait for one projection to get as far as this commit, and no further
        var result = await Store.WaitForProjectionsAsync(session.LastAppendedPosition!, [typeof(IncidentSummary)],
            10.Seconds());
        result.Reached.ShouldBeTrue(result.ToString());

        var open = await Host.GetAsJson<IncidentSummary[]>("/api/incidents/open");
        open!.ShouldHaveSingleItem().Category.ShouldBe(IncidentCategory.Hardware);
    }

    #endregion

    [Fact]
    public async Task a_closed_incident_leaves_the_list()
    {
        var incidentId = await logAsync("No dial tone");
        await logAsync("Printer on fire");

        await Scenario(x => x.Post.Json(new CloseIncident(Guid.NewGuid(), 1)).ToUrl($"/api/incidents/{incidentId}/close"));

        (await Host.ForceAllMartenDaemonActivityToCatchUpAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();

        var open = await Host.GetAsJson<IncidentSummary[]>("/api/incidents/open");
        open!.ShouldHaveSingleItem().Description.ShouldBe("Printer on fire");
    }
}
