// Hand-written. The board gives AppointmentsQueue no example, so write-specs wrote no specification for it; these are the
// behaviours the projection exists for, bound to the view's slice the same way a generated class would be.

namespace CritterCrush.Specs.BookingAppointments;

[BobcatFeature("AppointmentsQueue")]
[BobcatSlice(SliceType = typeof(AppointmentsQueue))]
public class appointments_queue(AppFixture app) : CritterCrushSpec(app)
{

    /// <summary>
    /// What makes this projection multi-stream: two different appointment streams fold into one shelter's
    /// document. Arranging both streams is the whole point of the specification.
    /// </summary>
    [Fact]
    public async Task the_queue_counts_appointments_from_every_stream_in_the_shelter()
    {
        var shelter = Guid.CreateVersion7();
        var owner = Guid.CreateVersion7();
        var confirmed = new AppointmentId(Guid.CreateVersion7());
        var awaiting = new AppointmentId(Guid.CreateVersion7());
        var at = new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero);

        await GivenEventsOn<Appointment>(confirmed,
            new HomeCheckAppointmentProposed(owner, shelter, confirmed.Value, at),
            new AppointmentConfirmed(owner, shelter, at));
        await GivenEventsOn<Appointment>(awaiting,
            new SurrenderIntakeAppointmentProposed(Guid.CreateVersion7(), shelter, awaiting.Value, at.AddDays(2)));

        await ThenReadModel<AppointmentsQueue>(shelter, Specify<AppointmentsQueue>()
            .With(x => x.ShelterId, shelter)
            .With(x => x.AwaitingConfirmation, 1)
            .With(x => x.Confirmed, 1)
            .With(x => x.Closed, 0));
    }

    /// <summary>WasConfirmed is what makes this one count right: cancelled while awaiting leaves the awaiting bucket.</summary>
    [Fact]
    public async Task an_appointment_cancelled_before_anyone_confirmed_it_leaves_the_awaiting_count()
    {
        var shelter = Guid.CreateVersion7();
        var owner = Guid.CreateVersion7();
        var theAppointment = new AppointmentId(Guid.CreateVersion7());
        var at = new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero);

        await GivenEventsOn<Appointment>(theAppointment,
            new HomeCheckAppointmentProposed(owner, shelter, theAppointment.Value, at),
            new AppointmentCancelled(owner, shelter, false, "The volunteer withdrew"));

        await ThenReadModel<AppointmentsQueue>(shelter, Specify<AppointmentsQueue>()
            .With(x => x.AwaitingConfirmation, 0)
            .With(x => x.Confirmed, 0)
            .With(x => x.Closed, 1));
    }

    [Fact]
    public async Task a_completed_appointment_leaves_the_queue()
    {
        var shelter = Guid.CreateVersion7();
        var owner = Guid.CreateVersion7();
        var theAppointment = new AppointmentId(Guid.CreateVersion7());
        var at = new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero);

        await GivenEventsOn<Appointment>(theAppointment,
            new HomeCheckAppointmentProposed(owner, shelter, theAppointment.Value, at),
            new AppointmentConfirmed(owner, shelter, at),
            new AppointmentCompleted(owner, shelter, at.AddHours(1)));

        await ThenReadModel<AppointmentsQueue>(shelter, Specify<AppointmentsQueue>()
            .With(x => x.AwaitingConfirmation, 0)
            .With(x => x.Confirmed, 0)
            .With(x => x.Closed, 1));
    }
}
