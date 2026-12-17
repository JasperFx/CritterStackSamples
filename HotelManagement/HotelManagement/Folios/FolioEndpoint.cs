using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Folios;

public static class FolioEndpoint
{
    [WolverineGet("/api/folios/{bookingId}")]
    public static StreamOne<Folio> Get(Guid bookingId, IQuerySession session)
        => new(session.Query<Folio>().Where(x => x.Id == bookingId));
}
