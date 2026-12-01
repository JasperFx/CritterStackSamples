// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.SurrenderingYourDog;
using CritterCrush.BookingAppointments;

namespace CritterCrush.FosteringADog;

public class FosteringADogModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("FosteringADog");
        model.ForAggregate<FosterApplication>().IdentifiedBy<FosterApplicationId>();

        // From chapter 'FosteringADog', actor 'Foster Caregiver'.
        model.Command<ApplyToFoster>()
            .TriggeredBy("Foster Program", TriggerKind.Http)
            .StartsStream<FosterApplication>()
            .Emits<FosterApplicationSubmitted>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("ApplyToFoster/foster application submitted", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("ApplyToFoster"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterApplicationSubmitted"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.View<FosterApplicationsQueue>()
            .On<FosterApplicationSubmitted>()
            // The board shows the queue once, after the submission; the row also follows the decision.
            .On<FosterApplicationReviewed>()
            .On<FosterCaregiverApproved>()
            .On<FosterApplicationRejected>()
            .LinksToSpecification("FosterApplicationsQueue/foster applications queue", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("FosterApplicationSubmitted"),
                ],
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("FosterApplicationsQueue", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<ReviewFosterApplication>()
            .TriggeredBy("Foster Applications Queue", TriggerKind.Http)
            .Emits<FosterApplicationReviewed>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("ReviewFosterApplication/foster application reviewed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("FosterApplicationSubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ReviewFosterApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterApplicationReviewed"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<ApproveFosterCaregiver>()
            .TriggeredBy("Approve Foster Caregiver", TriggerKind.Http)
            .Emits<FosterCaregiverApproved>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("ApproveFosterCaregiver/foster caregiver approved", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("FosterApplicationReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ApproveFosterCaregiver"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterCaregiverApproved"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<RejectFosterApplication>()
            .TriggeredBy("Reject Foster Application", TriggerKind.Http)
            .Emits<FosterApplicationRejected>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("RejectFosterApplication/foster application rejected", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("FosterApplicationReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RejectFosterApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterApplicationRejected"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<PlaceDogInFoster>()
            .TriggeredBy("Place Dog In Foster", TriggerKind.Http)
            .Emits<DogPlacedInFoster>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("PlaceDogInFoster/dog placed in foster", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("FosterCaregiverApproved"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("PlaceDogInFoster"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogPlacedInFoster"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<MarkFosterDogReadyForAdoption>()
            .TriggeredBy("Foster Dog Ready For Adoption", TriggerKind.Http)
            .Emits<FosterDogMarkedReadyForAdoption>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("MarkFosterDogReadyForAdoption/foster dog marked ready for adoption", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogPlacedInFoster"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("MarkFosterDogReadyForAdoption"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterDogMarkedReadyForAdoption"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Foster Caregiver'.
        model.Command<ConvertFosterToAdoption>()
            .TriggeredBy("Adopt My Foster Dog", TriggerKind.Http)
            .Emits<FosterConvertedToAdoption>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("ConvertFosterToAdoption/foster converted to adoption", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogPlacedInFoster"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ConvertFosterToAdoption"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterConvertedToAdoption"),
                ],
            });

        // From chapter 'FosteringADog', actor 'Admin'.
        model.Command<EndFosterPlacement>()
            .TriggeredBy("End Foster Placement", TriggerKind.Http)
            .Emits<FosterPlacementEnded>()
            .OnStream<FosterApplication>()
            .LinksToSpecification("EndFosterPlacement/foster placement ended", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogPlacedInFoster"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("EndFosterPlacement"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("FosterPlacementEnded"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<FosterApplication>()
            .Field("Id").OfType<FosterApplicationId>().Identity();

        model.Shape<ApplyToFoster>()
            .Field("HomeType").OfType<string>()
            .Field("HasGarden").OfType<bool>()
            .Field("HasOtherPets").OfType<bool>()
            .Field("AvailableFrom").OfType<DateTimeOffset>();

        model.Shape<ReviewFosterApplication>()
            .Field("Id").OfType<FosterApplicationId>().Identity();

        model.Shape<ApproveFosterCaregiver>()
            .Field("Id").OfType<FosterApplicationId>().Identity();

        model.Shape<RejectFosterApplication>()
            .Field("Id").OfType<FosterApplicationId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<PlaceDogInFoster>()
            .Field("DogListingId").OfType<Guid>()
            .Field("FosterApplicationId").OfType<FosterApplicationId>().Identity();

        model.Shape<MarkFosterDogReadyForAdoption>()
            .Field("Id").OfType<FosterApplicationId>().Identity();

        model.Shape<ConvertFosterToAdoption>()
            .Field("Id").OfType<FosterApplicationId>().Identity();

        model.Shape<EndFosterPlacement>()
            .Field("Id").OfType<FosterApplicationId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<FosterApplicationsQueue>()
            .Field("Id").OfType<FosterApplicationId>().Identity()
            .Field("FosterApplicationId").OfType<FosterApplicationId>()
            .Field("ApplicantOwnerId").OfType<Guid>()
            .Field("Status").OfType<string>();
    }
}
