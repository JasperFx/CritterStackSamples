// Imported from an eventmodelers.ai board by `critterstack import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using JasperFx.Events.EventModeling;
using CritterCrush;

namespace CritterCrush.VolunteerShiftRoster;

public class VolunteerShiftRosterModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("VolunteerShiftRoster");
        // ⚠ inferred: 3 of the 3 commands here decide against Shift, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<Shift>().IdentifiedBy<ShiftId>().Inferred();

        // From chapter 'VolunteerShiftRoster', actor 'Shelter Staff'.
        // ⚠ inferred: starts the Shift stream — no example gives it an earlier Shift event; 'Shift' is the subject 3 of its 4 events share.
        model.Command<CreateShift>()
            .TriggeredBy("Create Shift", TriggerKind.Human)
            .StartsStream<Shift>().Inferred()
            .Emits<ShiftCreated>()
            .OnStream<Shift>()
            .LinksToSpecification("CreateShift/shift created", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("CreateShift"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShiftCreated"),
                ],
            });

        // From chapter 'VolunteerShiftRoster', actor 'Volunteer'.
        model.View<OpenShifts>()
            .On<ShiftCreated>()
            .LinksToSpecification("OpenShifts/open shifts", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShiftCreated"),
                ],
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("OpenShifts", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'VolunteerShiftRoster', actor 'Volunteer'.
        // ⚠ inferred: decides against Shift — its examples give Shift events before it appends; 'Shift' is the subject 3 of its 4 events share.
        model.Command<SignUpForShift>()
            .TriggeredBy("Sign Up For Shift", TriggerKind.Human)
            .Emits<VolunteerSignedUpForShift>()
            .OnStream<Shift>()
            .LinksToSpecification("SignUpForShift/volunteer signed up for shift", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShiftCreated"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("SignUpForShift"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("VolunteerSignedUpForShift"),
                ],
            });

        // From chapter 'VolunteerShiftRoster', actor 'Shelter Staff'.
        model.View<ShiftRoster>()
            .On<VolunteerSignedUpForShift>()
            .LinksToSpecification("ShiftRoster/shift roster", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("VolunteerSignedUpForShift"),
                ],
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("ShiftRoster", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'VolunteerShiftRoster', actor 'Volunteer'.
        // ⚠ inferred: decides against Shift — its examples give Shift events before it appends; 'Shift' is the subject 3 of its 4 events share.
        model.Command<CancelShiftSignup>()
            .TriggeredBy("Cancel Shift Signup", TriggerKind.Human)
            .Emits<ShiftSignupCancelled>()
            .OnStream<Shift>()
            .LinksToSpecification("CancelShiftSignup/shift signup cancelled", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("VolunteerSignedUpForShift"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("CancelShiftSignup"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShiftSignupCancelled"),
                ],
            });

        // From chapter 'VolunteerShiftRoster', actor 'Shelter Staff'.
        // ⚠ inferred: decides against Shift — its examples give Shift events before it appends; 'Shift' is the subject 3 of its 4 events share.
        model.Command<CancelShift>()
            .TriggeredBy("Cancel Shift", TriggerKind.Human)
            .Emits<ShiftCancelled>()
            .OnStream<Shift>()
            .LinksToSpecification("CancelShift/shift cancelled", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("ShiftCreated"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("CancelShift"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ShiftCancelled"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<Shift>()
            .Field("Id").OfType<ShiftId>().Identity();

        model.Shape<SignUpForShift>()
            .Field("Id").OfType<ShiftId>().Identity();

        model.Shape<CancelShiftSignup>()
            .Field("Id").OfType<ShiftId>().Identity();

        model.Shape<CancelShift>()
            .Field("Id").OfType<ShiftId>().Identity();

        model.Shape<OpenShifts>()
            .Field("Id").OfType<ShiftId>().Identity();

        model.Shape<ShiftRoster>()
            .Field("Id").OfType<ShiftId>().Identity();
    }
}
