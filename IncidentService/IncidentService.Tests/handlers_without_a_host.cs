using JasperFx.Core;
using Wolverine;

namespace IncidentService.Tests;

// No host, no database, no fixture. Each of these runs in about a millisecond
public class handlers_without_a_host
{
    private static readonly Guid Agent = Guid.NewGuid();

    #region sample_pure_function_tests

    [Fact]
    public void a_closed_incident_cannot_be_categorised()
    {
        var incident = new Incident { Status = IncidentStatus.Closed };

        var problems = CategoriseIncidentEndpoint.Validate(incident);

        problems.Status.ShouldBe(400);
        problems.Detail.ShouldBe("Incident is already closed");
    }

    [Fact]
    public void closing_an_incident_tells_the_customer_now_and_archives_it_in_three_days()
    {
        var incident = new Incident { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid() };

        var (_, events, messages) = CloseIncidentEndpoint.Post(new CloseIncident(Agent, 1), incident);

        events.ShouldHaveSingleItem().ShouldBe(new IncidentClosed(Agent));

        messages.ShouldHaveMessageOfType<NotifyCustomer>()
            .CustomerId.ShouldBe(incident.CustomerId);

        // The second argument sees the delivery options the message was returned with
        messages.ShouldHaveMessageOfType<ArchiveIncident>(delivery => delivery!.ScheduleDelay.ShouldBe(3.Days()))
            .IncidentId.ShouldBe(incident.Id);
    }

    [Fact]
    public void closing_a_closed_incident_does_nothing()
    {
        var incident = new Incident { Id = Guid.NewGuid(), Status = IncidentStatus.Closed };

        var (_, events, messages) = CloseIncidentEndpoint.Post(new CloseIncident(Agent, 2), incident);

        events.ShouldBeEmpty();
        messages.ShouldBeEmpty();
    }

    #endregion

    [Fact]
    public async Task an_email_the_provider_took_is_not_sent_again()
    {
        var gateway = new RecordingEmailGateway();
        var context = new TestMessageContext();
        var command = new NotifyCustomer(Guid.NewGuid(), Guid.NewGuid(), "Your incident has been closed");

        await NotifyCustomerHandler.Handle(command, gateway, context, CancellationToken.None);

        gateway.Sent.ShouldHaveSingleItem().ShouldBe((command.CustomerId, command.Text));
        context.AllOutgoing.ShouldBeEmpty();
    }

    #region sample_test_message_context

    [Fact]
    public async Task an_email_the_provider_refused_is_tried_again_in_an_hour()
    {
        var gateway = new RecordingEmailGateway { Refuse = true };

        // Wolverine's own test double for IMessageBus and IMessageContext
        var context = new TestMessageContext();
        var command = new NotifyCustomer(Guid.NewGuid(), Guid.NewGuid(), "Your incident has been closed");

        await NotifyCustomerHandler.Handle(command, gateway, context, CancellationToken.None);

        context.ScheduledMessages()
            .ShouldHaveEnvelopeForMessageType<NotifyCustomer>()
            .ScheduleDelay.ShouldBe(1.Hours());
    }

    #endregion
}
