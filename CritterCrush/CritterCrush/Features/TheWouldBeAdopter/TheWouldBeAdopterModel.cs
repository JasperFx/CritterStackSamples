// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.ShelterReviewsApplication;
using CritterCrush.ShelterManagingListings;
using CritterCrush.TheShelterRescueOrgSigningUp;

namespace CritterCrush.TheWouldBeAdopter;

public class TheWouldBeAdopterModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("TheWouldBeAdopter");
        // The import made SignUp the default from the three sign-up commands this chapter's steps repeat; those
        // slices are TheCuriousNewDogOwner's, not built here, so the two commands left decide against Application.
        model.ForAggregate<Application>().IdentifiedBy<ApplicationId>();

        // Initiate Sign-Up, Send Confirmation Email and Confirm Profile are TheCuriousNewDogOwner's slices, which this
        // chapter's steps repeat: with only this chapter imported they landed here. They are not declared until that
        // chapter is built; SubmitApplication's examples still arrange ProfileConfirmed on a SignUp stream.

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ slice 'AdoptionListings': the view consumes no event — no event precedes 'AdoptionListings' in any chapter.
        model.View<AdoptionListings>()
            // The board says Browse is a direct state view over every DogListing and connects no event to it: one row per
            // listing, folded from the listing's own stream, gone when the listing is removed.
            .On<DogListingAdded>()
            .On<DogListingEdited>()
            .On<ListingStatusUpdated>()
            .On<DogListingRemoved>()
            .LinksToSpecification("AdoptionListings/adoption listings", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("AdoptionListings", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ slice 'DogProfile': the view consumes no event — no event precedes 'DogProfile' in any chapter.
        model.View<DogProfile>()
            // As for AdoptionListings: the listing's detail page, folded from the listing's own stream.
            .On<DogListingAdded>()
            .On<DogListingEdited>()
            .On<DogListingRemoved>()
            .LinksToSpecification("DogProfile/dog profile", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("DogProfile", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        model.Command<SubmitApplication>()
            .TriggeredBy("Submit Application", TriggerKind.Http)
            .StartsStream<Application>()
            .Emits<ApplicationSubmitted>()
            .OnStream<Application>()
            // The board's "Application Limit Reached" event follows a screen of the same name, and the import attached
            // it to no slice and wrote no type (write-specs did); it is this command's refusal, as its example says.
            .Emits<ApplicationLimitReached>()
            .OnStream<Application>()
            .LinksToSpecification("SubmitApplication/application submitted", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ProfileConfirmed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SubmitApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationSubmitted"),
                ],
            })
            .LinksToSpecification("SubmitApplication/application limit reached", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ProfileConfirmed"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SubmitApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationLimitReached"),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        model.Command<ResubmitSameApplication>()
            .TriggeredBy("Application Limit Reached", TriggerKind.Http)
            .Against<Application>()
            .Emits<DuplicateSubmissionIgnored>()
            .OnStream<Application>()
            .LinksToSpecification("ResubmitSameApplication/duplicate submission ignored", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ApplicationSubmitted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ResubmitSameApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DuplicateSubmissionIgnored"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        // The board puts maxOpenApplications on the command too; the limit is the application's rule, not the
        // applicant's to send, so it is carried by ApplicationLimitReached only.
        model.Shape<SubmitApplication>()
            .Field("HouseholdSize").OfType<int>()
            .Field("HomeOwnership").OfType<string>()
            .Field("HomeType").OfType<string>()
            .Field("HasGarden").OfType<bool>()
            .Field("GardenSize").OfType<string>()
            .Field("GardenEnclosed").OfType<bool>()
            .Field("HasChildren").OfType<bool>()
            .Field("ChildrenAgeRange").OfType<string>()
            .Field("HasOtherPets").OfType<bool>()
            .Field("OtherPetsDetails").OfType<string>()
            .Field("DailyAloneHours").OfType<int>()
            .Field("HasUpcomingExtendedAbsence").OfType<bool>()
            .Field("PreferredEnergyLevel").OfType<string>()
            .Field("DailyExerciseCommitment").OfType<string>()
            .Field("PastDogOwnershipExperience").OfType<bool>()
            .Field("WillingToCareForMedicalNeedsDog").OfType<bool>()
            .Field("WillingToCareForNervousDog").OfType<bool>()
            .Field("DataProcessingConsent").OfType<bool>();

        model.Shape<ResubmitSameApplication>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<ApplicationLimitReached>()
            .Field("MaxOpenApplications").OfType<int>();

        model.Shape<ApplicationSubmitted>()
            .Field("WasDuplicate").OfType<bool>();

        model.Shape<DuplicateSubmissionIgnored>()
            .Field("WasDuplicate").OfType<bool>();

        model.Shape<AdoptionListings>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("DogListingId").OfType<DogListingId>()
            .Field("Name").OfType<string>()
            .Field("Breed").OfType<string>()
            .Field("ShelterAccountId").OfType<ShelterId>();

        model.Shape<DogProfile>()
            .Field("Id").OfType<DogListingId>().Identity()
            .Field("DogListingId").OfType<DogListingId>()
            .Field("Name").OfType<string>()
            .Field("AgeInMonths").OfType<int>()
            .Field("Bio").OfType<string>();
    }
}
