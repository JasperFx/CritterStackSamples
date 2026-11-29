// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the command of ProposeFosterHandoverAppointment.
/// </summary>
public record ProposeFosterHandoverAppointment;

/// <summary>
/// emitted by ProposeFosterHandoverAppointment.
/// consumed by AppointmentsQueue.
/// </summary>
public record FosterHandoverAppointmentProposed;
