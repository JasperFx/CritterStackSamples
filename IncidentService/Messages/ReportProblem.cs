namespace HelpDesk.Messages;

/// <summary>
/// A customer reported a problem through the portal. The one message that crosses between the two
/// services, so both reference this project for it.
/// </summary>
public record ReportProblem(Guid CustomerId, string EmailAddress, string Description);
