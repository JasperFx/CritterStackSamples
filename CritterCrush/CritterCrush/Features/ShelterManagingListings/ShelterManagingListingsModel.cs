// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.TheShelterRescueOrgSigningUp;

namespace CritterCrush.ShelterManagingListings;

public class ShelterManagingListingsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("ShelterManagingListings");

        // From chapter 'ShelterManagingListings', actor 'Shelter Staff'.
        // ⚠ slice 'ShelterDogListings': the view consumes no event — no event precedes 'ShelterDogListings' in any chapter.
        model.View<ShelterDogListings>()
            // The board draws the view first in the chapter and connects no event to it; one row per listing,
            // folded from the listing's own stream, gone when the listing is removed.
            .On<DogListingAdded>()
            .On<DogListingEdited>()
            .On<ListingStatusUpdated>()
            .On<DogListingRemoved>()
            .LinksToSpecification("ShelterDogListings/shelter dog listings", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("ShelterDogListings", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'ShelterManagingListings', actor 'Shelter Staff'.
        model.Command<EditDogListing>()
            .TriggeredBy("Edit Listing", TriggerKind.Http)
            // The board's example gives no earlier event, so the import inferred a stream start even with
            // --aggregate EditDogListing=DogListing; an edit appends to the listing it edits.
            .Against<DogListing>()
            .Emits<DogListingEdited>()
            .OnStream<DogListing>()
            .LinksToSpecification("EditDogListing/dog listing edited", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("EditDogListing"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogListingEdited"),
                ],
            });

        // From chapter 'ShelterManagingListings', actor 'Shelter Staff'.
        model.Command<RemoveDogListing>()
            .TriggeredBy("Remove Listing", TriggerKind.Http)
            // As for EditDogListing: a removal appends to the listing it removes.
            .Against<DogListing>()
            .Emits<DogListingRemoved>()
            .OnStream<DogListing>()
            .LinksToSpecification("RemoveDogListing/dog listing removed", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("RemoveDogListing"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DogListingRemoved"),
                ],
            });

        // From chapter 'ShelterManagingListings', actor 'Shelter Staff'.
        model.Command<UpdateListingStatus>()
            .TriggeredBy("Update Listing Status", TriggerKind.Http)
            .Against<DogListing>()
            .Emits<ListingStatusUpdated>()
            .OnStream<DogListing>()
            .Emits<ListingStatusUpdateBlockedAdoptedRequiresApproval>()
            .OnStream<DogListing>()
            // The board's steps list ApplicationsCancelledForRemovedListing and ApplicantNotifiedOfListingChange
            // after this command, but its prose makes them the events of two automations on DogListingRemoved and
            // DogListingEdited that cascade into Notifications, which is not built; this command emits neither.
            .LinksToSpecification("UpdateListingStatus/listing status updated", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogListingAdded"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("UpdateListingStatus"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ListingStatusUpdated"),
                ],
            })
            .LinksToSpecification("UpdateListingStatus/listing status update blocked when target is adopted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogListingAdded"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("UpdateListingStatus"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ListingStatusUpdateBlockedAdoptedRequiresApproval"),
                ],
            })
            .LinksToSpecification("UpdateListingStatus/listing status update blocked when currently adopted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogListingAdded"),
                    new GivenEventDescriptor("ApplicationApproved"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("UpdateListingStatus"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ListingStatusUpdateBlockedAdoptedRequiresApproval"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<EditDogListing>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("SignificantChange").OfType<bool>();

        model.Shape<RemoveDogListing>()
            .Field("Id").OfType<DogListingId>().Identity();

        model.Shape<UpdateListingStatus>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("Status").OfType<DogListingStatus>();

        model.Shape<DogListingEdited>()
            .Field("SignificantChange").OfType<bool>();

        model.Shape<ShelterDogListings>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("DogListingId").OfType<DogListingId>()
            .Field("Name").OfType<string>()
            .Field("Breed").OfType<string>()
            .Field("AgeInMonths").OfType<int>()
            .Field("Status").OfType<string>();
    }
}
