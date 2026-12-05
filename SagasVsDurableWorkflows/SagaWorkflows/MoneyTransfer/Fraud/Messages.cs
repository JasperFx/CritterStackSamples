using Wolverine.ErrorHandling;
using Wolverine.Persistence.Sagas;

namespace SagaWorkflows.MoneyTransfer.Fraud;

// Fraud screening for a large transfer: one more step, between the withdrawal and the deposit, that only some
// transfers take

public record ScreenTransfer([property: SagaIdentity] Guid TransferId, string Account, decimal Amount) : ITransferStep;

public record TransferScreened([property: SagaIdentity] Guid TransferId);

[TerminalFailure]
public class SuspectedFraudException(string account) : Exception($"A transfer from {account} looks fraudulent");
