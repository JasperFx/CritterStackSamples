// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine.Http;
using Wolverine.Persistence;
using CritterCrush.SurrenderingYourDogFullIntake;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

public enum ShelterStatus
{
    Requested,
    IssuesFound,
    Resubmitted,
    Verified,
    Active,
    Rejected
}

/// <summary>
/// the stream started by RequestShelterAccount: a rescue organisation's request for a shelter account, through
/// verification, to the account itself.
/// the aggregate behind FlagVerificationIssues, ResubmitShelterAccountRequest, VerifyShelter, CreateShelterAccount,
/// AddDogListing, ApproveShelterAccount, RejectShelterApplication, ConfigureSurrenderIntakeMode.
/// </summary>
public class Shelter
{
    public ShelterId Id { get; set; }
    public string BusinessDetails { get; set; } = string.Empty;
    public Guid UtilityBillDocumentId { get; set; }
    public ShelterStatus Status { get; set; }

    /// <summary>The board's ShelterAccount.SurrenderIntakeMode (SurrenderingYourDogFullIntake): Simple until configured.</summary>
    public SurrenderIntakeMode SurrenderIntakeMode { get; set; }

    /// <summary>A request an admin can verify: the first one, or one resubmitted after its issues.</summary>
    public bool IsAwaitingVerification => Status is ShelterStatus.Requested or ShelterStatus.Resubmitted;

    /// <summary>Verification found issues and they are not settled yet: the states an admin can override or reject.</summary>
    public bool IsFlagged => Status is ShelterStatus.IssuesFound or ShelterStatus.Resubmitted;

    /// <summary>The account exists, verified first time or by an admin's override: the shelter can list dogs.</summary>
    public bool IsActive => Status == ShelterStatus.Active;

    public void Apply(ShelterAccountRequested e)
    {
        BusinessDetails = e.BusinessDetails;
        UtilityBillDocumentId = e.UtilityBillDocumentId;
        Status = ShelterStatus.Requested;
    }

    public void Apply(VerificationIssuesFound e) => Status = ShelterStatus.IssuesFound;

    public void Apply(ShelterAccountRequestResubmitted e) => Status = ShelterStatus.Resubmitted;

    public void Apply(ShelterVerified e) => Status = ShelterStatus.Verified;

    public void Apply(ShelterReverified e) => Status = ShelterStatus.Verified;

    public void Apply(ShelterAccountCreated e) => Status = ShelterStatus.Active;

    public void Apply(ShelterAccountCreatedAdminOverride e) => Status = ShelterStatus.Active;

    public void Apply(ShelterApplicationRejected e) => Status = ShelterStatus.Rejected;

    public void Apply(SurrenderIntakeModeConfigured e) => SurrenderIntakeMode = e.Mode;
}

public static class GetShelterEndpoint
{
    [WolverineGet("/api/shelters/{id}")]
    public static Shelter Get([Entity(Required = true)] Shelter shelter) => shelter;
}
