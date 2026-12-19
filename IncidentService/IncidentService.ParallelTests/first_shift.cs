using Alba;
using Marten.Events;
using Wolverine.Http;
using Wolverine.Tracking;

namespace IncidentService.ParallelTests;

#region sample_pooled_tests

// xUnit runs test classes in parallel with each other. This class and the others in this
// project all count the rows in "their" database, which only works with a host each
public class first_shift(IncidentHosts hosts) : PooledContext(hosts)
{
    private async Task<Guid> logAsync(string description)
    {
        var command = new LogIncident(Guid.NewGuid(), new Contact(ContactChannel.Email), description, Guid.NewGuid());
        var result = await Host.Scenario(x => x.Post.Json(command).ToUrl("/api/incidents"));
        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }

    [Fact]
    public async Task the_list_holds_only_what_this_test_logged()
    {
        for (var i = 0; i < 2; i++) await logAsync($"Incident {i}");

        (await Host.ForceAllMartenDaemonActivityToCatchUpAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();

        // Any other test's incidents in this schema would make this 3 or more
        var open = await Host.GetAsJson<IncidentSummary[]>("/api/incidents/open");
        open!.Length.ShouldBe(2);
    }

    [Fact]
    public async Task only_this_tests_customer_is_told()
    {
        var incidentId = await logAsync("No dial tone");

        var (tracked, _) = await TrackedHttpCall(x =>
            x.Post.Json(new CloseIncident(Guid.NewGuid(), 1)).ToUrl($"/api/incidents/{incidentId}/close"));

        tracked.Executed.SingleMessage<NotifyCustomer>().IncidentId.ShouldBe(incidentId);

        // This host's gateway, so no other test's email is in it
        Emails.Sent.ShouldHaveSingleItem();
    }
}

#endregion
