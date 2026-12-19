using Alba;
using JasperFx.Core;
using Wolverine.Http;
using Wolverine.Tracking;

namespace IncidentService.Tests;

// Closing an incident answers the HTTP request, then tells the customer in a message handler
// and schedules the archive. The tracked session waits for all of it
public class when_closing_an_incident(AppFixture fixture) : IntegrationContext(fixture)
{
    private readonly Guid theCustomer = Guid.NewGuid();

    private async Task<Guid> logAsync()
    {
        var command = new LogIncident(theCustomer, new Contact(ContactChannel.Email), "No dial tone", Guid.NewGuid());
        var result = await Scenario(x => x.Post.Json(command).ToUrl("/api/incidents"));
        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }

    #region sample_tracked_http_call_test

    private Task<(ITrackedSession, IScenarioResult)> closeAsync(Guid incidentId) => TrackedHttpCall(x =>
    {
        x.Post.Json(new CloseIncident(Guid.NewGuid(), 1)).ToUrl($"/api/incidents/{incidentId}/close");
        x.StatusCodeShouldBe(200);
    });

    [Fact]
    public async Task the_customer_is_told()
    {
        var incidentId = await logAsync();

        var (tracked, result) = await closeAsync(incidentId);

        // The response body is the incident as it is now
        (await result.ReadAsJsonAsync<Incident>())!.Status.ShouldBe(IncidentStatus.Closed);

        // The endpoint published this, and by now its handler has run
        tracked.Executed.SingleMessage<NotifyCustomer>().IncidentId.ShouldBe(incidentId);

        Emails.Sent.ShouldHaveSingleItem().ShouldBe((theCustomer, "Your incident has been closed"));
    }

    #endregion

    #region sample_scheduled_not_run

    [Fact]
    public async Task the_archive_is_scheduled_and_not_run()
    {
        var incidentId = await logAsync();

        var (tracked, _) = await closeAsync(incidentId);

        tracked.Scheduled.SingleMessage<ArchiveIncident>().IncidentId.ShouldBe(incidentId);
        tracked.Executed.MessagesOf<ArchiveIncident>().ShouldBeEmpty();
    }

    #endregion

    #region sample_three_days_later

    [Fact]
    public async Task three_days_later_the_incident_is_archived()
    {
        var incidentId = await logAsync();
        var (tracked, _) = await closeAsync(incidentId);

        // Two days on, nothing has come due
        tracked = await tracked.PlayScheduledMessagesAsync(advanceBy: 2.Days());
        tracked.Executed.MessagesOf<ArchiveIncident>().ShouldBeEmpty();

        // One more day, and the archive runs
        tracked = await tracked.PlayScheduledMessagesAsync(advanceBy: 1.Days());
        tracked.Executed.SingleMessage<ArchiveIncident>().IncidentId.ShouldBe(incidentId);

        await Scenario(x =>
        {
            x.Get.Url($"/api/incidents/{incidentId}");
            x.StatusCodeShouldBe(404);
        });
    }

    #endregion

    #region sample_refused_email

    [Fact]
    public async Task an_email_the_provider_refuses_is_scheduled_again()
    {
        Emails.Refuse = true;
        var incidentId = await logAsync();

        var (tracked, _) = await closeAsync(incidentId);

        // The handler ran, and scheduled its own message for an hour from now
        tracked.Executed.SingleMessage<NotifyCustomer>().IncidentId.ShouldBe(incidentId);
        tracked.Scheduled.SingleMessage<NotifyCustomer>().IncidentId.ShouldBe(incidentId);
        Emails.Sent.ShouldBeEmpty();
    }

    #endregion

    #region sample_message_as_the_start

    [Fact]
    public async Task a_message_can_be_the_start_of_the_test_too()
    {
        var incidentId = await logAsync();

        // No HTTP here: hand the application a message and wait for its handler
        await Host.InvokeMessageAndWaitAsync(new ArchiveIncident(incidentId));

        await Scenario(x =>
        {
            x.Get.Url($"/api/incidents/{incidentId}");
            x.StatusCodeShouldBe(404);
        });
    }

    #endregion
}
