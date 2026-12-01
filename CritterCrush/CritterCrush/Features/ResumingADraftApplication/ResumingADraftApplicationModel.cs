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
        model.ForAggregate<DraftApplication>().IdentifiedBy<DraftApplicationId>().Inferred();

        // From chapter 'ResumingADraftApplication', actor 'Member'.
        // ⚠ slice 'DraftApplications': the view consumes no event — no event precedes 'DraftApplications' in any chapter.
        model.View<DraftApplications>()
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
            .TriggeredBy("Start Draft Application", TriggerKind.Human)
            .StartsStream<DraftApplication>().Inferred()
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
            .TriggeredBy("Dog No Longer Available", TriggerKind.Human)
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
            .Field("Status").OfType<string>();

        model.Shape<DraftApplicationClosedDogNoLongerAvailable>()
            .Field("Status").OfType<string>();

        model.Shape<DraftApplications>()
            .Field("Id").OfType<Guid>().Identity()
            .Field("MaxDraftApplications").OfType<int>()
            .Field("ApplicationId").OfType<Guid>()
            .Field("DogName").OfType<string>()
            .Field("LastEditedAt").OfType<DateTimeOffset>();
    }
}
