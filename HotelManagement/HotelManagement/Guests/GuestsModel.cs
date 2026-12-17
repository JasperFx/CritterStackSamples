using HotelManagement.Contracts;
using HotelManagement.Examples;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Guests;

public class GuestsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Guests");

        model.Command<Register>()
            .Actor("Guest").FromScreen("Registration UI")
            .TriggeredBy("A prospective guest registers", TriggerKind.Human)
            .Decides<RegistrationDecision>().ByTag<GuestEmail>(nameof(Register.Email))
            .Emits<Registered>().TaggedBy<GuestEmail>()
            .Publishes<GuestRegisteredV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .Rule("An email address identifies exactly one guest")
            .Refuses("A guest cannot be registered more than once")
            .WithRegisterExamples();

        model.Shape<Registered>().Field("RegisteredAt").Generated();

        // Jeremy, round 7: integration events are AtLeastOnce, committed with the slice's events
        model.Message<GuestRegisteredV1>().Delivery(DeliveryGuarantee.AtLeastOnce);
    }
}
