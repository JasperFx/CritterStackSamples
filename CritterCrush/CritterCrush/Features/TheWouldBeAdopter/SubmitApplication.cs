// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush;
using Marten;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the command of SubmitApplication: the board's household and lifestyle questionnaire, answered once at submission.
/// ApplicantOwnerId and DogListingId are not on the board's command; the queue and the listing need them. The board's
/// maxOpenApplications is not here: the limit is the application's rule, not the applicant's to send.
/// </summary>
public record SubmitApplication(
    Guid ApplicantOwnerId,
    DogListingId DogListingId,
    int HouseholdSize,
    string HomeOwnership,
    string HomeType,
    bool HasGarden,
    string GardenSize,
    bool GardenEnclosed,
    bool HasChildren,
    string ChildrenAgeRange,
    bool HasOtherPets,
    string OtherPetsDetails,
    int DailyAloneHours,
    bool HasUpcomingExtendedAbsence,
    string PreferredEnergyLevel,
    string DailyExerciseCommitment,
    bool PastDogOwnershipExperience,
    bool WillingToCareForMedicalNeedsDog,
    bool WillingToCareForNervousDog,
    bool DataProcessingConsent);

/// <summary>The questionnaire as the application carries it, for the reviewer.</summary>
public record AdoptionQuestionnaire(
    int HouseholdSize,
    string HomeOwnership,
    string HomeType,
    bool HasGarden,
    string GardenSize,
    bool GardenEnclosed,
    bool HasChildren,
    string ChildrenAgeRange,
    bool HasOtherPets,
    string OtherPetsDetails,
    int DailyAloneHours,
    bool HasUpcomingExtendedAbsence,
    string PreferredEnergyLevel,
    string DailyExerciseCommitment,
    bool PastDogOwnershipExperience,
    bool WillingToCareForMedicalNeedsDog,
    bool WillingToCareForNervousDog,
    bool DataProcessingConsent);

/// <summary>
/// emitted by SubmitApplication. WasDuplicate is the board's: false here, true on DuplicateSubmissionIgnored.
/// consumed by PendingApplicationsQueue, ApplicationStatus.
/// </summary>
public record ApplicationSubmitted(Guid ApplicantOwnerId, DogListingId DogListingId, AdoptionQuestionnaire? Questionnaire, bool WasDuplicate);

/// <summary>How many applications the applicant has open now, read from the Inline Application snapshots.</summary>
public record OpenApplications(int Count);

/// <summary>
/// Every submission starts an Application stream of its own, minted here. At the limit the stream records
/// ApplicationLimitReached instead and never opens, so the response still says where to read what happened.
/// </summary>
public static class SubmitApplicationEndpoint
{
    /// <summary>The board's maxOpenApplications.</summary>
    public const int MaxOpenApplications = 3;

    public static async Task<OpenApplications> LoadAsync(SubmitApplication command, IQuerySession session, CancellationToken token)
    {
        var count = await session.Query<Application>()
            .Where(x => x.ApplicantOwnerId == command.ApplicantOwnerId)
            .Where(x => x.Status == ApplicationState.Pending || x.Status == ApplicationState.UnderReview
                        || x.Status == ApplicationState.ReturnedForAlteration || x.Status == ApplicationState.Stale)
            .CountAsync(token);

        return new OpenApplications(count);
    }

    [WolverinePost("/api/submit-application")]
    public static (CreationResponse<ApplicationId>, StartStream) Post(SubmitApplication command, OpenApplications open)
    {
        var id = new ApplicationId(Guid.CreateVersion7());

        object outcome = open.Count >= MaxOpenApplications
            ? new ApplicationLimitReached(command.ApplicantOwnerId, command.DogListingId, MaxOpenApplications)
            : new ApplicationSubmitted(command.ApplicantOwnerId, command.DogListingId, ToQuestionnaire(command), false);

        return (
            new CreationResponse<ApplicationId>($"/api/applications/{id.Value}", id),
            Storage.StartStream<Application>(id.Value, outcome));
    }

    private static AdoptionQuestionnaire ToQuestionnaire(SubmitApplication c) => new(
        c.HouseholdSize, c.HomeOwnership, c.HomeType, c.HasGarden, c.GardenSize, c.GardenEnclosed, c.HasChildren,
        c.ChildrenAgeRange, c.HasOtherPets, c.OtherPetsDetails, c.DailyAloneHours, c.HasUpcomingExtendedAbsence,
        c.PreferredEnergyLevel, c.DailyExerciseCommitment, c.PastDogOwnershipExperience,
        c.WillingToCareForMedicalNeedsDog, c.WillingToCareForNervousDog, c.DataProcessingConsent);
}
