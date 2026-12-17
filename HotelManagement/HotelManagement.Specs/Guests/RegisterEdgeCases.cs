using HotelManagement.Specs.Support;
using JasperFx.Events.Tags;

namespace HotelManagement.Specs.Guests;

// What the model's examples leave out: the consistency boundary, and a registration racing another
[BobcatFeature("Register")]
[BobcatSlice(SliceType = typeof(Register))]
public class register_edge_cases(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Decides on every registration of the email, and nothing else", Rule = "An email address identifies exactly one guest")]
    public async Task decides_on_every_registration_of_the_email_and_nothing_else()
    {
        await WhenPosted(new Register("Ada Lovelace", new GuestEmail("ada@example.com"), "secret"), "/api/guests");

        ThenTheConsistencyBoundaryIs(EventTagQuery.For(new GuestEmail("ada@example.com")).AndEventsOfType<Registered>());
        ThenAConcurrentEventWouldNotConflict(GuestHistory.Left(email: "ada@example.com"));
    }

    // Jeremy, round 7: a lost race is decided again against fresh state, so the loser hears why
    [BobcatSpec(Name = "A registration that loses the race to the same email is refused as already registered", Rule = "An email address identifies exactly one guest")]
    public async Task a_registration_that_loses_the_race_to_the_same_email_is_refused_as_already_registered()
    {
        WhileActing(concurrently: GuestHistory.Registered(email: "ada@example.com", name: "Someone Else"));

        await WhenPosted(new Register("Ada Lovelace", new GuestEmail("ada@example.com"), "secret"), "/api/guests");

        await ThenRefused("guest-already-registered", "A guest cannot be registered more than once", 409);
    }
}
