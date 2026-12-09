namespace HotelManagement.Specs.Guests;

// slice: register. A prospective guest signs up. An email identifies exactly one guest
[BobcatFeature("Register")]
[BobcatSlice(SliceType = typeof(Register))]
public class guest_registration(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task registers_a_new_guest_and_records_their_name_and_email()
    {
        await WhenPosted(new Register("Ada Lovelace", "ada@example.com", "correct horse battery staple"));

        // registeredAt is assigned by the system, so the example's value is not compared. The password is a
        // credential, not domain state: Registered has no member for it
        ThenEvents(Specify<Registered>()
            .With(x => x.Name, "Ada Lovelace")
            .With(x => x.Email, "ada@example.com")
            .Tagged(new GuestEmail("ada@example.com")));
    }

    [Fact]
    public async Task rejects_a_registration_whose_email_is_already_registered()
    {
        await GivenEvents(TheHotel, Specify<Registered>().With(x => x.Email, "ada@example.com"));

        await WhenPosted(Specify<Register>().With(x => x.Email, "ada@example.com"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "A guest cannot be registered more than once"));
        ThenNoEvents();
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_boundary_is_every_registration_for_the_email()
    {
        await WhenPosted(new Register("Ada Lovelace", "ada@example.com", "secret"));

        ThenTheConsistencyBoundaryIs(EventTagQuery.For(new GuestEmail("ada@example.com")).AndEventsOfType<Registered>());
        ThenAConcurrentEventWouldConflict(Tagged(new Registered("ada@example.com", "Somebody Else", DateTimeOffset.UtcNow), new GuestEmail("ada@example.com")));
        ThenAConcurrentEventWouldNotConflict(Tagged(new Registered("grace@example.com", "Grace Hopper", DateTimeOffset.UtcNow), new GuestEmail("grace@example.com")));
    }

    [Fact]
    public async Task a_registration_racing_another_for_the_same_email_is_a_409()
    {
        WhileActing(concurrently: new Registered("ada@example.com", "Somebody Else", DateTimeOffset.UtcNow));

        await WhenPosted(new Register("Ada Lovelace", "ada@example.com", "secret"));

        ThenResponseIs(409);
        ThenNoEvents();
    }
}
