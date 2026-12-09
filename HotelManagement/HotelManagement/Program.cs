using HotelManagement;
using HotelManagement.Availability;
using HotelManagement.Bookings;
using HotelManagement.Folios;
using HotelManagement.Guests;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx;
using JasperFx.Events;
using JasperFx.Events.Projections;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "hotel";

        // Create the hotel_management database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        #region sample_hotel_tag_registration

        // The four consistency axes of the model. An event carrying a tag of an unregistered type throws when it is
        // appended. The default TagTables storage gives each its own table (mt_event_tag_email, ...)
        opts.Events.RegisterTagType<GuestEmail>("email");
        opts.Events.RegisterTagType<RoomNumber>("room");
        opts.Events.RegisterTagType<BookingId>("booking");
        opts.Events.RegisterTagType<BookingWeek>("week");

        #endregion

        #region sample_hotel_tag_rules

        // The events keep plain values, and these rules say which of them are tags. A rule can't be forgotten at a
        // call site, and a forgotten tag would silently drop an event out of every boundary that should see it. The
        // typed form names the tag type, so describe-event-model can report it
        opts.Events.TagWith<Registered, GuestEmail>(e => new GuestEmail(e.Email));

        opts.Events.TagWith<RoomAdded, RoomNumber>(e => new RoomNumber(e.RoomNumber));
        opts.Events.TagWith<AvailabilityRolled, RoomNumber>(e => new RoomNumber(e.RoomNumber));
        opts.Events.TagWith<RoomReadied, RoomNumber>(e => new RoomNumber(e.RoomNumber));

        opts.Events.TagWith<BookingWindowExtended, BookingWeek>(e => BookingWeek.Of(e.WeekOf));

        opts.Events.TagWith<RoomBooked, BookingId>(e => new BookingId(e.BookingId));
        opts.Events.TagWith<RoomBooked, RoomNumber>(e => new RoomNumber(e.RoomNumber));

        opts.Events.TagWith<CheckedIn, BookingId>(e => new BookingId(e.BookingId));
        opts.Events.TagWith<CheckedIn, GuestEmail>(e => new GuestEmail(e.Email));

        opts.Events.TagWith<GuestLeftHotel, GuestEmail>(e => new GuestEmail(e.Email));
        opts.Events.TagWith<GuestArrivedAtHotel, GuestEmail>(e => new GuestEmail(e.Email));

        opts.Events.TagWith<CheckedOut, BookingId>(e => new BookingId(e.BookingId));
        opts.Events.TagWith<CheckedOut, RoomNumber>(e => new RoomNumber(e.RoomNumber));
        opts.Events.TagWith<CheckedOut, GuestEmail>(e => new GuestEmail(e.Email));

        opts.Events.TagWith<FolioSettled, BookingId>(e => new BookingId(e.BookingId));
        opts.Events.TagWith<FolioSettlementFailed, BookingId>(e => new BookingId(e.BookingId));
        opts.Events.TagWith<FolioSent, BookingId>(e => new BookingId(e.BookingId));

        #endregion

        #region sample_hotel_projections

        // Every read model is Inline: updated in the same transaction as the events, so an automation that hears about
        // an event through event forwarding reads a todo list that already includes it
        opts.Projections.Add<RoomInventoryProjection>(ProjectionLifecycle.Inline);
        opts.Projections.Add<BookingWindowProjection>(ProjectionLifecycle.Inline);
        opts.Projections.Add<AvailabilityHorizonProjection>(ProjectionLifecycle.Inline);
        opts.Projections.Add<BookingLookupProjection>(ProjectionLifecycle.Inline);
        opts.Projections.Add<FolioProjection>(ProjectionLifecycle.Inline);
        opts.Projections.Add<SalesReportProjection>(ProjectionLifecycle.Inline);

        // The three read models whose events name a range or a group rather than one row (nights, a room's jobs, a
        // guest's bookings) are projections that work a batch of events at a time
        opts.Projections.Add(new RoomAvailabilityProjection(), ProjectionLifecycle.Inline, "RoomAvailability");
        opts.Projections.Add(new CleaningScheduleProjection(), ProjectionLifecycle.Inline, "CleaningSchedule");
        opts.Projections.Add(new GuestRosterProjection(), ProjectionLifecycle.Inline, "GuestRoster");
        opts.Schema.For<RoomAvailability>();
        opts.Schema.For<CleaningSchedule>();
        opts.Schema.For<GuestRoster>();

        #endregion
    })
    .UseLightweightSessions()

    // The transactional outbox and Marten's middleware for handlers and endpoints. Fast event forwarding publishes
    // the events a Wolverine handler appends to Wolverine once they commit: that is how the four automations hear
    // about the events their todo lists change on
    .IntegrateWithWolverine(m => m.UseFastEventForwarding = true)

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

// "Today" and "now" come from here, so a specification can freeze the clock
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
builder.Services.AddSingleton<IEmailGateway, LoggingEmailGateway>();

builder.Host.UseWolverine(opts =>
{
    // The Event Model's name: the hand-declared definitions and the specifications join the model by it
    opts.ServiceName = "HotelManagement";

    opts.Policies.AutoApplyTransactions();

    #region sample_hotel_error_policies

    // A decision whose consistency boundary moved between its read and its write: read it again and decide again.
    // An HTTP endpoint answers 409 Conflict instead. A RefusalException gets no policy: Wolverine doesn't retry
    // unless told to, and the refused message lands in the dead letter queue where somebody can read why
    opts.OnException<DcbConcurrencyException>().RetryTimes(3);

    #endregion
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

// Exposed as partial so Alba can bootstrap the host in the specification project
public partial class Program;
