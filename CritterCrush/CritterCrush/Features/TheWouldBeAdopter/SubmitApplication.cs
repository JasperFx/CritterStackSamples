// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the command of SubmitApplication.
/// </summary>
public record SubmitApplication(int MaxOpenApplications, int HouseholdSize, string HomeOwnership, string HomeType, bool HasGarden, string GardenSize, bool GardenEnclosed, bool HasChildren, string ChildrenAgeRange, bool HasOtherPets, string OtherPetsDetails, int DailyAloneHours, bool HasUpcomingExtendedAbsence, string PreferredEnergyLevel, string DailyExerciseCommitment, bool PastDogOwnershipExperience, bool WillingToCareForMedicalNeedsDog, bool WillingToCareForNervousDog, bool DataProcessingConsent);

/// <summary>
/// emitted by SubmitApplication.
/// </summary>
public record ApplicationSubmitted(bool WasDuplicate);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'SubmitApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class SubmitApplicationEndpoint
{
    public static ProblemDetails Validate(SubmitApplication command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/submit-application")]
    public static (CreationResponse<ApplicationId>, StartStream) Post(SubmitApplication command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new ApplicationId(Guid.CreateVersion7());
        //     return (new CreationResponse<ApplicationId>($"/api/application/{id.Value}", id), Storage.StartStream<Application>(id.Value, new ApplicationSubmitted(...), new ApplicationLimitReached(...)));
        throw new NotImplementedException("TODO: SubmitApplication");
    }
}
