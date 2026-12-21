using HelpDesk.Messages;
using Wolverine.Marten;

namespace IncidentService;

#region sample_report_problem_handler

public static class ReportProblemHandler
{
    // Nobody at the help desk logged this one. It came from the portal
    public static readonly Guid Portal = new("7f3c2d9e-58a1-4c5b-9e0f-2b6a4d1c8e37");

    // Arrives from the "problems" RabbitMQ queue. The same event the HTTP endpoint appends,
    // so everything downstream treats the incident the same way
    public static IStartStream Handle(ReportProblem message)
    {
        var contact = new Contact(ContactChannel.Email, EmailAddress: message.EmailAddress);

        return MartenOps.StartStream<Incident>(
            new IncidentLogged(message.CustomerId, contact, message.Description, Portal));
    }
}

#endregion
