// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.VolunteeringAndHomeChecks;

namespace CritterCrush.BookingAppointments;

public class BookingAppointmentsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("BookingAppointments");
        // ⚠ inferred: 6 of the 6 commands here decide against Appointment, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<Appointment>().IdentifiedBy<AppointmentId>();

        // From chapter 'BookingAppointments', actor 'System'.
        // ⚠ inferred: starts the Appointment stream — no example gives it an earlier Appointment event; 'Appointment' is the subject 7 of its 7 events share.
        model.Automation("ProposeHomeCheckAppointment")
            .TriggeredBy("VolunteeringAndHomeChecks (Accept Home Check Assignment)", TriggerKind.MessageHandler)
            .Command<ProposeHomeCheckAppointment>()
            .StartsStream<Appointment>()
            .Emits<HomeCheckAppointmentProposed>()
            .OnStream<Appointment>()
            .LinksToSpecification("ProposeHomeCheckAppointment/home check appointment proposed");

        // From chapter 'BookingAppointments', actor 'System'.
        // ⚠ inferred: starts the Appointment stream — no example gives it an earlier Appointment event; 'Appointment' is the subject 7 of its 7 events share.
        model.Automation("ProposeFosterHandoverAppointment")
            .TriggeredBy("FosteringADog (Place Dog In Foster)", TriggerKind.MessageHandler)
            .Command<ProposeFosterHandoverAppointment>()
            .StartsStream<Appointment>()
            .Emits<FosterHandoverAppointmentProposed>()
            .OnStream<Appointment>()
            .LinksToSpecification("ProposeFosterHandoverAppointment/foster handover appointment proposed");

        // From chapter 'BookingAppointments', actor 'System'.
        // ⚠ inferred: starts the Appointment stream — no example gives it an earlier Appointment event; 'Appointment' is the subject 7 of its 7 events share.
        model.Automation("ProposeSurrenderIntakeAppointment")
            .TriggeredBy("SurrenderingYourDogFullIntake (Review Surrender Request)", TriggerKind.MessageHandler)
            .Command<ProposeSurrenderIntakeAppointment>()
            .StartsStream<Appointment>()
            .Emits<SurrenderIntakeAppointmentProposed>()
            .OnStream<Appointment>()
            .LinksToSpecification("ProposeSurrenderIntakeAppointment/surrender intake appointment proposed");

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        model.View<AppointmentsQueue>()
            .On<HomeCheckAppointmentProposed>()
            .On<FosterHandoverAppointmentProposed>()
            .On<SurrenderIntakeAppointmentProposed>()
            // The board lists the three proposals; the queue also has to see an appointment leave its buckets.
            .On<AppointmentConfirmed>()
            .On<AppointmentCompleted>()
            .On<AppointmentCancelled>()
            .On<AppointmentNoShowRecorded>();

        // From chapter 'BookingAppointments', actor 'Member'.
        // ⚠ slice 'MyAppointments': the view consumes no event — no event precedes 'MyAppointments' in any chapter.
        // The board draws MyAppointments after the three proposals, consuming nothing. The view is the owner's
        // page over every appointment stream they have, so it folds the same seven events the queue does.
        model.View<MyAppointments>()
            .On<HomeCheckAppointmentProposed>()
            .On<FosterHandoverAppointmentProposed>()
            .On<SurrenderIntakeAppointmentProposed>()
            .On<AppointmentConfirmed>()
            .On<AppointmentCompleted>()
            .On<AppointmentCancelled>()
            .On<AppointmentNoShowRecorded>();

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<ConfirmAppointment>()
            .TriggeredBy("Confirm Appointment", TriggerKind.Http)
            .Emits<AppointmentConfirmed>()
            .OnStream<Appointment>()
            .LinksToSpecification("ConfirmAppointment/appointment confirmed");

        // From chapter 'BookingAppointments', actor 'Member'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<RequestReschedule>()
            .TriggeredBy("Request Reschedule", TriggerKind.Http)
            .Emits<AppointmentRescheduleRequested>()
            .OnStream<Appointment>()
            .LinksToSpecification("RequestReschedule/appointment reschedule requested");

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<RescheduleAppointment>()
            .TriggeredBy("Reschedule Appointment", TriggerKind.Http)
            .Emits<AppointmentRescheduled>()
            .OnStream<Appointment>()
            .LinksToSpecification("RescheduleAppointment/appointment rescheduled");

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<CompleteAppointment>()
            .TriggeredBy("Complete Appointment", TriggerKind.Http)
            .Emits<AppointmentCompleted>()
            .OnStream<Appointment>()
            .LinksToSpecification("CompleteAppointment/appointment completed");

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<CancelAppointment>()
            .TriggeredBy("Cancel Appointment", TriggerKind.Http)
            .Emits<AppointmentCancelled>()
            .OnStream<Appointment>()
            .LinksToSpecification("CancelAppointment/appointment cancelled");

        // From chapter 'BookingAppointments', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Appointment — its examples give Appointment events before it appends; 'Appointment' is the subject 7 of its 7 events share.
        model.Command<RecordAppointmentNoShow>()
            .TriggeredBy("Record Appointment No-Show", TriggerKind.Http)
            .Emits<AppointmentNoShowRecorded>()
            .OnStream<Appointment>()
            .LinksToSpecification("RecordAppointmentNoShow/appointment no show recorded");

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<Appointment>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<ConfirmAppointment>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<RequestReschedule>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<RescheduleAppointment>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<CompleteAppointment>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<CancelAppointment>()
            .Field("Id").OfType<AppointmentId>().Identity();

        model.Shape<RecordAppointmentNoShow>()
            .Field("Id").OfType<AppointmentId>().Identity();

        // Both views are keyed by what they fold across, not by an appointment: the queue by shelter, the page by owner.
        model.Shape<AppointmentsQueue>()
            .Field("Id").OfType<Guid>().Identity();

        model.Shape<MyAppointments>()
            .Field("Id").OfType<Guid>().Identity();
    }
}
