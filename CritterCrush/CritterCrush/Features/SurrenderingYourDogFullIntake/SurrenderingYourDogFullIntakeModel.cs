// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.ResumingADraftApplication;
using CritterCrush.SurrenderingYourDog;
using CritterCrush.TheShelterRescueOrgSigningUp;

namespace CritterCrush.SurrenderingYourDogFullIntake;

public class SurrenderingYourDogFullIntakeModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("SurrenderingYourDogFullIntake");
        // --aggregate: the nine intake steps decide against SurrenderingYourDog's Surrender. The board's note has
        // "Dog Surrender Accepted" open the in-progress intake rather than close the request, its examples arrange
        // DogSurrenderAccepted before each step, and every step names the request it works on (surrenderRequestId).
        model.ForAggregate<Surrender>().IdentifiedBy<SurrenderId>();
        // --aggregate ConfigureSurrenderIntakeMode=Shelter: the board's comment puts SurrenderIntakeMode on the shelter
        // account (TheShelterRescueOrgSigningUp's Shelter), so the setting appends to the shelter's stream.
        model.Aggregate<Shelter>().IdentifiedBy<ShelterId>();

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<ConfigureSurrenderIntakeMode>()
            .TriggeredBy("Shelter Settings", TriggerKind.Http)
            .Against<Shelter>()
            .Emits<SurrenderIntakeModeConfigured>()
            .OnStream<Shelter>()
            .LinksToSpecification("ConfigureSurrenderIntakeMode/surrender intake mode configured", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("ConfigureSurrenderIntakeMode"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("SurrenderIntakeModeConfigured"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<AddToWaitingList>()
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<AddedToWaitingList>()
            .OnStream<Surrender>()
            .LinksToSpecification("AddToWaitingList/added to waiting list", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("AddToWaitingList"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("AddedToWaitingList"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<ScheduleIntakeAppointment>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<IntakeAppointmentScheduled>()
            .OnStream<Surrender>()
            .LinksToSpecification("ScheduleIntakeAppointment/intake appointment scheduled", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ScheduleIntakeAppointment"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("IntakeAppointmentScheduled"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<CompleteSurrenderPaperwork>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<SurrenderPaperworkCompleted>()
            .OnStream<Surrender>()
            .LinksToSpecification("CompleteSurrenderPaperwork/surrender paperwork completed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("CompleteSurrenderPaperwork"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("SurrenderPaperworkCompleted"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<PaySurrenderFee>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<SurrenderFeePaid>()
            .OnStream<Surrender>()
            .LinksToSpecification("PaySurrenderFee/surrender fee paid", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("PaySurrenderFee"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("SurrenderFeePaid"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<PerformHealthCheck>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<HealthCheckCompleted>()
            .OnStream<Surrender>()
            .LinksToSpecification("PerformHealthCheck/health check completed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("PerformHealthCheck"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("HealthCheckCompleted"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<PerformBehaviorTest>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<BehaviorTestCompleted>()
            .OnStream<Surrender>()
            .LinksToSpecification("PerformBehaviorTest/behavior test completed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DogSurrenderAccepted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("PerformBehaviorTest"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("BehaviorTestCompleted"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<FinalizeOwnershipTransfer>()
            // No screen of its own on the board: one of the staff steps on the Surrender Intake Pipeline screen.
            .TriggeredBy("Surrender Intake Pipeline", TriggerKind.Http)
            .Emits<OwnershipTransferred>()
            .OnStream<Surrender>()
            .LinksToSpecification("FinalizeOwnershipTransfer/ownership transferred", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("BehaviorTestCompleted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("FinalizeOwnershipTransfer"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("OwnershipTransferred"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<FlagForOutcomeReview>()
            .TriggeredBy("Flag For Outcome Review", TriggerKind.Http)
            .Emits<OutcomeReviewFlagged>()
            .OnStream<Surrender>()
            .LinksToSpecification("FlagForOutcomeReview/outcome review flagged", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("BehaviorTestCompleted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("FlagForOutcomeReview"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("OutcomeReviewFlagged"),
                ],
            });

        // From chapter 'SurrenderingYourDogFullIntake', actor 'Shelter Staff'.
        model.Command<RecordEuthanasiaOutcome>()
            .TriggeredBy("Record Euthanasia Outcome", TriggerKind.Http)
            .Emits<EuthanasiaRecorded>()
            .OnStream<Surrender>()
            .LinksToSpecification("RecordEuthanasiaOutcome/euthanasia recorded", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("OutcomeReviewFlagged"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("RecordEuthanasiaOutcome"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("EuthanasiaRecorded"),
                ],
            });

        model.Shape<ConfigureSurrenderIntakeMode>()
            .Field("Id").OfType<ShelterId>().Identity()
            .Field("Mode").OfType<SurrenderIntakeMode>();

        // The board's surrenderRequestId on each intake step is the Surrender's own identity, the Id: the intake is the
        // accepted surrender request's own stream, not a second one, so the duplicate member is gone from the commands.
        model.Shape<AddToWaitingList>()
            .Field("Id").OfType<SurrenderId>().Identity();

        model.Shape<ScheduleIntakeAppointment>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("AppointmentDate").OfType<DateTimeOffset>();

        model.Shape<CompleteSurrenderPaperwork>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("LegalTransferSigned").OfType<bool>()
            .Field("OwnershipProofType").OfType<string>();

        model.Shape<PaySurrenderFee>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("FeeAmount").OfType<decimal>()
            .Field("FeeWaived").OfType<bool>();

        model.Shape<PerformHealthCheck>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("DogId").OfType<Guid>()
            .Field("PerformedBy").OfType<string>();

        model.Shape<PerformBehaviorTest>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("DogId").OfType<Guid>()
            .Field("PerformedBy").OfType<string>();

        model.Shape<FinalizeOwnershipTransfer>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("DogId").OfType<Guid>()
            .Field("ShelterId").OfType<ShelterId>();

        model.Shape<FlagForOutcomeReview>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("DogId").OfType<Guid>()
            .Field("Reason").OfType<string>()
            .Field("FlaggedBy").OfType<string>();

        model.Shape<RecordEuthanasiaOutcome>()
            .Field("Id").OfType<SurrenderId>().Identity()
            .Field("DogId").OfType<Guid>()
            .Field("Reason").OfType<string>()
            .Field("AuthorizedBy").OfType<string>();

        model.Shape<SurrenderIntakeModeConfigured>()
            .Field("Mode").OfType<SurrenderIntakeMode>();

        model.Shape<AddedToWaitingList>()
            .Field("WaitlistPosition").OfType<int>();

        model.Shape<IntakeAppointmentScheduled>()
            .Field("AppointmentDate").OfType<DateTimeOffset>();

        model.Shape<SurrenderPaperworkCompleted>()
            .Field("LegalTransferSigned").OfType<bool>()
            .Field("OwnershipProofType").OfType<string>();

        model.Shape<SurrenderFeePaid>()
            .Field("FeeAmount").OfType<decimal>()
            .Field("FeeWaived").OfType<bool>();

        model.Shape<HealthCheckCompleted>()
            .Field("VaccinesUpdated").OfType<bool>()
            .Field("MicrochipStatus").OfType<string>()
            .Field("HealthIssuesFound").OfType<bool>();

        model.Shape<BehaviorTestCompleted>()
            .Field("SuitableForRehoming").OfType<bool>()
            .Field("BehaviorNotes").OfType<string>();

        model.Shape<OwnershipTransferred>()
            .Field("PreviousOwnerId").OfType<Guid>()
            .Field("TransferredAt").OfType<DateTimeOffset>();
    }
}
