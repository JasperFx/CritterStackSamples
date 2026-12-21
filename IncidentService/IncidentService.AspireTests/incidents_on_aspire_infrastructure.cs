using Alba;
using HelpDesk.Messages;
using JasperFx.Core;
using Marten;
using Wolverine;
using Wolverine.Http;
using Wolverine.Tracking;

namespace IncidentService.AspireTests;

[Collection("aspire")]
public class incidents_on_aspire_infrastructure(AppFixture fixture)
{
    #region sample_aspire_http_test

    [Fact]
    public async Task log_an_incident_over_http()
    {
        var command = new LogIncident(Guid.NewGuid(), new Contact(ContactChannel.Phone), "It's broken", Guid.NewGuid());

        var result = await fixture.Host.Scenario(x =>
        {
            x.Post.Json(command).ToUrl("/api/incidents");
            x.StatusCodeShouldBe(201);
        });

        var id = result.ReadAsJson<CreationResponse<Guid>>()!.Value;

        // Straight out of the PostgreSQL container Aspire started
        await using var session = fixture.Host.DocumentStore().LightweightSession();
        var incident = await session.LoadAsync<Incident>(id);

        incident!.CustomerId.ShouldBe(command.CustomerId);
    }

    #endregion

    #region sample_aspire_rabbitmq_test

    [Fact]
    public async Task a_problem_reported_through_rabbitmq_becomes_an_incident()
    {
        var problem = new ReportProblem(Guid.NewGuid(), "ann@example.com", "The printer is on fire");

        // Through the real broker: out to the "problems" queue and back in through
        // the service's listener. The tracked session waits for the handler to finish
        await fixture.Host
            .TrackActivity()
            .IncludeExternalTransports()
            .Timeout(30.Seconds())
            .ExecuteAndWaitAsync(c => c.EndpointFor(new Uri("rabbitmq://queue/problems")).SendAsync(problem));

        await using var session = fixture.Host.DocumentStore().QuerySession();
        var incident = await session.Query<Incident>().SingleAsync(x => x.CustomerId == problem.CustomerId);

        incident.Status.ShouldBe(IncidentStatus.Pending);
    }

    #endregion
}
