// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the stream started by RequestShelterAccount.
/// the aggregate behind FlagVerificationIssues, ResubmitShelterAccountRequest, VerifyShelter, CreateShelterAccount, AddDogListing, ApproveShelterAccount, RejectShelterApplication.
/// </summary>
public class Shelter
{
    public ShelterId Id { get; set; }

    public void Apply(ShelterAccountRequested e)
    {
        // TODO: fold ShelterAccountRequested into the aggregate
    }

    public void Apply(ShelterAccountCreatedAdminOverride e)
    {
        // TODO: fold ShelterAccountCreatedAdminOverride into the aggregate
    }

    public void Apply(ShelterAccountCreated e)
    {
        // TODO: fold ShelterAccountCreated into the aggregate
    }

    public void Apply(VerificationIssuesFound e)
    {
        // TODO: fold VerificationIssuesFound into the aggregate
    }

    public void Apply(ShelterApplicationRejected e)
    {
        // TODO: fold ShelterApplicationRejected into the aggregate
    }

    public void Apply(ShelterAccountRequestResubmitted e)
    {
        // TODO: fold ShelterAccountRequestResubmitted into the aggregate
    }

    public void Apply(ShelterReverified e)
    {
        // TODO: fold ShelterReverified into the aggregate
    }

    public void Apply(ShelterVerified e)
    {
        // TODO: fold ShelterVerified into the aggregate
    }
}
