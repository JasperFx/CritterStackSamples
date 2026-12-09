using JasperFx;
using HotelManagement.Bookings;
using HotelManagement.Stays;

namespace HotelManagement.Folios;

/// <summary>A booking's account: what the guest is charged, and where settlement stands.</summary>
public class Folio
{
    public const string Booked = "Booked";
    public const string CheckedIn = "Checked in";
    public const string CheckedOut = "Checked out";
    public const string Settled = "Settled";
    public const string SettlementFailed = "Settlement failed";
    public const string Sent = "Sent";

    [Identity] public Guid BookingId { get; set; }
    public string Email { get; set; } = "";
    public string GuestName { get; set; } = "";
    public int RoomNumber { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal NightlyRate { get; set; }
    public int NightsCharged { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal HoldAmount { get; set; }
    public decimal CapturedAmount { get; set; }
    public decimal ChargedAmount { get; set; }
    public string Status { get; set; } = Booked;

    public void Apply(RoomBooked e)
    {
        // TODO: fold RoomBooked into the view
    }

    public void Apply(CheckedIn e)
    {
        // TODO: fold CheckedIn into the view
    }

    public void Apply(CheckedOut e)
    {
        // TODO: fold CheckedOut into the view
    }

    public void Apply(FolioSettled e)
    {
        // TODO: fold FolioSettled into the view
    }

    public void Apply(FolioSettlementFailed e)
    {
        // TODO: fold FolioSettlementFailed into the view
    }

    public void Apply(FolioSent e)
    {
        // TODO: fold FolioSent into the view
    }
}
