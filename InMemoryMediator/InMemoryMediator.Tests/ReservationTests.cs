using Alba;
using InMemoryMediator.Reservations;
using JasperFx.Core;
using Wolverine;
using Wolverine.Tracking;

namespace InMemoryMediator.Tests;

[Collection(nameof(AppCollection))]
public class ReservationTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    // The endpoints only publish the command (202 Accepted). Wait for everything it sets off
    private Task<ITrackedSession> post(string url, object body) => Host.TrackActivity()
        .Timeout(15.Seconds())
        .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Json(body).ToUrl(url);
                x.StatusCodeShouldBe(202);
            });
        }));

    [Fact]
    public async Task add_a_reservation_through_the_command_bus()
    {
        var id = Guid.NewGuid();

        var session = await post("/reservations", new AddReservation(id, "Chez Wolverine", DateTimeOffset.UtcNow.AddDays(1)));

        // The notification ran on its own local queue
        var added = session.Executed.Envelopes().Single(x => x.Message is ReservationAdded);
        added.Destination!.ToString().ShouldBe("local://notifications/");

        var reservation = await Host.GetAsJson<Reservation>($"/reservations/{id}");
        reservation!.RestaurantName.ShouldBe("Chez Wolverine");
        reservation.IsConfirmed.ShouldBeFalse();
    }

    [Fact]
    public async Task confirm_a_reservation()
    {
        var id = Guid.NewGuid();
        await post("/reservations", new AddReservation(id, "Chez Wolverine", DateTimeOffset.UtcNow.AddDays(1)));

        var session = await post("/reservations/confirm", new ConfirmReservation(id));

        // Two handler types for ReservationConfirmed: two handler chains, on two local queues
        session.Executed.Envelopes().Where(x => x.Message is ReservationConfirmed)
            .Select(x => x.Destination!.ToString()).OrderBy(x => x)
            .ShouldBe(["local://audit/", "local://notifications/"]);

        var reservation = await Host.GetAsJson<Reservation>($"/reservations/{id}");
        reservation!.IsConfirmed.ShouldBeTrue();
    }
}
