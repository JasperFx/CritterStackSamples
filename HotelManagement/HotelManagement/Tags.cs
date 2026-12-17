using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HotelManagement;

// The four axes Howard's model decides on, as strong-typed DCB tags (Jeremy, round 2). Each serializes as
// its bare value, so commands, events and documents read as plain JSON

[JsonConverter(typeof(GuestEmailJsonConverter))]
public readonly record struct GuestEmail(string Value) : IParsable<GuestEmail>
{
    public override string ToString() => Value;
    public static GuestEmail Parse(string s, IFormatProvider? provider) => new(s);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out GuestEmail result)
    {
        result = new GuestEmail(s ?? "");
        return s is not null;
    }
}

[JsonConverter(typeof(RoomNumberJsonConverter))]
public readonly record struct RoomNumber(int Value) : IParsable<RoomNumber>
{
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    public static RoomNumber Parse(string s, IFormatProvider? provider) => new(int.Parse(s, CultureInfo.InvariantCulture));
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RoomNumber result)
    {
        var ok = int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value);
        result = new RoomNumber(value);
        return ok;
    }
}

[JsonConverter(typeof(BookingIdJsonConverter))]
public readonly record struct BookingId(Guid Value) : IParsable<BookingId>
{
    public static BookingId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
    public static BookingId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out BookingId result)
    {
        var ok = Guid.TryParse(s, out var value);
        result = new BookingId(value);
        return ok;
    }
}

// weekOf: the Monday of an ISO week. A DCB tag holds a string, Guid, int, long or short (Marten's tag tables), so the
// week is kept as its ISO date text
[JsonConverter(typeof(BookingWeekJsonConverter))]
public readonly record struct BookingWeek(string Value) : IParsable<BookingWeek>
{
    public BookingWeek(DateOnly monday) : this(monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) { }

    public DateOnly Monday => DateOnly.ParseExact(Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    public override string ToString() => Value;
    public static BookingWeek Parse(string s, IFormatProvider? provider) => new(DateOnly.Parse(s, CultureInfo.InvariantCulture));
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out BookingWeek result)
    {
        var ok = DateOnly.TryParse(s, CultureInfo.InvariantCulture, out var value);
        result = ok ? new BookingWeek(value) : default;
        return ok;
    }
}

public class GuestEmailJsonConverter : JsonConverter<GuestEmail>
{
    public override GuestEmail Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => new(reader.GetString() ?? "");
    public override void Write(Utf8JsonWriter writer, GuestEmail value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.Value);
}

public class RoomNumberJsonConverter : JsonConverter<RoomNumber>
{
    public override RoomNumber Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => new(reader.GetInt32());
    public override void Write(Utf8JsonWriter writer, RoomNumber value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value.Value);
}

public class BookingIdJsonConverter : JsonConverter<BookingId>
{
    public override BookingId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => new(reader.GetGuid());
    public override void Write(Utf8JsonWriter writer, BookingId value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.Value);
}

public class BookingWeekJsonConverter : JsonConverter<BookingWeek>
{
    public override BookingWeek Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => new(reader.GetString()!);
    public override void Write(Utf8JsonWriter writer, BookingWeek value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
