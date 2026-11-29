// Hand-written. The board gives MyAppointments no example, so write-specs wrote no specification for it; these are the
// behaviours the projection exists for, bound to the view's slice the same way a generated class would be.

namespace CritterCrush.Specs.BookingAppointments;

[BobcatFeature("MyAppointments")]
[BobcatSlice(SliceType = typeof(MyAppointments))]
public class my_appointments(AppFixture app) : CritterCrushSpec(app)
{

    [Fact]
    public async Task an_owner_sees_an_appointment_awaiting_their_confirmation()
    {
        var owner = Guid.CreateVersion7();
        var theAppointment = new AppointmentId(Guid.CreateVersion7());

        await GivenEventsOn<Appointment>(theAppointment,
            new HomeCheckAppointmentProposed(owner, Guid.CreateVersion7(), theAppointment.Value, new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero)));

        await ThenReadModel<MyAppointments>(owner, Specify<MyAppointments>()
            .With(x => x.OwnerId, owner)
            .With(x => x.AwaitingConfirmation, 1)
            .With(x => x.Confirmed, 0)
            .With(x => x.Closed, 0));
    }

    /// <summary>The multi-stream fold from the owner's side: one person, two appointment streams, one page.</summary>
    [Fact]
    public async Task an_owners_page_spans_every_appointment_stream_they_have()
    {
        var owner = Guid.CreateVersion7();
        var shelter = Guid.CreateVersion7();
        var confirmed = new AppointmentId(Guid.CreateVersion7());
        var awaiting = new AppointmentId(Guid.CreateVersion7());
        var at = new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero);

        await GivenEventsOn<Appointment>(confirmed,
            new HomeCheckAppointmentProposed(owner, shelter, confirmed.Value, at),
            new AppointmentConfirmed(owner, shelter, at));
        await GivenEventsOn<Appointment>(awaiting,
            new SurrenderIntakeAppointmentProposed(owner, shelter, awaiting.Value, at.AddDays(2)));

        await ThenReadModel<MyAppointments>(owner, Specify<MyAppointments>()
            .With(x => x.AwaitingConfirmation, 1)
            .With(x => x.Confirmed, 1)
            .With(x => x.Closed, 0));
    }
}
