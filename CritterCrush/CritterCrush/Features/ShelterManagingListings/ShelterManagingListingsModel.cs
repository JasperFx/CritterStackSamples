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
            .LinksToSpecification("ShelterDogListings/shelter dog listings", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("ShelterDogListings", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'ShelterManagingListings', actor 'Shelter Staff'.
        model.Command<EditDogListing>()
            .TriggeredBy("Edit Listing", TriggerKind.Human)
            .StartsStream<DogListing>()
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
            .TriggeredBy("Remove Listing", TriggerKind.Human)
            .StartsStream<DogListing>()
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
            .TriggeredBy("Update Listing Status", TriggerKind.Human)
            .Against<DogListing>()
            .Emits<ListingStatusUpdated>()
            .OnStream<DogListing>()
            .Emits<ListingStatusUpdateBlockedAdoptedRequiresApproval>()
            .OnStream<DogListing>()
            .Emits<ApplicationsCancelledForRemovedListing>()
            .OnStream<DogListing>()
            .Emits<ApplicantNotifiedOfListingChange>()
            .OnStream<DogListing>()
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
            .Field("SignificantChange").OfType<bool>();

        model.Shape<UpdateListingStatus>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("Status").OfType<string>();

        model.Shape<DogListingEdited>()
            .Field("SignificantChange").OfType<bool>();

        model.Shape<ShelterDogListings>()
            .Field("Id").OfType<Guid>().Identity()
            .Field("DogListingId").OfType<DogListingId>()
            .Field("Name").OfType<string>()
            .Field("Breed").OfType<string>()
            .Field("AgeInMonths").OfType<int>()
            .Field("Status").OfType<string>();
    }
}
