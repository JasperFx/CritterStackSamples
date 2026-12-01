// Written as a stub by `write-specs` (the import named the event in an example and wrote no type for it),
// then filled in by hand. Nothing regenerates this file.

using System;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// emitted by SubmitApplication when the applicant already has MaxOpenApplications open: the submission is refused,
/// and the refusal is recorded as the board draws it, on the stream the submission would have started.
/// </summary>
public record ApplicationLimitReached(Guid ApplicantOwnerId, DogListingId DogListingId, int MaxOpenApplications);
