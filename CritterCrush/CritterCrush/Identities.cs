// Imported from an event model by `bobcat import-event-model --strong-typed-ids`.
//
// One identity type per aggregate, wrapping the identity its stream would otherwise have.
// Nothing regenerates this file, so your edits are safe.

#nullable enable

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CritterCrush;

/// <summary>The identity of VolunteerApplication, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(VolunteerApplicationId.Converter))]
public readonly record struct VolunteerApplicationId(Guid Value) : IParsable<VolunteerApplicationId>
{
    public override string ToString() => Value.ToString();

    public static VolunteerApplicationId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out VolunteerApplicationId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new VolunteerApplicationId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<VolunteerApplicationId>
    {
        public override VolunteerApplicationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, VolunteerApplicationId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of HomeCheck, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(HomeCheckId.Converter))]
public readonly record struct HomeCheckId(Guid Value) : IParsable<HomeCheckId>
{
    public override string ToString() => Value.ToString();

    public static HomeCheckId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out HomeCheckId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new HomeCheckId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<HomeCheckId>
    {
        public override HomeCheckId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, HomeCheckId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of Appointment, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(AppointmentId.Converter))]
public readonly record struct AppointmentId(Guid Value) : IParsable<AppointmentId>
{
    public override string ToString() => Value.ToString();

    public static AppointmentId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out AppointmentId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new AppointmentId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<AppointmentId>
    {
        public override AppointmentId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, AppointmentId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of Surrender, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(SurrenderId.Converter))]
public readonly record struct SurrenderId(Guid Value) : IParsable<SurrenderId>
{
    public override string ToString() => Value.ToString();

    public static SurrenderId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out SurrenderId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new SurrenderId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<SurrenderId>
    {
        public override SurrenderId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, SurrenderId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of FosterApplication, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(FosterApplicationId.Converter))]
public readonly record struct FosterApplicationId(Guid Value) : IParsable<FosterApplicationId>
{
    public override string ToString() => Value.ToString();

    public static FosterApplicationId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out FosterApplicationId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new FosterApplicationId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<FosterApplicationId>
    {
        public override FosterApplicationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, FosterApplicationId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of Shelter, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(ShelterId.Converter))]
public readonly record struct ShelterId(Guid Value) : IParsable<ShelterId>
{
    public override string ToString() => Value.ToString();

    public static ShelterId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out ShelterId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new ShelterId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<ShelterId>
    {
        public override ShelterId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, ShelterId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of DogListing, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(DogListingId.Converter))]
public readonly record struct DogListingId(Guid Value) : IParsable<DogListingId>
{
    public override string ToString() => Value.ToString();

    public static DogListingId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out DogListingId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new DogListingId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<DogListingId>
    {
        public override DogListingId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, DogListingId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of SignUp, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(SignUpId.Converter))]
public readonly record struct SignUpId(Guid Value) : IParsable<SignUpId>
{
    public override string ToString() => Value.ToString();

    public static SignUpId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out SignUpId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new SignUpId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<SignUpId>
    {
        public override SignUpId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, SignUpId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of Application, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(ApplicationId.Converter))]
public readonly record struct ApplicationId(Guid Value) : IParsable<ApplicationId>
{
    public override string ToString() => Value.ToString();

    public static ApplicationId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out ApplicationId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new ApplicationId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<ApplicationId>
    {
        public override ApplicationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, ApplicationId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of DraftApplication, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(DraftApplicationId.Converter))]
public readonly record struct DraftApplicationId(Guid Value) : IParsable<DraftApplicationId>
{
    public override string ToString() => Value.ToString();

    public static DraftApplicationId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out DraftApplicationId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new DraftApplicationId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<DraftApplicationId>
    {
        public override DraftApplicationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, DraftApplicationId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

/// <summary>The identity of Shift, and of everything that addresses its stream.</summary>
[JsonConverter(typeof(ShiftId.Converter))]
public readonly record struct ShiftId(Guid Value) : IParsable<ShiftId>
{
    public override string ToString() => Value.ToString();

    public static ShiftId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s));

    public static bool TryParse(string? s, IFormatProvider? provider, out ShiftId result)
    {
        var parsed = Guid.TryParse(s, out var value);
        result = new ShiftId(value);
        return parsed;
    }

    /// <summary>So the wire carries the value, not an object wrapping it.</summary>
    public sealed class Converter : JsonConverter<ShiftId>
    {
        public override ShiftId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetGuid());

        public override void Write(Utf8JsonWriter writer, ShiftId value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}
