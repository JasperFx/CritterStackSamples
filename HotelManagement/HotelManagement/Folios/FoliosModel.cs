using JasperFx.Events.EventModeling;
using HotelManagement.Bookings;
using HotelManagement.Stays;

namespace HotelManagement.Folios;

public class FoliosModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Folios");

        model.View<Folio>()
            .From<RoomBooked>()
            .From<CheckedIn>()
            .From<CheckedOut>()
            .From<FolioSettled>()
            .From<FolioSettlementFailed>()
            .From<FolioSent>()
            .Describe("A booking's account, and the todo list of the Folio Settler and the Folio Mailer.");

        // The automation hears Checked Out through event forwarding and looks at that folio on its todo list; the
        // look (ReviewFolioForSettlement) issues Settle Folio for a folio at Checked out
        model.Automation("Folio Settler")
            .On<CheckedOut>()
            .Reads<Folio>()
            .Publishes<ReviewFolioForSettlement>()
            .Describe("After a checkout, looks at the booking's folio and settles it if it is at Checked out.");

        model.Command<SettleFolio>()
            .TriggeredBy("The Folio Settler", TriggerKind.MessageHandler)
            .Decides<SettlementDecision>().ByTag<BookingId>(nameof(SettleFolio.BookingId))
            .Emits<FolioSettled>().TaggedBy<BookingId>()
            .Emits<FolioSettlementFailed>().TaggedBy<BookingId>()
            .ExternalSystem("Payment Gateway", ExternalSystemDirection.Outbound)
            .Refuses("This booking has not been checked out");

        // Likewise: Folio Settled is forwarded, and the look (ReviewFolioForMailing) emails a folio at Settled and
        // issues Record Folio Sent once the email gateway accepts it
        model.Automation("Folio Mailer")
            .On<FolioSettled>()
            .Reads<Folio>()
            .ExternalSystem("Email Gateway", ExternalSystemDirection.Outbound)
            .Publishes<ReviewFolioForMailing>()
            .Describe("Emails each settled folio to the guest, then records that it was sent.");

        model.Command<RecordFolioSent>()
            .TriggeredBy("The Folio Mailer", TriggerKind.MessageHandler)
            .Decides<FolioSentDecision>().ByTag<BookingId>(nameof(RecordFolioSent.BookingId))
            .Emits<FolioSent>().TaggedBy<BookingId>()
            .Refuses("This folio has not been settled");

        model.View<SalesReport>()
            .From<FolioSettled>()
            .Describe("Revenue from settled folios only.");

        model.Query<SalesReport>("GET /api/sales-report")
            .TriggeredBy("The Manager opens the Sales Report", TriggerKind.Http)
            .Actor("Manager")
            .FromScreen("Sales Report UI");
    }
}
