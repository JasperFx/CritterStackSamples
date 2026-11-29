// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.BookingAppointments;

namespace CritterCrush.VolunteeringAndHomeChecks;

public class VolunteeringAndHomeChecksModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("VolunteeringAndHomeChecks");
        // ⚠ inferred: 3 of the 5 commands here decide against VolunteerApplication, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<VolunteerApplication>().IdentifiedBy<VolunteerApplicationId>();
        model.Aggregate<HomeCheck>().IdentifiedBy<HomeCheckId>();

        // From chapter 'VolunteeringAndHomeChecks', actor 'Volunteer'.
        // ⚠ inferred: starts the VolunteerApplication stream — no example gives it an earlier VolunteerApplication event; 'VolunteerApplication' is the subject 3 of its 4 events share.
        model.Command<ApplyToVolunteer>()
            .TriggeredBy("Volunteer Program", TriggerKind.Http)
            .StartsStream<VolunteerApplication>()
            .Emits<VolunteerApplicationSubmitted>()
            .OnStream<VolunteerApplication>()
            .LinksToSpecification("ApplyToVolunteer/volunteer application submitted");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Admin'.
        model.View<VolunteerApplicationsQueue>()
            .On<VolunteerApplicationSubmitted>()
            // The board shows the queue once, after the submission; the row also follows the decision.
            .On<VolunteerApplicationReviewed>()
            .On<VolunteerApproved>()
            .On<VolunteerApplicationRejected>()
            .LinksToSpecification("VolunteerApplicationsQueue/volunteer applications queue");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Admin'.
        // ⚠ inferred: decides against VolunteerApplication — its examples give VolunteerApplication events before it appends; 'VolunteerApplication' is the subject 3 of its 4 events share.
        model.Command<ReviewVolunteerApplication>()
            .TriggeredBy("Volunteer Applications Queue", TriggerKind.Http)
            .Emits<VolunteerApplicationReviewed>()
            .OnStream<VolunteerApplication>()
            .LinksToSpecification("ReviewVolunteerApplication/volunteer application reviewed");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Admin'.
        // ⚠ inferred: decides against VolunteerApplication — its examples give VolunteerApplication events before it appends; 'VolunteerApplication' is the subject 3 of its 4 events share.
        model.Command<ApproveVolunteer>()
            .TriggeredBy("Approve Volunteer", TriggerKind.Http)
            .Emits<VolunteerApproved>()
            .OnStream<VolunteerApplication>()
            .LinksToSpecification("ApproveVolunteer/volunteer approved");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Admin'.
        // ⚠ inferred: decides against VolunteerApplication — its examples give VolunteerApplication events before it appends; 'VolunteerApplication' is the subject 3 of its 4 events share.
        model.Command<RejectVolunteerApplication>()
            .TriggeredBy("Reject Volunteer Application", TriggerKind.Http)
            .Emits<VolunteerApplicationRejected>()
            .OnStream<VolunteerApplication>()
            .LinksToSpecification("RejectVolunteerApplication/volunteer application rejected");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Admin'.
        model.Command<RequestHomeCheck>()
            .TriggeredBy("Request Home Check", TriggerKind.Http)
            .StartsStream<HomeCheck>()
            .Emits<HomeCheckRequested>()
            .OnStream<HomeCheck>()
            .LinksToSpecification("RequestHomeCheck/home check requested");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Volunteer'.
        // ⚠ inferred: decides against VolunteerApplication — its examples give VolunteerApproved from the VolunteerApplication stream; 'VolunteerApplication' is the subject 3 of its 4 events share.
        // ⚠ draws on several streams (HomeCheck, VolunteerApplication): choose several [WriteModel] IEventStream<T> parameters or a DCB decider (bobcat#443).
        model.Command<AcceptHomeCheckAssignment>()
            .TriggeredBy("Home Check Assigned", TriggerKind.Http)
            .Against<HomeCheck>()
            .Against<VolunteerApplication>()
            .Emits<HomeCheckAssignmentAccepted>()
            .OnStream<HomeCheck>()
            .LinksToSpecification("AcceptHomeCheckAssignment/home check assignment accepted");

        // From chapter 'VolunteeringAndHomeChecks', actor 'Volunteer'.
        model.Command<SubmitHomeCheckReport>()
            .TriggeredBy("Submit Home Check Report", TriggerKind.Http)
            .Against<HomeCheck>()
            .Emits<HomeCheckReportSubmitted>()
            .OnStream<HomeCheck>()
            .LinksToSpecification("SubmitHomeCheckReport/home check report submitted");

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<VolunteerApplication>()
            .Field("Id").OfType<VolunteerApplicationId>().Identity();

        model.Shape<HomeCheck>()
            .Field("Id").OfType<HomeCheckId>().Identity();

        model.Shape<ApplyToVolunteer>()
            .Field("AreasOfInterest").OfType<string>();

        model.Shape<ReviewVolunteerApplication>()
            .Field("Id").OfType<VolunteerApplicationId>().Identity();

        model.Shape<ApproveVolunteer>()
            .Field("Id").OfType<VolunteerApplicationId>().Identity();

        model.Shape<RejectVolunteerApplication>()
            .Field("Id").OfType<VolunteerApplicationId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<RequestHomeCheck>()
            .Field("ApplicationId").OfType<Guid>();

        model.Shape<AcceptHomeCheckAssignment>()
            .Field("HomeCheckId").OfType<HomeCheckId>().Identity()
            .Field("VolunteerApplicationId").OfType<VolunteerApplicationId>().Identity();

        model.Shape<SubmitHomeCheckReport>()
            .Field("Id").OfType<HomeCheckId>().Identity()
            .Field("Outcome").OfType<string>()
            .Field("Notes").OfType<string>();

        model.Shape<VolunteerApplicationsQueue>()
            .Field("Id").OfType<VolunteerApplicationId>().Identity()
            .Field("VolunteerApplicationId").OfType<VolunteerApplicationId>()
            .Field("ApplicantOwnerId").OfType<Guid>()
            .Field("AreasOfInterest").OfType<string>()
            .Field("Status").OfType<string>();

        model.Shape("Application")
            .Field("Id").OfType<Guid>().Identity();
    }
}
