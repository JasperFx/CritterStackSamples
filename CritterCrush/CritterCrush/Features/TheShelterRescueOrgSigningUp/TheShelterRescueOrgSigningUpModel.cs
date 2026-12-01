// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.ShelterManagingListings;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

public class TheShelterRescueOrgSigningUpModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("TheShelterRescueOrgSigningUp");
        // ⚠ inferred: 6 of the 6 commands here decide against Shelter, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<Shelter>().IdentifiedBy<ShelterId>();
        model.Aggregate<DogListing>().IdentifiedBy<DogListingId>();

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Shelter Staff'.
        // ⚠ inferred: starts the Shelter stream — no example gives it an earlier Shelter event; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<RequestShelterAccount>()
            .TriggeredBy("Request Shelter Account", TriggerKind.Http)
            .StartsStream<Shelter>()
            .Emits<ShelterAccountRequested>()
            .OnStream<Shelter>()
            .LinksToSpecification("RequestShelterAccount/shelter account requested", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("RequestShelterAccount"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterAccountRequested"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Admin'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<FlagVerificationIssues>()
            .TriggeredBy("Verification Review", TriggerKind.Http)
            .Emits<VerificationIssuesFound>()
            .OnStream<Shelter>()
            .LinksToSpecification("FlagVerificationIssues/verification issues found", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("FlagVerificationIssues"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("VerificationIssuesFound"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<ResubmitShelterAccountRequest>()
            .TriggeredBy("Resubmit Shelter Request", TriggerKind.Http)
            .Emits<ShelterAccountRequestResubmitted>()
            .OnStream<Shelter>()
            .LinksToSpecification("ResubmitShelterAccountRequest/shelter account request resubmitted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("VerificationIssuesFound"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ResubmitShelterAccountRequest"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterAccountRequestResubmitted"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Admin'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<VerifyShelter>()
            // The board draws no screen before it, so the import declared no trigger and the scaffold would not
            // choose one; its generated spec acts with WhenReceived, so it is a message handler.
            .TriggeredBy("Verify Shelter", TriggerKind.MessageHandler)
            .Emits<ShelterReverified>()
            .OnStream<Shelter>()
            .Emits<ShelterVerified>()
            .OnStream<Shelter>()
            .LinksToSpecification("VerifyShelter/shelter reverified", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountRequestResubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("VerifyShelter"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterReverified"),
                ],
            })
            .LinksToSpecification("VerifyShelter/shelter verified", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountRequested"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("VerifyShelter"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterVerified"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<CreateShelterAccount>()
            // The board draws no screen before it, so the import declared no trigger and the scaffold would not
            // choose one; its generated spec acts with WhenReceived, so it is a message handler.
            .TriggeredBy("Create Shelter Account", TriggerKind.MessageHandler)
            .Emits<ShelterAccountCreated>()
            .OnStream<Shelter>()
            .LinksToSpecification("CreateShelterAccount/shelter account created verified first try", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterVerified"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("CreateShelterAccount"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterAccountCreated"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Shelter Staff'.
        // ⚠ draws on several streams (DogListing, Shelter): choose several [WriteModel] IEventStream<T> parameters or a DCB decider (bobcat#443).
        model.Command<AddDogListing>()
            .TriggeredBy("Add First Dog Listing", TriggerKind.Http)
            .StartsStream<DogListing>()
            .Against<Shelter>()
            .Emits<DogListingAdded>()
            .OnStream<DogListing>()
            .LinksToSpecification("AddDogListing/dog listing added", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountCreated"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("AddDogListing"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogListingAdded"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Admin'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<ApproveShelterAccount>()
            // The board draws no screen before it, so the import declared no trigger and the scaffold would not
            // choose one; its generated spec acts with WhenReceived, so it is a message handler.
            .TriggeredBy("Approve Shelter Account", TriggerKind.MessageHandler)
            .Emits<ShelterAccountCreatedAdminOverride>()
            .OnStream<Shelter>()
            .LinksToSpecification("ApproveShelterAccount/admin manually approves a flagged shelter application", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountRequested"),
                    new GivenEventDescriptor("VerificationIssuesFound"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ApproveShelterAccount"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterAccountCreatedAdminOverride"),
                ],
            });

        // From chapter 'TheShelterRescueOrgSigningUp', actor 'Admin'.
        // ⚠ inferred: decides against Shelter — its examples give Shelter events before it appends; 'Shelter' is the subject 7 of its 8 events share.
        model.Command<RejectShelterApplication>()
            // The board draws no screen before it, so the import declared no trigger and the scaffold would not
            // choose one; its generated spec acts with WhenReceived, so it is a message handler.
            .TriggeredBy("Reject Shelter Application", TriggerKind.MessageHandler)
            .Emits<ShelterApplicationRejected>()
            .OnStream<Shelter>()
            .LinksToSpecification("RejectShelterApplication/admin rejects a flagged shelter application with a reason", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShelterAccountRequested"),
                    new GivenEventDescriptor("VerificationIssuesFound"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RejectShelterApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShelterApplicationRejected"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<Shelter>()
            .Field("Id").OfType<ShelterId>().Identity();

        model.Shape<DogListing>()
            .Field("Id").OfType<DogListingId>().Identity();

        model.Shape<RequestShelterAccount>()
            .Field("BusinessDetails").OfType<string>()
            .Field("UtilityBillDocumentId").OfType<Guid>();

        model.Shape<FlagVerificationIssues>()
            .Field("Id").OfType<ShelterId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<ResubmitShelterAccountRequest>()
            .Field("Id").OfType<ShelterId>().Identity();

        model.Shape<VerifyShelter>()
            .Field("Id").OfType<ShelterId>().Identity();

        model.Shape<CreateShelterAccount>()
            .Field("Id").OfType<ShelterId>().Identity();

        model.Shape<AddDogListing>()
            .Field("ShelterId").OfType<ShelterId>().Identity();

        model.Shape<ApproveShelterAccount>()
            .Field("Id").OfType<ShelterId>().Identity();

        model.Shape<RejectShelterApplication>()
            .Field("Id").OfType<ShelterId>().Identity()
            .Field("Reason").OfType<string>();

        model.Shape<DogListingAdded>()
            .Field("Status").OfType<DogListingStatus>();
    }
}
