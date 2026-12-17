using HotelManagement.Bookings;
using HotelManagement.Contracts;
using HotelManagement.Examples;
using HotelManagement.Stays;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Folios;

public class FoliosModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Folios");

        // Jeremy, round 2: a booking's events land in its own stream (BookingId is a stream identity),
        // so the folio is a single-stream view of that stream
        model.View<Folio>()
            .AsSingleStream()
            .From<RoomBooked>()
            .From<CheckedIn>()
            .From<CheckedOut>()
            .From<FolioSettled>()
            .From<FolioSettlementFailed>()
            .From<FolioSent>()
            .WithFolioExamples();

        model.Shape<Folio>()
            .Field("Status").AccumulatedFrom<RoomBooked>().AccumulatedFrom<CheckedIn>().AccumulatedFrom<CheckedOut>()
                .AccumulatedFrom<FolioSettled>().AccumulatedFrom<FolioSettlementFailed>().AccumulatedFrom<FolioSent>();

        model.Query<Folio>("GET /api/folios/{bookingId}")
            .TriggeredBy("Staff or the guest look at a folio", TriggerKind.Http);

        // Jeremy, round 3: a gateway error retries (the bookingId is the gateway's idempotency key);
        // only a decline records Folio Settlement Failed
        model.Automation("FolioSettler")
            .On<CheckedOut>()
            .Reads<Folio>()
            .Command<SettleFolio>()
            .Decides<SettlementDecision>().ByTag<BookingId>(nameof(SettleFolio.BookingId))
            .Emits<FolioSettled>().TaggedBy<BookingId>()
            .Emits<FolioSettlementFailed>().TaggedBy<BookingId>()
            .Publishes<FolioSettledV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .ExternalSystem("Payment gateway", ExternalSystemDirection.Outbound)
            .Rule("Only a checked-out booking is settled")
            .Rule("A folio is settled once: settled or failed, it is left alone")
            .Rule("Nights charged run from check-in to the checkout day, at least 1 and at most the nights booked")
            .Rule("Capture the smaller of hold and charges, then charge any remainder")
            .Rule("A decline records the failure with what was captured before it")
            .Refuses("This booking has not been checked out")
            .WithSettleFolioExamples();

        model.Shape<FolioSettled>()
            .Field("ReleasedAmount").AccumulatedFrom<SettlementDecision>()
            .Field("SettledAt").Generated();
        model.Shape<FolioSettlementFailed>()
            .Field("Reason").Generated().Describe("The payment gateway's decline reason")
            .Field("FailedAt").Generated();

        // Jeremy, round 4: an email the gateway doesn't accept is tried again 15 minutes later (MailFolio)
        model.Automation("FolioMailer")
            .On<FolioSettled>()
            .Reads<Folio>()
            .Command<RecordFolioSent>()
            .Decides<FolioSentDecision>().ByTag<BookingId>(nameof(RecordFolioSent.BookingId))
            .Emits<FolioSent>().TaggedBy<BookingId>()
            .Publishes<MailFolio>()
            .ExternalSystem("Email gateway", ExternalSystemDirection.Outbound)
            .Rule("Only a settled folio is sent")
            .Rule("A folio is recorded as sent once")
            .Rule("Sent is recorded only once the email gateway accepts the message")
            .Refuses("This folio has not been settled")
            .WithRecordFolioSentExamples();

        model.Shape<FolioSent>().Field("SentAt").Generated();

        model.View<SalesReport>()
            .From<FolioSettled>()
            .Rule("Only settled folios count")
            .Rule("The average is total revenue over settled folios, rounded to the cent")
            .WithSalesReportExamples();

        model.Shape<SalesReport>()
            .Field("TotalRevenue").AccumulatedFrom<FolioSettled>()
            .Field("TransactionCount").AccumulatedFrom<FolioSettled>()
            .Field("AverageBookingValue").AccumulatedFrom<FolioSettled>();

        model.Query<SalesReport>("GET /api/sales-report")
            .Actor("Manager").FromScreen("Sales Report UI")
            .TriggeredBy("The manager looks at the sales report", TriggerKind.Human);

        // Jeremy, rounds 5 and 6: all AtLeastOnce; the gateways de-duplicate on the bookingId
        model.Message<CheckedOut>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<SettleFolio>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<FolioSettled>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<MailFolio>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<RecordFolioSent>().Delivery(DeliveryGuarantee.AtLeastOnce);

        // Jeremy, round 7
        model.Message<FolioSettledV1>().Delivery(DeliveryGuarantee.AtLeastOnce).OrderedBy(x => x.BookingId);
    }
}
