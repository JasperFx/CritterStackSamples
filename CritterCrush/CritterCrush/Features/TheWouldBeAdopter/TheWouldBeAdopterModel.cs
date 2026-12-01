// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.ShelterReviewsApplication;

namespace CritterCrush.TheWouldBeAdopter;

public class TheWouldBeAdopterModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("TheWouldBeAdopter");
        // ⚠ inferred: 2 of the 3 commands here decide against SignUp, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<SignUp>().IdentifiedBy<SignUpId>();
        model.Aggregate<Application>().IdentifiedBy<ApplicationId>();

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ slice 'AdoptionListings': the view consumes no event — no event precedes 'AdoptionListings' in any chapter.
        model.View<AdoptionListings>()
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
            .LinksToSpecification("DogProfile/dog profile", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("DogProfile", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ inferred: starts the SignUp stream — no example gives it an earlier SignUp event; no subject is shared by most of SignUpInitiated, ConfirmationEmailSent, ProfileConfirmed, so named for SignUpInitiated.
        model.Command<InitiateSignUp>()
            .TriggeredBy("Sign Up", TriggerKind.Human)
            .StartsStream<SignUp>()
            .Emits<SignUpInitiated>()
            .OnStream<SignUp>()
            .LinksToSpecification("InitiateSignUp/sign up initiated", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("InitiateSignUp"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("SignUpInitiated"),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ inferred: decides against SignUp — its examples give SignUp events before it appends; no subject is shared by most of SignUpInitiated, ConfirmationEmailSent, ProfileConfirmed, so named for SignUpInitiated.
        model.Command<SendConfirmationEmail>()
            .Emits<ConfirmationEmailSent>()
            .OnStream<SignUp>()
            .LinksToSpecification("SendConfirmationEmail/confirmation email sent", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("SignUpInitiated"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SendConfirmationEmail"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ConfirmationEmailSent"),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        // ⚠ inferred: decides against SignUp — its examples give SignUp events before it appends; no subject is shared by most of SignUpInitiated, ConfirmationEmailSent, ProfileConfirmed, so named for SignUpInitiated.
        model.Command<ConfirmProfile>()
            .TriggeredBy("Confirm Profile", TriggerKind.Human)
            .Emits<ProfileConfirmed>()
            .OnStream<SignUp>()
            .LinksToSpecification("ConfirmProfile/profile confirmed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ConfirmationEmailSent"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ConfirmProfile"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ProfileConfirmed"),
                ],
            });

        // From chapter 'TheWouldBeAdopter', actor 'Member'.
        model.Command<SubmitApplication>()
            .TriggeredBy("Submit Application", TriggerKind.Human)
            .StartsStream<Application>()
            .Emits<ApplicationSubmitted>()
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
            .TriggeredBy("Application Limit Reached", TriggerKind.Human)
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
        model.Shape<SignUp>()
            .Field("Id").OfType<SignUpId>().Identity();

        model.Shape<SendConfirmationEmail>()
            .Field("Id").OfType<SignUpId>().Identity();

        model.Shape<ConfirmProfile>()
            .Field("Id").OfType<SignUpId>().Identity();

        model.Shape<SubmitApplication>()
            .Field("MaxOpenApplications").OfType<int>()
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

        model.Shape<ApplicationSubmitted>()
            .Field("WasDuplicate").OfType<bool>();

        model.Shape<DuplicateSubmissionIgnored>()
            .Field("WasDuplicate").OfType<bool>();

        model.Shape<AdoptionListings>()
            .Field("Id").OfType<Guid>().Identity()
            .Field("DogListingId").OfType<Guid>()
            .Field("Name").OfType<string>()
            .Field("Breed").OfType<string>()
            .Field("ShelterAccountId").OfType<Guid>();

        model.Shape<DogProfile>()
            .Field("Id").OfType<Guid>().Identity()
            .Field("DogListingId").OfType<Guid>()
            .Field("Name").OfType<string>()
            .Field("AgeInMonths").OfType<int>()
            .Field("Bio").OfType<string>();
    }
}
