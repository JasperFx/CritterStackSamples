using HotelManagement;
using HotelManagement.Availability;
using HotelManagement.Bookings;
using HotelManagement.Folios;
using HotelManagement.Rooms;
using JasperFx.Events.Projections;
using Marten.Events.Projections;
using HotelManagement.Contracts;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.Core;
using JasperFx.Resources;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.Configuration;
using Wolverine.Configuration.EventModeling.Scaffolding;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Kafka;
using Wolverine.Marten;

// Jeremy, interview round 1: mutable documents (classes, void Apply)
[assembly: ScaffoldDocuments(ScaffoldDocuments.Mutable)]

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWolverineHttp();

// The hotel's fixed configuration: time zone, checkout time, booking window, the grounds rectangle
builder.Services.Configure<HotelSettings>(builder.Configuration.GetSection("Hotel"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<HotelClock>();

// The gateways: a sandbox that approves everything, and an email written to the log
builder.Services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
builder.Services.AddSingleton<IEmailGateway, LoggingEmailGateway>();

builder.Services.AddMarten(opts =>
{
    var connectionString = builder.Configuration.GetConnectionString("postgres")
                           ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");
    opts.Connection(connectionString);
    opts.DatabaseSchemaName = "hotel";

    // Create the hotel_management_dcb database itself if it isn't there yet
    opts.CreateDatabasesForTenants(c =>
        c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
            .ForTenant()
            .CheckAgainstPgDatabase());

    // Every decision is a Dynamic Consistency Boundary, so UseMandatoryStreamTypeDeclaration stays off
    // (marten-advanced-dynamic-consistency-boundary): no stream is started with an aggregate type

    // Jeremy, round 1: correlation and causation ids on every event
    opts.Events.MetadataConfig.CorrelationIdEnabled = true;
    opts.Events.MetadataConfig.CausationIdEnabled = true;

    // The four DCB axes. Jeremy, round 2: strong-typed tags carried as [DcbTag] members, and the
    // booking's id a stream identity (jasperfx#1419), so a booking's events land in one stream per booking
    opts.Events.RegisterTagType<GuestEmail>("guest_email");
    opts.Events.RegisterTagType<RoomNumber>("room_number");
    opts.Events.RegisterTagType<BookingId>("booking_id").AsStreamIdentity();
    opts.Events.RegisterTagType<BookingWeek, string>(x => x.Value, "booking_week");

    var hotel = builder.Configuration.GetSection("Hotel").Get<HotelSettings>() ?? new HotelSettings();

    // Read by an automation in the transaction that appends their events: Inline (the scaffold's advice)
    opts.Projections.Add<BookingWindowProjection>(ProjectionLifecycle.Inline);
    opts.Projections.Add<AvailabilityHorizonProjection>(ProjectionLifecycle.Inline);
    opts.Projections.Add(new GuestRosterProjection(hotel), ProjectionLifecycle.Inline, "GuestRoster");
    opts.Projections.Snapshot<Folio>(SnapshotLifecycle.Inline);

    // Read only by the screens: Async, through the daemon
    // TODO: assumed Async per the scaffold's advice; a screen may briefly lag the write. Inline is the alternative
    opts.Projections.Add<RoomInventoryProjection>(ProjectionLifecycle.Async);
    opts.Projections.Add(new CleaningScheduleProjection(), ProjectionLifecycle.Async, "CleaningSchedule");
    opts.Projections.Add(new RoomAvailabilityProjection(hotel), ProjectionLifecycle.Async);
    opts.Projections.Add<BookingLookupProjection>(ProjectionLifecycle.Async);
    opts.Projections.Add<SalesReportProjection>(ProjectionLifecycle.Async);

    // The tutorial's flat-table alternative to RoomAvailability (Jeremy, round 2)
    opts.Projections.Add(new RoomAvailabilityNightsProjection(hotel, "hotel"), ProjectionLifecycle.Async);

    // "Which rooms are free for these nights" starts from an indexed query on the seeded calendar (#56 topic 4)
    opts.Schema.For<RoomAvailability>()
        .Index(x => x.FirstNight)
        .Index(x => x.LastNight)
        .Index(x => x.Capacity);
})
.UseLightweightSessions()
.ApplyAllDatabaseChangesOnStartup()
.IntegrateWithWolverine(m =>
{
    m.UseWolverineManagedEventSubscriptionDistribution = true;

    // The automations (Availability Maintainer, Check-out Automation, Folio Settler, Folio Mailer) react to events
    // this application appends: forward them to Wolverine after each commit (the scaffold's forward-trigger-event notice)
    m.UseFastEventForwarding = true;
});

builder.Host.UseWolverine(opts =>
{
    opts.Policies.AutoApplyTransactions();

    opts.Durability.InboxStaleTime = 10.Minutes();
    opts.Durability.OutboxStaleTime = 10.Minutes();

    // Jeremy, round 6: every local queue durable. The automations hear the hotel's events and issue commands
    // through local queues, and every one of those messages is AtLeastOnce in the model
    opts.Policies.UseDurableLocalQueues();

    opts.UnknownMessageBehavior = UnknownMessageBehavior.DeadLetterQueue;

    // Kafka carries the two outside feeds in (raw JSON from non-Wolverine producers) and the
    // integration events out (Jeremy, rounds 1 and 7). Listeners and publishing rules follow the slices
    opts.UseKafka(builder.Configuration.GetConnectionString("kafka") ?? "localhost:9092").AutoProvision();

    // The weekly clock (round 5: AtLeastOnce). Inline, so Kafka's offset is committed after the handler
    // and a crash redelivers the tick; a repeated tick changes nothing (round 6: no inbox)
    opts.ListenToKafkaTopic("week-elapsed")
        .ReceiveRawJson<WeekElapsed>()
        .ProcessInline()
        .ExternalSystem("Weekly clock");

    // The guests' phones (round 5: FireAndForget, in order per guest). Buffered, and partitioned by email
    // so one guest's positions are handled one at a time, in the order they arrive
    opts.ListenToKafkaTopic("position-updated")
        .ReceiveRawJson<PositionUpdated>()
        .BufferedInMemory()
        .PartitionProcessingByGroupId(PartitionSlots.Five)
        .ExternalSystem("Guest phones");
    opts.MessagePartitioning.ByMessage<PositionUpdated>(x => x.Email.Value);

    // Jeremy, round 10: the local queue Wolverine routes the handled type to keeps the same per-guest order
    opts.LocalQueue("hotelmanagement.stays.positionupdated").PartitionProcessingByGroupId(PartitionSlots.Five);

    // The integration events (round 7): raw JSON for partner systems, committed with the slice's events
    // through the durable outbox on these routes only, keyed by booking so each booking's facts keep their order
    opts.PublishMessage<GuestRegisteredV1>().ToKafkaTopic("guest-registered")
        .PublishRawJson().UseDurableOutbox().ConfigureSending(IntegrationDelivery.WhenKafkaRefuses);
    opts.PublishMessage<RoomBookedV1>().ToKafkaTopic("room-booked")
        .PublishRawJson().UseDurableOutbox().ConfigureSending(IntegrationDelivery.WhenKafkaRefuses);
    opts.PublishMessage<GuestCheckedInV1>().ToKafkaTopic("guest-checked-in")
        .PublishRawJson().UseDurableOutbox().ConfigureSending(IntegrationDelivery.WhenKafkaRefuses);
    opts.PublishMessage<GuestCheckedOutV1>().ToKafkaTopic("guest-checked-out")
        .PublishRawJson().UseDurableOutbox().ConfigureSending(IntegrationDelivery.WhenKafkaRefuses);
    opts.PublishMessage<FolioSettledV1>().ToKafkaTopic("folio-settled")
        .PublishRawJson().UseDurableOutbox().ConfigureSending(IntegrationDelivery.WhenKafkaRefuses);
    opts.MessagePartitioning.ByMessage<IBookingMessage>(x => x.BookingId.ToString());
});

builder.Services.CritterStackDefaults(x =>
{
    x.Development.GeneratedCodeMode = TypeLoadMode.Dynamic;
    x.Development.ResourceAutoCreate = AutoCreate.CreateOrUpdate;
    x.Production.ResourceAutoCreate = AutoCreate.None;
});

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program { }
