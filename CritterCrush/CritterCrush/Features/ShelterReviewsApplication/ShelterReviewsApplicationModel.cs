// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.TheWouldBeAdopter;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.ShelterManagingListings;
using CritterCrush.VolunteeringAndHomeChecks;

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
            .LinksToSpecification("PendingApplicationsQueue/pending applications queue", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("PendingApplicationsQueue", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'ShelterReviewsApplication', actor 'Shelter Staff'.
        model.Command<ReviewApplication>()
            .TriggeredBy("Review Application", TriggerKind.Human)
            .StartsStream<Application>()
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
            .TriggeredBy("Request Additional Details", TriggerKind.Human)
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
            .TriggeredBy("Submit Additional Details", TriggerKind.Human)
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
            .TriggeredBy("Reject Application", TriggerKind.Human)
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
            .TriggeredBy("Approve Application", TriggerKind.Human)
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
            .Field("Id").OfType<Guid>().Identity()
            .Field("ApplicationId").OfType<ApplicationId>()
            .Field("DogListingId").OfType<Guid>()
            .Field("ApplicantOwnerId").OfType<Guid>()
            .Field("Status").OfType<string>();
    }
}
