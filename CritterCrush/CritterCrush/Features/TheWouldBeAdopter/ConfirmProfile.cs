// Imported from an event model by `bobcat import-event-model`, then cut down by hand.
//
// The import wrote the ConfirmProfile command and its event here, from TheCuriousNewDogOwner's sign-up steps that
// TheWouldBeAdopter's board chapter repeats. The command is that chapter's and is not built yet; the event stays,
// because SubmitApplication's board examples arrange it. Nothing regenerates this file.

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// TheCuriousNewDogOwner's event: a member confirmed their profile. A stand-in until that chapter is built; the
/// generated SubmitApplication specs arrange it on a <see cref="SignUp"/> stream, and nothing here reads it.
/// </summary>
public record ProfileConfirmed;
