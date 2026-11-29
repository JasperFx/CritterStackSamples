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

/// <summary>Every appointment event carries the shelter it belongs to, so the queue can route by it.</summary>
public interface IShelterEvent
{
    Guid ShelterId { get; }
}

/// <summary>
/// the read model of AppointmentsQueue: one document per shelter, folded from every appointment stream in it.
/// </summary>
public class AppointmentsQueue
{
    public Guid Id { get; set; }
    public Guid ShelterId { get; set; }
    public int AwaitingConfirmation { get; set; }
    public int Confirmed { get; set; }
    public int Closed { get; set; }
}

/// <summary>
/// Multi-stream and async: the queue folds every appointment stream in a shelter into one document, so it
/// cannot be an inline snapshot of one stream. Registered with the daemon running (AddAsyncDaemon).
/// </summary>
public class AppointmentsQueueProjection : MultiStreamProjection<AppointmentsQueue, Guid>
{
    public AppointmentsQueueProjection()
    {
        Identity<IShelterEvent>(x => x.ShelterId);
    }

    public override AppointmentsQueue Evolve(AppointmentsQueue? snapshot, Guid id, IEvent e)
    {
        snapshot ??= new AppointmentsQueue { Id = id, ShelterId = id };

        switch (e.Data)
        {
            // A proposal joins the queue waiting on the counterparty.
            case HomeCheckAppointmentProposed:
            case FosterHandoverAppointmentProposed:
            case SurrenderIntakeAppointmentProposed:
                snapshot.AwaitingConfirmation++;
                break;

            case AppointmentConfirmed:
                snapshot.AwaitingConfirmation--;
                snapshot.Confirmed++;
                break;

            // Completing and no-showing both end a CONFIRMED appointment: the guards on those two slices refuse
            // anything else, so there is no other bucket they can be leaving.
            case AppointmentCompleted:
            case AppointmentNoShowRecorded:
                snapshot.Confirmed--;
                snapshot.Closed++;
                break;

            // Cancelling can arrive from either bucket, which is why WasConfirmed rides on the event: a
            // projection has no prior state to consult, and guessing here is how a counter goes negative.
            case AppointmentCancelled cancelled:
                if (cancelled.WasConfirmed) snapshot.Confirmed--;
                else snapshot.AwaitingConfirmation--;
                snapshot.Closed++;
                break;
        }

        return snapshot;
    }
}

public static class GetAppointmentsQueueEndpoint
{
    [WolverineGet("/api/appointments-queue/{id}")]
    public static AppointmentsQueue Get([Entity(Required = true)] AppointmentsQueue appointmentsQueue) => appointmentsQueue;
}
