using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Guests;

// Howard Dierking's examples for 'register' (domain-source/slices/register.md), one specification each
[BobcatFeature("Register")]
[BobcatSlice(SliceType = typeof(Register))]
public class register_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Registers a new guest and records their name and email")]
    public async Task registers_a_new_guest_and_records_their_name_and_email()
    {
        await WhenPosted(Specify<Register>()
                    .With(x => x.Name, "Ada Lovelace")
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/guests");

        ThenEvents(Specify<Registered>()
                    .With(x => x.Name, "Ada Lovelace")
                    .With(x => x.Email, new GuestEmail("ada@example.com")));
        ThenMessageSent<GuestRegisteredV1>();
    }

    [BobcatSpec(Name = "Rejects a registration whose email is already registered", Rule = "An email address identifies exactly one guest")]
    public async Task rejects_a_registration_whose_email_is_already_registered()
    {
        await GivenHistory(GuestHistory.Registered(email: "ada@example.com"));

        await WhenPosted(Specify<Register>()
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/guests");

        await ThenRefused("guest-already-registered", "A guest cannot be registered more than once", 409);
    }
}
