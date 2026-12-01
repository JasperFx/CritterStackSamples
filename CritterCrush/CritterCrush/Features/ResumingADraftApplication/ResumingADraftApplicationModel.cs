// Imported from an eventmodelers.ai board by `bobcat import-event-model`.
//
// This is ordinary C# and nothing regenerates it. The segmentation an import performs is a
// set of reported guesses, so a wrong guess is a one-line edit here rather than a re-import.

using System;
using JasperFx.Events.EventModeling;
using CritterCrush;
using CritterCrush.SurrenderingYourDogFullIntake;

namespace CritterCrush.ResumingADraftApplication;

public class ResumingADraftApplicationModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("ResumingADraftApplication");
        // ⚠ inferred: 2 of the 2 commands here decide against DraftApplication, so it is the
        // default; .Against<T>() on a slice replaces it, and .NoAggregate() says it has none.
        model.ForAggregate<DraftApplication>().IdentifiedBy<DraftApplicationId>();

        // From chapter 'ResumingADraftApplication', actor 'Member'.
        // ⚠ slice 'DraftApplications': the view consumes no event — no event precedes 'DraftApplications' in any chapter.
        model.View<DraftApplications>()
            // The board connects no event to the view: it is a direct state view over the member's own drafts. One row
            // per draft, folded from the draft's own stream.
            .On<DraftApplicationStarted>()
            .On<DraftApplicationResumed>()
            .On<DraftApplicationClosedDogNoLongerAvailable>()
            .On<ApplicationDetailsEdited>()
            .LinksToSpecification("DraftApplications/draft applications", new SpecificationBody
            {
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.ReadModel("DraftApplications", SpecificationReadModelShape.Single, SpecificationMatchMode.Subset),
                ],
            });

        // From chapter 'ResumingADraftApplication', actor 'Member'.
        // ⚠ inferred: starts the DraftApplication stream — no example gives it an earlier DraftApplication event; 'DraftApplication' is the subject 3 of its 4 events share.
        model.Command<StartDraftApplication>()
            .TriggeredBy("Start Draft Application", TriggerKind.Http)
            .StartsStream<DraftApplication>()
            .Emits<DraftApplicationStarted>()
            .OnStream<DraftApplication>()
            .LinksToSpecification("StartDraftApplication/draft application started", new SpecificationBody
            {
                Act = SpecificationActDescriptor.MessageReceived("StartDraftApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DraftApplicationStarted"),
                ],
            });

        // From chapter 'ResumingADraftApplication', actor 'Member'.
        // ⚠ inferred: decides against DraftApplication — its examples give DraftApplication events before it appends; 'DraftApplication' is the subject 3 of its 4 events share.
        model.Command<ResumeDraftApplication>()
            // The board has no screen right before it; its "Draft Applications" screen, which the import found triggers
            // nothing, is where the member reopens a draft.
            .TriggeredBy("Draft Applications", TriggerKind.Http)
            .Emits<DraftApplicationResumed>()
            .OnStream<DraftApplication>()
            .Emits<DraftApplicationClosedDogNoLongerAvailable>()
            .OnStream<DraftApplication>()
            .LinksToSpecification("ResumeDraftApplication/draft application resumed", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DraftApplicationStarted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ResumeDraftApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DraftApplicationResumed"),
                ],
            })
            .LinksToSpecification("ResumeDraftApplication/draft application closed dog no longer available", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DraftApplicationStarted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("ResumeDraftApplication"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("DraftApplicationClosedDogNoLongerAvailable"),
                ],
            });

        // From chapter 'ResumingADraftApplication', actor 'Member'.
        // ⚠ inferred: decides against DraftApplication — its examples give DraftApplication events before it appends; 'DraftApplication' is the subject 3 of its 4 events share.
        model.Command<EditApplicationDetails>()
            // The import took the screen before the closed event as this command's trigger. That screen is Resume's
            // outcome for a dog no longer listed; a draft's details are edited from the draft itself.
            .TriggeredBy("Draft Applications", TriggerKind.Http)
            .Emits<ApplicationDetailsEdited>()
            .OnStream<DraftApplication>()
            .LinksToSpecification("EditApplicationDetails/application details edited", new SpecificationBody
            {
                GivenEvents =
                [
                    new GivenEventDescriptor("DraftApplicationStarted"),
                ],
                Act = SpecificationActDescriptor.MessageReceived("EditApplicationDetails"),
                Outcomes =
                [
                    SpecificationOutcomeDescriptor.EventEmitted("ApplicationDetailsEdited"),
                ],
            });

        // The fields the board declares, so the model carries them before the code does (jasperfx#1299).
        // Once a type has members, what the code says wins; a field declared here that the code lacks is a hotspot.
        model.Shape<DraftApplication>()
            .Field("Id").OfType<DraftApplicationId>().Identity();

        model.Shape<ResumeDraftApplication>()
            .Field("Id").OfType<DraftApplicationId>().Identity();

        model.Shape<EditApplicationDetails>()
            .Field("Id").OfType<DraftApplicationId>().Identity();

        model.Shape<DraftApplicationStarted>()
            .Field("WasExisting").OfType<bool>();

        model.Shape<DraftApplicationResumed>()
            .Field("Status").OfType<DraftApplicationStatus>();

        model.Shape<DraftApplicationClosedDogNoLongerAvailable>()
            .Field("Status").OfType<DraftApplicationStatus>();

        // One row per draft, keyed by the draft's identity; the board's applicationId is the draft's.
        model.Shape<DraftApplications>()
            .Field("Id").OfType<DraftApplicationId>().Identity()
            .Field("MaxDraftApplications").OfType<int>()
            .Field("ApplicationId").OfType<DraftApplicationId>()
            .Field("DogName").OfType<string>()
            .Field("LastEditedAt").OfType<DateTimeOffset>();
    }
}
