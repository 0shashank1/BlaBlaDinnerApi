using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;

/// <summary>Child entity of Booking (I-BKG-2): at most one primary attendee (the guest).</summary>
public sealed class Attendee : Entity<AttendeeId>
{
    private Attendee() { }

    private Attendee(
        AttendeeId id,
        string displayName,
        string? dietaryNote,
        bool isPrimary) : base(id)
    {
        DisplayName = displayName;
        DietaryNote = dietaryNote;
        IsPrimary = isPrimary;
    }

    public string DisplayName { get; private set; } = default!;
    public string? DietaryNote { get; private set; }
    public bool IsPrimary { get; private set; }

    public static ErrorOr<Attendee> Create(
        AttendeeId id, string displayName, string? dietaryNote, bool isPrimary)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 200)
        {
            return Errors.Booking.Invalid(
                "Attendee display name", "Display name must be 1..200 characters.");
        }

        return new Attendee(
            id,
            displayName.Trim(),
            string.IsNullOrWhiteSpace(dietaryNote) ? null : dietaryNote.Trim(),
            isPrimary);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static Attendee Rehydrate(
        AttendeeId id, string displayName, string? dietaryNote, bool isPrimary) =>
        new(id, displayName, dietaryNote, isPrimary);
}
