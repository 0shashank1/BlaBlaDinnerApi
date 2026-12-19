using ErrorOr;

namespace BlaBlaDinner.Domain.Common.Errors;

public static partial class Errors
{
    public static class IdentityAndAccess
    {
        public static Error Required(string field) =>
            Error.Validation("IAM.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("IAM.Invalid", $"{field}: {detail}");

        public static Error DuplicateEmail =>
            Error.Conflict("IAM.DuplicateEmail", "Email is already in use.");

        public static Error AccountLocked =>
            Error.Conflict("IAM.AccountLocked", "Account is temporarily locked after repeated failed logins.");

        public static Error CurrentPasswordIncorrect =>
            Error.Conflict("IAM.CurrentPasswordIncorrect", "Current password is incorrect.");

        public static Error NewPasswordUnchanged =>
            Error.Validation("IAM.NewPasswordUnchanged", "New password must be different from the current password.");

        public static Error Suspended =>
            Error.Conflict("IAM.Suspended", "Suspended accounts cannot authenticate or start sessions.");

        public static Error SessionNotFound =>
            Error.NotFound("IAM.SessionNotFound", "Session does not belong to this account.");

        public static Error SessionNotActive =>
            Error.Conflict("IAM.SessionNotActive", "Cannot rotate an expired or revoked session.");
    }

    /// <summary>Moderation errors. Forbidden maps to HTTP 403; self-suspension to 409.</summary>
    public static class Admin
    {
        public static Error Forbidden =>
            Error.Forbidden("Admin.Forbidden", "Administrator role is required.");

        public static Error CannotSuspendSelf =>
            Error.Conflict("Admin.CannotSuspendSelf", "An administrator cannot suspend their own account.");

        public static Error Required(string field) =>
            Error.Validation("Admin.Required", $"{field} is required.");
    }

    public static class Profile
    {
        public static Error Required(string field) =>
            Error.Validation("Profile.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("Profile.Invalid", $"{field}: {detail}");

        public static Error NotOwner =>
            Error.Conflict("Profile.NotOwner", "Only the owning user may update this profile.");

        public static Error NotFound(string field) =>
            Error.NotFound("Profile.NotFound", $"{field} is not found.");

        public static Error UnknownReliabilityEvent =>
            Error.Validation("Profile.UnknownReliabilityEvent", "Unknown reliability event type.");
    }

    public static class Menu
    {
        public static Error Required(string field) =>
            Error.Validation("Menu.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("Menu.Invalid", $"{field}: {detail}");

        public static Error SectionLimit => Error.Validation("Menu.SectionLimit", "Menu section limit exceeded.");

        public static Error ItemLimit => Error.Validation("Menu.ItemLimit", "Menu item limit exceeded.");

        public static Error DuplicateSection =>
            Error.Conflict("Menu.DuplicateSection", "Section names must be unique within a menu.");

        public static Error DuplicateItem =>
            Error.Conflict("Menu.DuplicateItem", "Item names must be unique within a section.");

        public static Error SectionNotFound => Error.NotFound("Menu.SectionNotFound", "Section does not belong to this menu.");

        public static Error ItemNotFound => Error.NotFound("Menu.ItemNotFound", "Item does not belong to this section.");

        public static Error NotFound => Error.NotFound("Menu.NotFound", "Menu was not found.");

        public static Error NotOwner => Error.Conflict("Menu.NotOwner", "Only the owning host may modify this menu.");

        public static Error Archived => Error.Conflict("Menu.Archived", "Archived menus cannot be changed.");

        public static Error SnapshotUnavailable =>
            Error.Conflict("Menu.SnapshotUnavailable", "Menu is not available for snapshotting.");
    }

    public static class Dinner
    {
        public static Error Required(string field) =>
            Error.Validation("Dinner.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("Dinner.Invalid", $"{field}: {detail}");

        public static Error NotFound =>
            Error.NotFound("Dinner.NotFound", "Dinner was not found.");

        public static Error NotDraft => Error.Conflict("Dinner.NotDraft", "Only a draft can be published.");

        public static Error NotPublished => Error.Conflict("Dinner.NotPublished", "Dinner is not published.");

        public static Error NotClosed => Error.Conflict("Dinner.NotClosed", "Dinner is not closed to bookings.");

        public static Error NotCompletable => Error.Conflict("Dinner.NotCompletable", "Dinner is not active.");

        public static Error NotOwner => Error.Conflict("Dinner.NotOwner", "Only the owning host may modify this dinner.");

        public static Error Terminal => Error.Conflict("Dinner.Terminal", "Completed or cancelled dinners are immutable.");

        public static Error PublicationIncomplete(string detail) =>
            Error.Validation("Dinner.PublicationIncomplete", detail);

        public static Error PriceCurrencyChanged =>
            Error.Conflict("Dinner.PriceCurrencyChanged", "A dinner has one currency.");
    }

    public static class Booking
    {
        public static Error Required(string field) =>
            Error.Validation("Booking.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("Booking.Invalid", $"{field}: {detail}");

        public static Error State(string code, string description) =>
            Error.Conflict($"Booking.{code}", description);

        public static Error OwnDinner =>
            State("OwnDinner", "A host cannot book their own dinner.");

        public static Error DinnerNotBookable =>
            State("DinnerNotBookable", "The dinner is not published.");

        public static Error BookingClosed =>
            State("BookingClosed", "Booking is no longer open.");

        public static Error SlotOutOfRange =>
            Error.Validation("Booking.SlotOutOfRange", "Slot count is outside the dinner's allowed range.");

        public static Error SoldOut =>
            State("SoldOut", "Not enough available slots.");

        public static Error AlreadyRequested =>
            State("AlreadyRequested", "An active booking already exists for this guest and dinner.");

        public static Error PriceChanged =>
            Conflict("PriceChanged", "The dinner price has changed; request a new quote.");

        public static Error InsufficientSlots =>
            State("InsufficientSlots", "Not enough available slots for the requested party size.");

        public static Error GuestIsHost =>
            State("GuestIsHost", "A host cannot book their own dinner.");

        public static Error Conflict(string code, string description) =>
            Error.Conflict($"Booking.{code}", description);

        public static Error UnknownBookingMode =>
            Error.Validation("Booking.UnknownBookingMode", "Unknown booking mode.");

        public static Error UnknownCancellationPolicyType =>
            Error.Validation("Booking.UnknownCancellationPolicyType", "Unknown cancellation policy type.");

        public static Error NotRequested => State("NotRequested", "Booking is not in REQUESTED status.");

        public static Error NotConfirmable => State("NotConfirmable", "Booking cannot be confirmed from its current status.");

        public static Error NotRejectable => State("NotRejectable", "Booking cannot be rejected from its current status.");

        public static Error NotPending => State("NotPending", "Booking is not awaiting approval.");

        public static Error DeadlineNotReached => State("DeadlineNotReached", "Approval deadline has not been reached.");

        public static Error NotConfirmed => State("NotConfirmed", "Booking is not confirmed.");

        public static Error Terminal => State("Terminal", "Terminal bookings are immutable.");

        public static Error NotCancellable => State("NotCancellable", "Booking cannot be cancelled from its current status.");

        public static Error Started => State("Started", "Cancellation is no longer allowed after the dinner starts.");

        public static Error NotHost => State("NotHost", "Only the dinner's host may perform this action.");

        public static Error NotGuest => State("NotGuest", "Only the guest may cancel their booking.");

        public static Error AttendeesExceedSlots =>
            Error.Validation("Booking.AttendeesExceedSlots", "There can be at most one attendee per slot.");

        public static Error PrimaryAttendeeRequired =>
            Error.Validation("Booking.PrimaryAttendeeRequired", "Exactly one primary attendee is required.");

        public static Error BillLinesRequired =>
            Error.Validation("Booking.BillLinesRequired", "A bill must have at least one line.");

        public static Error BillCurrencyMismatch =>
            Error.Conflict("Booking.BillCurrencyMismatch", "All bill amounts must share one currency.");

        public static Error BillTotalMismatch =>
            Error.Conflict("Booking.BillTotalMismatch", "Bill lines must sum to the total.");

        public static Error PriceBasisInvalid(string field, string detail) =>
            Error.Validation("Booking.PriceBasisInvalid", $"{field}: {detail}");

        public static Error ApprovalDeadlineInvalid =>
            Error.Validation("Booking.ApprovalDeadlineInvalid", "Approval deadline must be in the future relative to creation.");

        public static Error CancellationPolicyInvalid =>
            Error.Validation("Booking.CancellationPolicyInvalid", "Cancellation policy snapshot is invalid.");

        public static Error DinnerTimingInvalid =>
            Error.Validation("Booking.DinnerTimingInvalid", "A valid IANA time zone is required.");
    }

    public static class Review
    {
        public static Error Required(string field) =>
            Error.Validation("Review.Required", $"{field} is required.");

        public static Error Invalid(string field, string detail) =>
            Error.Validation("Review.Invalid", $"{field}: {detail}");

        public static Error SelfNotAllowed =>
            Error.Conflict("Review.SelfNotAllowed", "Author cannot review themselves.");

        public static Error NotEditable =>
            Error.Conflict("Review.NotEditable", "Hidden reviews cannot be edited.");

        public static Error EditWindowClosed =>
            Error.Conflict("Review.EditWindowClosed", "Edits are allowed for 48 hours.");

        public static Error ReplyForbidden =>
            Error.Conflict("Review.ReplyForbidden", "Only the subject owner may reply.");

        public static Error ReplyExists =>
            Error.Conflict("Review.ReplyExists", "A review has at most one reply.");

        public static Error NotOwned => Error.Conflict("Review.NotOwned", "Only the author may edit a review.");

        public static Error SlotNotFound => Error.NotFound("Review.SlotNotFound", "Review slot does not belong to this opportunity.");

        public static Error SlotUnavailable => Error.Conflict("Review.SlotUnavailable", "Review slot is no longer open.");

        public static Error WindowClosed => Error.Conflict("Review.WindowClosed", "The review window has passed.");

        public static Error ReviewerMismatch =>
            Error.Conflict("Review.ReviewerMismatch", "Only the designated reviewer may use this slot.");

        public static Error DistributionUnderflow =>
            Error.Conflict("Review.DistributionUnderflow", "No review at this score to remove.");

        public static Error DuplicateCriterion =>
            Error.Validation("Review.DuplicateCriterion", "A criterion can appear at most once in a review.");

        public static Error UnknownSubjectType =>
            Error.Validation("Review.UnknownSubjectType", "Unknown review subject type.");

        public static Error AlreadySubmitted =>
            Error.Conflict("Review.AlreadySubmitted", "A review was already submitted for this booking and subject.");

        public static Error OpportunityNotFound =>
            Error.NotFound("ReviewOpportunity.NotFound", "No review opportunity exists for this booking.");
    }
}
