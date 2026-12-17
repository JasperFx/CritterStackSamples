using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Bookings;

[BobcatFeature("VoidCardHold")]
[BobcatSlice(SliceType = typeof(VoidCardHold))]
public class void_card_hold_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Releases the hold of a booking that lost the race for its room")]
    public async Task releases_the_hold_of_a_booking_that_lost_the_race_for_its_room()
    {
        await WhenReceived(new VoidCardHold("auth-009"));

        ThenTheActSucceeded();
        ThenThePaymentGatewayIsAsked("VoidHold auth-009");
        ThenNoEvents();
    }
}
