using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Events;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Booking.Events;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate;

/// <summary>
/// Core aggregate for booking &amp; billing. It owns the lifecycle, attendees and the immutable
/// Bill snapshot; the Dinner aggregate remains the authority for slot inventory. Snapshots and
/// the partial active-booking index protect history and prevent double booking (I-BKG-1..9).
/// </summary>
public sealed class Booking : AggregateRoot<BookingId>
{
    private readonly List<Attendee> _attendees = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private Booking() { }

    private Booking(
        BookingId id,
        DinnerId dinnerId,
        HostId hostId,
        GuestId guestId,
        MenuId menuId,
        BookingStatus status,
        SlotCount slots,
        IEnumerable<Attendee> attendees,
        GuestNote? guestNote,
        DinnerTiming dinnerTiming,
        CancellationPolicy cancellationPolicy,
        BookingMode bookingMode,
        ApprovalDeadline? approvalDeadline,
        Bill bill,
        Decision? decision,
        CancellationInfo? cancellation,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        DinnerId = dinnerId;
        HostId = hostId;
        GuestId = guestId;
        MenuId = menuId;
        Status = status;
        Slots = slots;
        _attendees.AddRange(attendees);
        GuestNote = guestNote;
        DinnerTiming = dinnerTiming;
        CancellationPolicy = cancellationPolicy;
        BookingMode = bookingMode;
        ApprovalDeadline = approvalDeadline;
        Bill = bill;
        Decision = decision;
        Cancellation = cancellation;
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public DinnerId DinnerId { get; private set; } = default!;
    public HostId HostId { get; private set; } = default!;
    public GuestId GuestId { get; private set; } = default!;
    public MenuId MenuId { get; private set; } = default!;
    public BookingStatus Status { get; private set; } = default!;
    public SlotCount Slots { get; private set; } = default!;
    public GuestNote? GuestNote { get; private set; }
    public DinnerTiming DinnerTiming { get; private set; } = default!;
    public CancellationPolicy CancellationPolicy { get; private set; } = default!;
    public BookingMode BookingMode { get; private set; } = default!;
    public ApprovalDeadline? ApprovalDeadline { get; private set; }
    public Bill Bill { get; private set; } = default!;
    public Decision? Decision { get; private set; }
    public CancellationInfo? Cancellation { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<Attendee> Attendees => _attendees.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// I-BKG-1/2/5: requests a booking with a bill snapshotted from the same offer used for the
    /// quote. Status is REQUESTED; the saga reserves seats in Dinner before confirm/await.
    /// </summary>
    public static ErrorOr<Booking> Request(
        BookingId id,
        DinnerOffer offer,
        GuestId guestId,
        SlotCount slots,
        IEnumerable<Attendee> attendees,
        GuestNote? note,
        Bill bill,
        DateTime utcNow)
    {
        var eligible = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, slots.Value, utcNow);
        if (eligible.IsError)
        {
            return eligible.Errors;
        }

        var billMatches = EnsureBillMatchesOffer(bill, offer);
        if (billMatches.IsError)
        {
            return billMatches.Errors;
        }

        var attendeeList = attendees.ToList();
        var attendeeCheck = EnsureAttendees(attendeeList, slots.Value);
        if (attendeeCheck.IsError)
        {
            return attendeeCheck.Errors;
        }

        var timing = DinnerTiming.Create(offer.StartAtUtc, offer.TimeZone);
        if (timing.IsError)
        {
            return timing.Errors;
        }

        var policyType = ParseCancellationPolicyType(offer.CancellationPolicyType);
        if (policyType.IsError)
        {
            return policyType.Errors;
        }

        var cancellationPolicy = CancellationPolicy.Create(
            policyType.Value, offer.FreeCancellationHoursBeforeStart);
        if (cancellationPolicy.IsError)
        {
            return cancellationPolicy.Errors;
        }

        var bookingMode = ParseBookingMode(offer.BookingMode);
        if (bookingMode.IsError)
        {
            return bookingMode.Errors;
        }

        var booking = new Booking(
            id,
            offer.DinnerId,
            offer.HostId,
            guestId,
            offer.MenuId,
            BookingStatus.Requested,
            slots,
            attendeeList,
            note,
            timing.Value,
            cancellationPolicy.Value,
            bookingMode.Value,
            null,
            bill,
            null,
            null,
            version: 1,
            utcNow,
            utcNow);

        booking.Raise(new BookingRequested(
            booking.Id.Value,
            offer.DinnerId.Value,
            offer.HostId.Value,
            guestId.Value,
            offer.MenuId.Value,
            slots.Value,
            booking.Bill.Total.Amount,
            booking.Bill.Currency,
            booking.Bill.PriceBasis.PricingVersion,
            utcNow));
        return booking;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static Booking Rehydrate(
        BookingId id,
        DinnerId dinnerId,
        HostId hostId,
        GuestId guestId,
        MenuId menuId,
        BookingStatus status,
        SlotCount slots,
        IEnumerable<Attendee> attendees,
        GuestNote? guestNote,
        DinnerTiming dinnerTiming,
        CancellationPolicy cancellationPolicy,
        BookingMode bookingMode,
        ApprovalDeadline? approvalDeadline,
        Bill bill,
        Decision? decision,
        CancellationInfo? cancellation,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, dinnerId, hostId, guestId, menuId, status, slots, attendees, guestNote,
            dinnerTiming, cancellationPolicy, bookingMode, approvalDeadline, bill, decision,
            cancellation, version, createdAtUtc, updatedAtUtc);

    /// <summary>REQUIRES_APPROVAL saga step: raises the hold deadline after seats are reserved.</summary>
    public ErrorOr<Success> AwaitHostApproval(ApprovalDeadline deadline, DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Requested)
        {
            return Errors.Booking.NotRequested;
        }

        Status = BookingStatus.PendingHostApproval;
        ApprovalDeadline = deadline;
        BumpVersion(utcNow);
        Raise(new BookingAwaitingApproval(
            Id.Value, DinnerId.Value, deadline.ExpiresAtUtc, utcNow));
        return Result.Success;
    }

    /// <summary>
    /// INSTANT saga step uses DecisionBy.System; host approval uses DecisionBy.Host (I-BKG-9).
    /// </summary>
    public ErrorOr<Success> Confirm(
        DecisionBy decidedBy, Guid actorId, DateTime utcNow, string? reason = null)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Requested && Status != BookingStatus.PendingHostApproval)
        {
            return Errors.Booking.NotConfirmable;
        }

        if (decidedBy == DecisionBy.Host)
        {
            var host = EnsureHost(actorId);
            if (host.IsError)
            {
                return host.Errors;
            }
        }

        var decision = Decision.Create(utcNow, decidedBy, reason);
        if (decision.IsError)
        {
            return decision.Errors;
        }

        Status = BookingStatus.Confirmed;
        Decision = decision.Value;
        ApprovalDeadline = null;
        BumpVersion(utcNow);
        Raise(new BookingConfirmed(
            Id.Value, DinnerId.Value, GuestId.Value, decidedBy.Name, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> Reject(string reason, DecisionBy decidedBy, Guid actorId, DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Requested && Status != BookingStatus.PendingHostApproval)
        {
            return Errors.Booking.NotRejectable;
        }

        if (decidedBy == DecisionBy.Host)
        {
            var host = EnsureHost(actorId);
            if (host.IsError)
            {
                return host.Errors;
            }
        }

        var decision = Decision.Create(utcNow, decidedBy, reason);
        if (decision.IsError)
        {
            return decision.Errors;
        }

        Status = BookingStatus.Rejected;
        Decision = decision.Value;
        ApprovalDeadline = null;
        BumpVersion(utcNow);
        Raise(new BookingRejected(
            Id.Value, DinnerId.Value, GuestId.Value, Decision.Reason ?? string.Empty,
            decidedBy.Name, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> Expire(DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.PendingHostApproval)
        {
            return Errors.Booking.NotPending;
        }

        if (ApprovalDeadline is null || !ApprovalDeadline.HasPassed(utcNow))
        {
            return Errors.Booking.DeadlineNotReached;
        }

        var decision = Decision.Create(utcNow, DecisionBy.System, "Approval deadline expired.");
        if (decision.IsError)
        {
            return decision.Errors;
        }

        Status = BookingStatus.Expired;
        Decision = decision.Value;
        ApprovalDeadline = null;
        BumpVersion(utcNow);
        Raise(new BookingExpired(Id.Value, DinnerId.Value, GuestId.Value, utcNow));
        return Result.Success;
    }

    /// <summary>I-BKG-7/8/9: guest-only, before start, with lateness from the snapshot.</summary>
    public ErrorOr<Success> CancelByGuest(Guid actorId, DateTime utcNow, string? reason = null)
    {
        var guest = EnsureGuest(actorId);
        if (guest.IsError)
        {
            return guest.Errors;
        }

        var cancellable = EnsureCancellable(utcNow);
        if (cancellable.IsError)
        {
            return cancellable.Errors;
        }

        var late = CancellationPolicy.IsLate(utcNow, DinnerTiming.StartAtUtc);
        var cancellation = CancellationInfo.Create(utcNow, DecisionBy.Guest, reason, late);
        if (cancellation.IsError)
        {
            return cancellation.Errors;
        }

        Status = BookingStatus.CancelledByGuest;
        Cancellation = cancellation.Value;
        ApprovalDeadline = null;
        if (late)
        {
            var note = Bill.AddLateCancellationNote("Late cancellation — settled offline on arrival.");
            if (note.IsError)
            {
                return note.Errors;
            }
        }

        BumpVersion(utcNow);
        Raise(new BookingCancelledByGuest(Id.Value, DinnerId.Value, GuestId.Value, late, utcNow));
        return Result.Success;
    }

    /// <summary>Host-driven cancellation (e.g. DinnerCancelled): no guest penalty.</summary>
    public ErrorOr<Success> CancelByHost(string reason, DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Confirmed)
        {
            return Errors.Booking.NotConfirmed;
        }

        var cancellation = CancellationInfo.Create(utcNow, DecisionBy.Host, reason, late: false);
        if (cancellation.IsError)
        {
            return cancellation.Errors;
        }

        Status = BookingStatus.CancelledByHost;
        Cancellation = cancellation.Value;
        ApprovalDeadline = null;
        BumpVersion(utcNow);
        Raise(new BookingCancelledByHost(
            Id.Value, DinnerId.Value, GuestId.Value, Cancellation.Reason ?? string.Empty, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> RecordNoShow(Guid actorId, DateTime utcNow)
    {
        var host = EnsureHost(actorId);
        if (host.IsError)
        {
            return host.Errors;
        }

        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Confirmed)
        {
            return Errors.Booking.NotConfirmed;
        }

        var decision = Decision.Create(utcNow, DecisionBy.Host, "Guest did not attend.");
        if (decision.IsError)
        {
            return decision.Errors;
        }

        Status = BookingStatus.NoShow;
        Decision = decision.Value;
        BumpVersion(utcNow);
        Raise(new NoShowRecorded(Id.Value, DinnerId.Value, GuestId.Value, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> Complete(DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.Confirmed)
        {
            return Errors.Booking.NotConfirmed;
        }

        var decision = Decision.Create(utcNow, DecisionBy.System, "Dinner completed.");
        if (decision.IsError)
        {
            return decision.Errors;
        }

        Status = BookingStatus.Completed;
        Decision = decision.Value;
        BumpVersion(utcNow);
        Raise(new BookingCompleted(
            Id.Value, DinnerId.Value, HostId.Value, GuestId.Value, MenuId.Value, utcNow));
        return Result.Success;
    }

    /// <summary>US-BKG-06: shrinks slots, keeps attendee integrity and recalculates the bill.</summary>
    public ErrorOr<Success> ReduceSlots(
        SlotCount slots, DinnerOffer offer, PricingConfiguration config, DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (slots.Value >= Slots.Value)
        {
            return Errors.Booking.Invalid("Reduced slots", "Slots must be fewer than the current slots.");
        }

        if (offer.DinnerId != DinnerId || slots.Value < offer.MinSlots)
        {
            return Errors.Booking.Invalid("Reduced slots", "Reduced slots violate the dinner offer.");
        }

        var attendeeCheck = EnsureAttendees(_attendees, slots.Value);
        if (attendeeCheck.IsError)
        {
            return attendeeCheck.Errors;
        }

        var bill = BillFactory.Create(BillId.CreateUnique(), offer, slots.Value, config, utcNow);
        if (bill.IsError)
        {
            return bill.Errors;
        }

        Slots = slots;
        Bill = bill.Value;
        BumpVersion(utcNow);
        Raise(new BookingSlotsReduced(
            Id.Value, DinnerId.Value, slots.Value, Bill.Total.Amount, Bill.Currency, utcNow));
        return Result.Success;
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private ErrorOr<Success> EnsureNotTerminal() =>
        Status.IsTerminal ? Errors.Booking.Terminal : Result.Success;

    private ErrorOr<Success> EnsureCancellable(DateTime utcNow)
    {
        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        if (Status != BookingStatus.PendingHostApproval && Status != BookingStatus.Confirmed)
        {
            return Errors.Booking.NotCancellable;
        }

        if (!DinnerTiming.IsCancellable(utcNow))
        {
            return Errors.Booking.Started;
        }

        return Result.Success;
    }

    private ErrorOr<Success> EnsureHost(Guid actorId) =>
        actorId == HostId.Value ? Result.Success : Errors.Booking.NotHost;

    private ErrorOr<Success> EnsureGuest(Guid actorId) =>
        actorId == GuestId.Value ? Result.Success : Errors.Booking.NotGuest;

    private static ErrorOr<Success> EnsureAttendees(IReadOnlyCollection<Attendee> attendees, int slots)
    {
        if (attendees.Count > slots)
        {
            return Errors.Booking.AttendeesExceedSlots;
        }

        if (attendees.Count > 0 && attendees.Count(attendee => attendee.IsPrimary) != 1)
        {
            return Errors.Booking.PrimaryAttendeeRequired;
        }

        return Result.Success;
    }

    private static ErrorOr<Success> EnsureBillMatchesOffer(Bill bill, DinnerOffer offer) =>
        bill.PriceBasis.PricingVersion == offer.PricingVersion &&
        string.Equals(bill.Currency, offer.PricePerSlot.Currency, StringComparison.Ordinal)
            ? Result.Success
            : Errors.Booking.State("PriceChanged", "The offer changed since the quote was produced.");

    private static ErrorOr<BookingMode> ParseBookingMode(string name) => name switch
    {
        "INSTANT" => BookingMode.Instant,
        "REQUIRES_APPROVAL" => BookingMode.RequiresApproval,
        _ => Errors.Booking.UnknownBookingMode
    };

    private static ErrorOr<CancellationPolicyType> ParseCancellationPolicyType(string name) => name switch
    {
        "FLEXIBLE" => CancellationPolicyType.Flexible,
        "MODERATE" => CancellationPolicyType.Moderate,
        "STRICT" => CancellationPolicyType.Strict,
        _ => Errors.Booking.UnknownCancellationPolicyType
    };

    private void BumpVersion(DateTime utcNow)
    {
        Version++;
        UpdatedAtUtc = utcNow;
    }

    private void Raise(DomainEvent domainEvent)
    {
        domainEvent.AggregateVersion = Version;
        _domainEvents.Add(domainEvent);
    }
}
