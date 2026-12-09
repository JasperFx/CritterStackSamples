using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx;
using JasperFx.Events;
using Marten.Events.Projections;
using Wolverine.Http;
using Wolverine.Persistence;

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
}

#region sample_hotel_folio_projection

/// <summary>
/// One folio per booking, grouped by the BookingId tag: every event the folio folds carries it, through the tag rules
/// in Program.cs. A folio opens with Room Booked; an event for a booking with no folio is ignored.
/// </summary>
public class FolioProjection : MultiStreamProjection<Folio, Guid>
{
    public FolioProjection() => IdentityFromTag<BookingId>();

    public override Folio? Evolve(Folio? folio, Guid id, IEvent e)
    {
        if (e.Data is RoomBooked booked)
        {
            return new Folio
            {
                BookingId = booked.BookingId,
                Email = booked.Email,
                RoomNumber = booked.RoomNumber,
                CheckIn = booked.CheckIn,
                CheckOut = booked.CheckOut,
                NightlyRate = booked.NightlyRate,
                NightsCharged = HotelPolicy.NightsBetween(booked.CheckIn, booked.CheckOut),
                TotalCharges = booked.TotalCost,
                HoldAmount = booked.HoldAmount,
                Status = Folio.Booked
            };
        }

        if (folio is null) return null;

        switch (e.Data)
        {
            case CheckedIn checkedIn:
                folio.GuestName = checkedIn.GuestName;
                folio.Status = Folio.CheckedIn;
                break;

            // Due for settlement
            case CheckedOut:
                folio.Status = Folio.CheckedOut;
                break;

            // The settled charges replace the booked ones: an early checkout charges fewer nights
            case FolioSettled settled:
                folio.NightsCharged = settled.NightsCharged;
                folio.TotalCharges = settled.TotalCharges;
                folio.CapturedAmount = settled.CapturedAmount;
                folio.ChargedAmount = settled.ChargedAmount;
                folio.Status = Folio.Settled;
                break;

            case FolioSettlementFailed failed:
                folio.CapturedAmount = failed.CapturedAmount;
                folio.Status = Folio.SettlementFailed;
                break;

            case FolioSent:
                folio.Status = Folio.Sent;
                break;
        }

        return folio;
    }
}

#endregion

public static class FolioEndpoint
{
    [WolverineGet("/api/folios/{bookingId}")]
    public static Folio Get([Entity("bookingId")] Folio folio) => folio;
}
