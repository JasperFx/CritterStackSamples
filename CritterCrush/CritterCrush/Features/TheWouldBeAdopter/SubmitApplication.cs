// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the command of SubmitApplication.
/// </summary>
public record SubmitApplication(int MaxOpenApplications, int HouseholdSize, string HomeOwnership, string HomeType, bool HasGarden, string GardenSize, bool GardenEnclosed, bool HasChildren, string ChildrenAgeRange, bool HasOtherPets, string OtherPetsDetails, int DailyAloneHours, bool HasUpcomingExtendedAbsence, string PreferredEnergyLevel, string DailyExerciseCommitment, bool PastDogOwnershipExperience, bool WillingToCareForMedicalNeedsDog, bool WillingToCareForNervousDog, bool DataProcessingConsent);

/// <summary>
/// emitted by SubmitApplication.
/// </summary>
public record ApplicationSubmitted(bool WasDuplicate);
