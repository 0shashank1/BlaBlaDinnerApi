using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Events;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Events;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;

/// <summary>
/// Eligibility and deadline aggregate created from BookingCompleted (P14). It decides who may
/// review what, until when; content and moderation live in the Review aggregate.
/// </summary>
public sealed class ReviewOpportunity : AggregateRoot<OpportunityId>
{
    private readonly List<ReviewSlot> _slots = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private ReviewOpportunity() { }

    private ReviewOpportunity(
        OpportunityId id,
        BookingId bookingId,
        DinnerId dinnerId,
        HostId hostId,
        GuestId guestId,
        MenuId menuId,
        ReviewWindow window,
        IEnumerable<ReviewSlot> slots,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        BookingId = bookingId;
        DinnerId = dinnerId;
        HostId = hostId;
        GuestId = guestId;
        MenuId = menuId;
        Window = window;
        _slots.AddRange(slots);
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public BookingId BookingId { get; private set; } = default!;
    public DinnerId DinnerId { get; private set; } = default!;
    public HostId HostId { get; private set; } = default!;
    public GuestId GuestId { get; private set; } = default!;
    public MenuId MenuId { get; private set; } = default!;
    public ReviewWindow Window { get; private set; } = default!;
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<ReviewSlot> Slots => _slots.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// I-REV-1: only a completed booking opens slots. Guest → DINNER/HOST/MENU; Host → GUEST
    /// only when the booking was attended (a NO_SHOW never grants a retaliatory review).
    /// </summary>
    public static ErrorOr<ReviewOpportunity> Open(
        BookingId bookingId,
        DinnerId dinnerId,
        HostId hostId,
        GuestId guestId,
        MenuId menuId,
        bool attended,
        DateTime completedAtUtc,
        DateTime utcNow,
        int windowDays = ReviewWindow.DefaultDurationDays)
    {
        var guest = ReviewerRef.Create(guestId.Value, ReviewerRole.Guest);
        if (guest.IsError)
        {
            return guest.Errors;
        }

        var host = ReviewerRef.Create(hostId.Value, ReviewerRole.Host);
        if (host.IsError)
        {
            return host.Errors;
        }

        var dinnerSubject = SubjectRef.Create(SubjectType.Dinner, dinnerId.Value);
        if (dinnerSubject.IsError)
        {
            return dinnerSubject.Errors;
        }

        var hostSubject = SubjectRef.Create(SubjectType.Host, hostId.Value);
        if (hostSubject.IsError)
        {
            return hostSubject.Errors;
        }

        var menuSubject = SubjectRef.Create(SubjectType.Menu, menuId.Value);
        if (menuSubject.IsError)
        {
            return menuSubject.Errors;
        }

        var slots = new List<ReviewSlot>
        {
            ReviewSlot.Open(guest.Value, dinnerSubject.Value),
            ReviewSlot.Open(guest.Value, hostSubject.Value),
            ReviewSlot.Open(guest.Value, menuSubject.Value)
        };

        if (attended)
        {
            var guestSubject = SubjectRef.Create(SubjectType.Guest, guestId.Value);
            if (guestSubject.IsError)
            {
                return guestSubject.Errors;
            }

            slots.Add(ReviewSlot.Open(host.Value, guestSubject.Value));
        }

        var id = OpportunityId.Create(bookingId.Value);
        if (id.IsError)
        {
            return id.Errors;
        }

        var window = ReviewWindow.Create(completedAtUtc, windowDays);
        if (window.IsError)
        {
            return window.Errors;
        }

        var opportunity = new ReviewOpportunity(
            id.Value, bookingId, dinnerId, hostId, guestId, menuId,
            window.Value, slots,
            version: 1, utcNow, utcNow);

        opportunity.Raise(new ReviewOpportunityOpened(
            opportunity.Id.Value,
            bookingId.Value,
            opportunity.Window.OpensAtUtc,
            opportunity.Window.ClosesAtUtc,
            slots.Select(slot => slot.Subject.ToString()).ToList().AsReadOnly(),
            utcNow));
        return opportunity;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static ReviewOpportunity Rehydrate(
        OpportunityId id,
        BookingId bookingId,
        DinnerId dinnerId,
        HostId hostId,
        GuestId guestId,
        MenuId menuId,
        ReviewWindow window,
        IEnumerable<ReviewSlot> slots,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, bookingId, dinnerId, hostId, guestId, menuId, window, slots, version,
            createdAtUtc, updatedAtUtc);

    /// <summary>
    /// I-REV-2: consume once, only while the window is open, only by the designated reviewer.
    /// Idempotent by reviewId — a duplicate delivery of the same review is a no-op.
    /// </summary>
    public ErrorOr<Success> ConsumeSlot(
        SlotId slotId, Guid reviewerId, ReviewId reviewId, DateTime utcNow)
    {
        var slot = _slots.SingleOrDefault(candidate => candidate.Id == slotId);
        if (slot is null)
        {
            return Errors.Review.SlotNotFound;
        }

        if (slot.ReviewId == reviewId)
        {
            return Result.Success;
        }

        if (!slot.IsOpen)
        {
            return Errors.Review.SlotUnavailable;
        }

        if (!Window.IsOpen(utcNow))
        {
            return Errors.Review.WindowClosed;
        }

        if (slot.Reviewer.UserId != reviewerId)
        {
            return Errors.Review.ReviewerMismatch;
        }

        slot.Consume(reviewId, utcNow);
        BumpVersion(utcNow);
        return Result.Success;
    }

    /// <summary>Timer P17: expires every still-open slot once the window closes.</summary>
    public void ExpireSlots(DateTime utcNow)
    {
        if (Window.IsOpen(utcNow))
        {
            return;
        }

        var expired = _slots.Where(slot => slot.Expire()).ToList();
        if (expired.Count == 0)
        {
            return;
        }

        BumpVersion(utcNow);
        foreach (var slot in expired)
        {
            Raise(new ReviewOpportunitySlotExpired(Id.Value, slot.Id.Value, utcNow));
        }
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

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
