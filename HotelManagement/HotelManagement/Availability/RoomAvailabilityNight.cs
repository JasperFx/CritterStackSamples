using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using Marten;
using Marten.Events.Projections;
using Weasel.Postgresql;
using Weasel.Postgresql.Tables;

namespace HotelManagement.Availability;

// Jeremy, round 2: the tutorial's alternative to RoomAvailability, a flat table with one row per room per night
// (Howard's own grain). The app doesn't query it. The trade-off it shows: a plain indexed SQL table and a
// "count the free rows" query, against ~180 rows per room written on every roll. An EventProjection rather than a
// FlatTableProjection, because each event covers a range of nights, not one row
public partial class RoomAvailabilityNightsProjection : EventProjection
{
    private readonly HotelSettings _hotel;
    private readonly string _table;

    public RoomAvailabilityNightsProjection(HotelSettings hotel, string schema)
    {
        _hotel = hotel;
        var table = new Table(new PostgresqlObjectName(schema, "room_availability_nights", SchemaUtils.IdentifierUsage.General));
        table.AddColumn<int>("room_number").AsPrimaryKey();
        table.AddColumn<DateOnly>("night").AsPrimaryKey();
        table.AddColumn<string>("room_type").NotNull();
        table.AddColumn<int>("capacity").NotNull();
        table.AddColumn<decimal>("nightly_rate").NotNull();
        table.AddColumn<bool>("is_available").NotNull();
        table.Indexes.Add(new IndexDefinition("idx_room_availability_nights_night") { Columns = ["night", "is_available"] });
        SchemaObjects.Add(table);
        Options.DeleteDataInTableOnTeardown(table.Identifier.QualifiedName);
        _table = table.Identifier.QualifiedName;
    }

    // A roll seeds [fromNight, throughNight] and drops the room's nights before fromNight
    public void Project(AvailabilityRolled e, IDocumentOperations ops)
    {
        ops.QueueSqlCommand($"delete from {_table} where room_number = ? and night < ?", e.RoomNumber.Value, e.FromNight);
        for (var night = e.FromNight; night <= e.ThroughNight; night = night.AddDays(1))
        {
            ops.QueueSqlCommand(
                $"insert into {_table} (room_number, night, room_type, capacity, nightly_rate, is_available) values (?, ?, ?, ?, ?, true) " +
                "on conflict (room_number, night) do update set room_type = excluded.room_type, capacity = excluded.capacity, " +
                "nightly_rate = excluded.nightly_rate",
                e.RoomNumber.Value, night, e.RoomType, e.Capacity, e.NightlyRate);
        }
    }

    public void Project(RoomBooked e, IDocumentOperations ops) => SetNights(ops, e.RoomNumber, e.CheckIn, e.CheckOut, false);

    public void Project(CheckedOut e, IDocumentOperations ops)
    {
        var freedFrom = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(e.CheckedOutAt, _hotel.Zone).DateTime);
        if (freedFrom < e.CheckOut) SetNights(ops, e.RoomNumber, freedFrom, e.CheckOut, true);
    }

    private void SetNights(IDocumentOperations ops, RoomNumber room, DateOnly from, DateOnly until, bool available)
        => ops.QueueSqlCommand($"update {_table} set is_available = ? where room_number = ? and night >= ? and night < ?",
            available, room.Value, from, until);
}
