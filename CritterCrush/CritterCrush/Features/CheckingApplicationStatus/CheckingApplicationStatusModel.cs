// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.TheWouldBeAdopter;
using CritterCrush.ShelterReviewsApplication;

namespace CritterCrush.CheckingApplicationStatus;

public class CheckingApplicationStatusModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("CheckingApplicationStatus");

        // From chapter 'CheckingApplicationStatus', actor 'Member'.
        // ⚠ slice 'ApplicationStatus': the view consumes no event — no event precedes 'ApplicationStatus' in any chapter.
        model.View<ApplicationStatus>()
            // The board says it is a direct state view of the applicant's application and connects no event to it: one
            // row per application, folded from the application's own stream.
            .On<ApplicationSubmitted>()
            .On<ApplicationLimitReached>()
            .On<ApplicationReviewed>()
            .On<AdditionalDetailsRequested>()
            .On<AdditionalDetailsSubmitted>()
            .On<ApplicationMarkedStale>()
            .On<ApplicationClosed>()
            .On<ApplicationRejected>()
            .On<ApplicationApproved>()
            .On<ApplicationWithdrawn>()
            .LinksToSpecification("ApplicationStatus/application status", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("ApplicationStatus", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'CheckingApplicationStatus', actor 'Member'.
        model.Command<WithdrawApplication>()
            .TriggeredBy("Withdraw Application", TriggerKind.Http)
            .Against<Application>()
            .Emits<ApplicationWithdrawn>()
            .OnStream<Application>()
            // The board's "Withdrawal Blocked: Already Approved" follows the "Can't Withdraw" screen, so the import attached
            // it to no slice; its example (given ApplicationApproved, when Withdraw Application) makes it this command's
            // refusal, recorded on the application as ShelterManagingListings records its blocked status change.
            .Emits<WithdrawalBlockedAlreadyApproved>()
            .OnStream<Application>()
            .LinksToSpecification("WithdrawApplication/application withdrawn", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("WithdrawApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationWithdrawn"),
                ],
            })
            .LinksToSpecification("WithdrawApplication/withdrawal blocked already approved", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ApplicationApproved"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("WithdrawApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("WithdrawalBlockedAlreadyApproved"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<WithdrawApplication>()
            .Field("Id").OfType<ApplicationId>().Identity();

        model.Shape<ApplicationStatus>()
            .Field("Id").OfType<ApplicationId>().Identity()
            .Field("Status").OfType<string>();
    }
}
