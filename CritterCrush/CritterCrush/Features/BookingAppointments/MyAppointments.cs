// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using JasperFx.Events;
using Marten.Events.Projections;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.BookingAppointments;

/// <summary>Every appointment event carries the owner it concerns, so the owner's page can route by it.</summary>
public interface IOwnerEvent
{
    Guid OwnerId { get; }
}

/// <summary>
/// the read model of MyAppointments: one document per owner, folded from every appointment stream they have.
/// </summary>
public class MyAppointments
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public int AwaitingConfirmation { get; set; }
    public int Confirmed { get; set; }
    public int Closed { get; set; }
}

/// <summary>Multi-stream and async, for the same reasons as <see cref="AppointmentsQueueProjection"/>.</summary>
public class MyAppointmentsProjection : MultiStreamProjection<MyAppointments, Guid>
{
    public MyAppointmentsProjection()
    {
        Identity<IOwnerEvent>(x => x.OwnerId);
    }

    public override MyAppointments Evolve(MyAppointments? snapshot, Guid id, IEvent e)
    {
        snapshot ??= new MyAppointments { Id = id, OwnerId = id };

        switch (e.Data)
        {
            case HomeCheckAppointmentProposed:
            case FosterHandoverAppointmentProposed:
            case SurrenderIntakeAppointmentProposed:
                snapshot.AwaitingConfirmation++;
                break;

            case AppointmentConfirmed:
                snapshot.AwaitingConfirmation--;
                snapshot.Confirmed++;
                break;

            case AppointmentCompleted:
            case AppointmentNoShowRecorded:
                snapshot.Confirmed--;
                snapshot.Closed++;
                break;

            case AppointmentCancelled cancelled:
                if (cancelled.WasConfirmed) snapshot.Confirmed--;
                else snapshot.AwaitingConfirmation--;
                snapshot.Closed++;
                break;
        }

        return snapshot;
    }
}

public static class GetMyAppointmentsEndpoint
{
    [WolverineGet("/api/my-appointments/{id}")]
    public static MyAppointments Get([Entity(Required = true)] MyAppointments myAppointments) => myAppointments;
}
