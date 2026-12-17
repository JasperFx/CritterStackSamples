using HotelManagement.Stays;
using Marten;

namespace HotelManagement.Folios;

// The Folio Settler: a folio at "Checked out" is due for settlement
public static class FolioSettlerHandler
{
    public static Task<Folio?> LoadAsync(CheckedOut checkedOut, IQuerySession session, CancellationToken cancellation)
        => session.LoadAsync<Folio>(checkedOut.BookingId.Value, cancellation);

    public static IEnumerable<SettleFolio> Handle(CheckedOut checkedOut, Folio? folio)
    {
        if (folio?.Status == Folio.CheckedOutStatus) yield return new SettleFolio(checkedOut.BookingId);
    }
}
