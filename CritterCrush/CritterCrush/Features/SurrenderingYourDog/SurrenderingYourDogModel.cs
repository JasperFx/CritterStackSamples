// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.FosteringADog;
using CritterCrush.BookingAppointments;

namespace CritterCrush.SurrenderingYourDog;

public class SurrenderingYourDogModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("SurrenderingYourDog");
        // ⚠ inferred: 5 of the 5 commands here decide against Surrender, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<Surrender>().IdentifiedBy<SurrenderId>();

        // From chapter 'SurrenderingYourDog', actor 'Member'.
        // ⚠ inferred: starts the Surrender stream — no example gives it an earlier Surrender event; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<RequestDogSurrender>()
            .TriggeredBy("Surrender My Dog", TriggerKind.Http)
            .StartsStream<Surrender>()
            .Emits<DogSurrenderRequested>()
            .OnStream<Surrender>()
            .LinksToSpecification("RequestDogSurrender/dog surrender requested", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("RequestDogSurrender"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogSurrenderRequested"),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Admin'.
        model.View<SurrenderReviewQueue>()
            .On<DogSurrenderRequested>()
            // The board shows the queue once, after the request; the row also follows the review to its decision.
            .On<SurrenderRequestReviewed>()
            .On<AdditionalSurrenderDetailsRequested>()
            .On<AdditionalSurrenderDetailsSubmitted>()
            .On<DogSurrenderAccepted>()
            .On<DogSurrenderDeclined>()
            .LinksToSpecification("SurrenderReviewQueue/surrender review queue", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderRequested"),
                ],
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("SurrenderReviewQueue", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Admin'.
        // ⚠ inferred: decides against Surrender — its examples give Surrender events before it appends; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<ReviewSurrenderRequest>()
            .TriggeredBy("Surrender Review Queue", TriggerKind.Http)
            .Emits<SurrenderRequestReviewed>()
            .OnStream<Surrender>()
            .LinksToSpecification("ReviewSurrenderRequest/surrender request reviewed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ReviewSurrenderRequest"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("SurrenderRequestReviewed"),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Admin'.
        // ⚠ inferred: decides against Surrender — its examples give Surrender events before it appends; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<RequestAdditionalSurrenderDetails>()
            .TriggeredBy("Request Additional Surrender Details", TriggerKind.Http)
            .Emits<AdditionalSurrenderDetailsRequested>()
            .OnStream<Surrender>()
            .LinksToSpecification("RequestAdditionalSurrenderDetails/additional surrender details requested", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("SurrenderRequestReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RequestAdditionalSurrenderDetails"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("AdditionalSurrenderDetailsRequested"),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Member'.
        // ⚠ inferred: decides against Surrender — its examples give Surrender events before it appends; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<SubmitAdditionalSurrenderDetails>()
            .TriggeredBy("Submit Additional Surrender Details", TriggerKind.Http)
            .Emits<AdditionalSurrenderDetailsSubmitted>()
            .OnStream<Surrender>()
            .LinksToSpecification("SubmitAdditionalSurrenderDetails/additional surrender details submitted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalSurrenderDetailsRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SubmitAdditionalSurrenderDetails"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("AdditionalSurrenderDetailsSubmitted"),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Admin'.
        // ⚠ inferred: decides against Surrender — its examples give Surrender events before it appends; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<AcceptDogSurrender>()
            .TriggeredBy("Accept Dog Surrender", TriggerKind.Http)
            .Emits<DogSurrenderAccepted>()
            .OnStream<Surrender>()
            .LinksToSpecification("AcceptDogSurrender/dog surrender accepted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("SurrenderRequestReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("AcceptDogSurrender"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogSurrenderAccepted"),
                ],
            })
            .LinksToSpecification("AcceptDogSurrender/dog surrender accepted after additional details", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("AdditionalSurrenderDetailsSubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("AcceptDogSurrender"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogSurrenderAccepted"),
                ],
            });

        // From chapter 'SurrenderingYourDog', actor 'Admin'.
        // ⚠ inferred: decides against Surrender — its examples give Surrender events before it appends; 'Surrender' is the subject 6 of its 6 events share.
        model.Command<DeclineDogSurrender>()
            .TriggeredBy("Decline Dog Surrender", TriggerKind.Http)
            .Emits<DogSurrenderDeclined>()
            .OnStream<Surrender>()
            .LinksToSpecification("DeclineDogSurrender/dog surrender declined", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("SurrenderRequestReviewed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("DeclineDogSurrender"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogSurrenderDeclined"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<Surrender>()
            .Field("Id").OfType<SurrenderId>().Identity();

        model.Shape<RequestDogSurrender>()
            .Field("DogName").OfType<string>()
            .Field("Breed").OfType<string>()
            .Field("AgeInMonths").OfType<int>()
            .Field("ReasonForSurrender").OfType<string>()
            .Field("TemperamentNotes").OfType<string>()
            .Field("HealthNotes").OfType<string>();

        model.Shape<ReviewSurrenderRequest>()
            .Field("Id").OfType<SurrenderId>().Identity();

        model.Shape<RequestAdditionalSurrenderDetails>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<SubmitAdditionalSurrenderDetails>()
            .Field("Id").OfType<SurrenderId>().Identity();

        model.Shape<AcceptDogSurrender>()
            .Field("Id").OfType<SurrenderId>().Identity();

        model.Shape<DeclineDogSurrender>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<SurrenderReviewQueue>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("SurrenderId").OfType<SurrenderId>()
            .Field("DogName").OfType<string>()
            .Field("OwnerOwnerId").OfType<Guid>()
            .Field("Status").OfType<string>();
    }
}
