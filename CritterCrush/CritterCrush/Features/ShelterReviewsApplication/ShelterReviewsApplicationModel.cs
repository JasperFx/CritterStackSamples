// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.TheWouldBeAdopter;
using CritterCrush.CheckingApplicationStatus;

namespace CritterCrush.ShelterReviewsApplication;

public class ShelterReviewsApplicationModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("ShelterReviewsApplication");
        model.ForAggregate<Application>().IdentifiedBy<ApplicationId>();

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        // ⚠ slice 'PendingApplicationsQueue': the view consumes no event — no event precedes 'PendingApplicationsQueue' in any chapter.
        model.View<PendingApplicationsQueue>()
            // The board draws the queue first in the chapter and connects no event to it: one row per application, folded
            // from the application's own stream, as the three earlier admin queues are.
            .On<ApplicationSubmitted>()
            .On<ApplicationReviewed>()
            .On<AdditionalDetailsRequested>()
            .On<AdditionalDetailsSubmitted>()
            .On<ApplicationMarkedStale>()
            .On<ApplicationClosed>()
            .On<ApplicationRejected>()
            .On<ApplicationApproved>()
            .On<ApplicationWithdrawn>()
            .LinksToSpecification("PendingApplicationsQueue/pending applications queue", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("PendingApplicationsQueue", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<ReviewApplication>()
            .TriggeredBy("Review Application", TriggerKind.Http)
            // The board's example gives no earlier event, so the import inferred a stream start even with
            // --aggregate ReviewApplication=Application (JasperFx/bobcat#889); a review appends to the application.
            .Against<Application>()
            .Emits<ApplicationReviewed>()
            .OnStream<Application>()
            .LinksToSpecification("ReviewApplication/application reviewed", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("ReviewApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationReviewed"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<RequestAdditionalDetails>()
            .TriggeredBy("Request Additional Details", TriggerKind.Http)
            .Emits<AdditionalDetailsRequested>()
            .OnStream<Application>()
            .LinksToSpecification("RequestAdditionalDetails/additional details requested", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ApplicationReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RequestAdditionalDetails"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("AdditionalDetailsRequested"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<MarkApplicationStale>()
            // The board draws no screen before it: it is the time-based automation RequestAdditionalDetails schedules
            // (staleAfterDays), and its generated spec acts with WhenReceived, so it is a message handler.
            .TriggeredBy("Additional Details Requested, after staleAfterDays", TriggerKind.MessageHandler)
            .Emits<ApplicationMarkedStale>()
            .OnStream<Application>()
            .LinksToSpecification("MarkApplicationStale/application marked stale", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalDetailsRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("MarkApplicationStale"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationMarkedStale"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<CloseStaleApplication>()
            // As for MarkApplicationStale: scheduled by it (closesAfterDays), a message handler.
            .TriggeredBy("Application Marked Stale, after closesAfterDays", TriggerKind.MessageHandler)
            .Emits<ApplicationClosed>()
            .OnStream<Application>()
            .LinksToSpecification("CloseStaleApplication/application closed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ApplicationMarkedStale"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("CloseStaleApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationClosed"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Member'.
        model.Command<SubmitAdditionalDetails>()
            .TriggeredBy("Submit Additional Details", TriggerKind.Http)
            .Emits<AdditionalDetailsSubmitted>()
            .OnStream<Application>()
            .LinksToSpecification("SubmitAdditionalDetails/additional details submitted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalDetailsRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SubmitAdditionalDetails"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("AdditionalDetailsSubmitted"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<RejectApplication>()
            .TriggeredBy("Reject Application", TriggerKind.Http)
            .Emits<ApplicationRejected>()
            .OnStream<Application>()
            .LinksToSpecification("RejectApplication/application rejected", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalDetailsSubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RejectApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationRejected"),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<ApproveApplication>()
            .TriggeredBy("Approve Application", TriggerKind.Http)
            .Emits<ApplicationApproved>()
            .OnStream<Application>()
            .LinksToSpecification("ApproveApplication/application approved", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalDetailsSubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ApproveApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationApproved"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<ReviewApplication>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<RequestAdditionalDetails>()
            .Field("Id").OfType<ApplicationId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<MarkApplicationStale>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<CloseStaleApplication>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<SubmitAdditionalDetails>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<RejectApplication>()
            .Field("Id").OfType<ApplicationId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<ApproveApplication>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<AdditionalDetailsRequested>()
            .Field("StaleAfterDays").OfType<int>();

        model.Shape<ApplicationMarkedStale>()
            .Field("ClosesAfterDays").OfType<int>();

        model.Shape<ApplicationRejected>()
            .Field("RejectionReason").OfType<string>();

        model.Shape<PendingApplicationsQueue>()
            .Field("Id").OfType<ApplicationId>().Identity()
            .Field("ApplicationId").OfType<ApplicationId>()
            .Field("DogListingId").OfType<DogListingId>()
            .Field("ApplicantOwnerId").OfType<Guid>()
            .Field("Status").OfType<string>();
    }
}
