using JasperFx.Events.EventModeling;

namespace HotelManagement.Guests;

/// <summary>
/// Howard Dierking's hotel Event Model (blueprint_dsl_dcb), declared by hand: `critterstack import-event-model`
/// reads emlang, EM Spec, dcb.events and ESDM, not the mermaid <c>eventModel</c> format the model is written in.
/// Every command reads by tag and declares no aggregate: the consistency boundary is the reads.
/// </summary>
public class GuestsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Guests");

        model.Command<Register>()
            .TriggeredBy("A prospective guest signs up", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Registration UI")
            .Describe("A prospective guest adds themselves as a user. An email identifies exactly one guest.")
            .Decides<RegistrationDecision>().ByTag<GuestEmail>(nameof(Register.Email))
            .Emits<Registered>().TaggedBy<GuestEmail>()
            .Refuses("A guest cannot be registered more than once");
    }
}
