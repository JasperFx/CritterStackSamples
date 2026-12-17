using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// The phones are not Wolverine applications: what they send is raw JSON (Jeremy, round 1). This is the contract
[BobcatFeature("HotelProximityTranslator contract")]
[BobcatSlice(SliceName = "HotelProximityTranslator")]
public class hotel_proximity_translator_contract(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A phone's position arrives as raw JSON on position-updated")]
    public async Task a_phone_s_position_arrives_as_raw_json_on_position_updated()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"));

        await WhenReceivedRaw("kafka://topic/position-updated",
            """{ "email": "ada@example.com", "latitude": 47.6300, "longitude": -122.3400, "timestamp": "2026-09-11T14:30:00Z" }""");

        ThenEvents(Specify<GuestLeftHotel>()
            .With(x => x.Email, new GuestEmail("ada@example.com"))
            .With(x => x.DepartedAt, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));
    }
}
