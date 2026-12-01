// Written as a stub by `write-specs` (the import attached the board's event to no slice and wrote no type for it).
// Nothing regenerates this file.

namespace CritterCrush.CheckingApplicationStatus;

/// <summary>
/// emitted by WithdrawApplication: the board's "Withdrawal Blocked: Already Approved". An approved application cannot
/// be withdrawn; the attempt is recorded on the application and changes nothing.
/// </summary>
public record WithdrawalBlockedAlreadyApproved;
