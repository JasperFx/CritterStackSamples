using Bobcat.Engine;

namespace HotelManagement.Specs.Support;

/// <summary>
/// The application's TimeProvider during the specifications: whatever clock the running specification froze with
/// <see cref="HotelSpec.GivenToday"/> or <see cref="HotelSpec.GivenNow"/>.
/// </summary>
/// <remarks>
/// Bobcat's own <c>services.ShareClock()</c> registers a TimeProvider over the ambient <see cref="BobcatClock"/>, an
/// AsyncLocal. Neither Alba's TestServer nor Wolverine's local queues run a handler on the specification's execution
/// context, so a handler reading that provider sees the real time. The specifications run one at a time, so this
/// provider holds the running specification's clock in a plain field instead, set by HotelSpec's clock steps.
/// </remarks>
public class SpecClock : TimeProvider
{
    private TimeProvider _current = System;

    public void Follow(TimeProvider clock) => _current = clock;

    public override DateTimeOffset GetUtcNow() => _current.GetUtcNow();

    public override TimeZoneInfo LocalTimeZone => _current.LocalTimeZone;
}
