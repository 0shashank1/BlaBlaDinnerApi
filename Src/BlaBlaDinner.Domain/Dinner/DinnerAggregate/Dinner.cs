using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Entities;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Events;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.Dinner.Events;
using ErrorOr;
using BookingPolicyVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingPolicy;
using CancellationPolicyVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.CancellationPolicy;
using PricingVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Pricing;
using VenueVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Venue;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate;

/// <summary>
/// Core aggregate: owns the slot inventory — the primary consistency boundary (I-DIN-1) — plus
/// schedule, venue, pricing basis and policies. It stores only SeatAllocation records, never
/// bookings or bills. Menu and guest/host identities are referenced by identity only.
/// </summary>
public sealed class Dinner : AggregateRoot<DinnerId>
{
    private readonly List<SeatAllocation> _allocations = [];
    private readonly List<string> _houseRules = [];
    private readonly List<DietaryTag> _dietaryTags = [];
    private readonly List<CuisineTag> _cuisineTags = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private Dinner() { }

    private Dinner(
        DinnerId id,
        HostId hostId,
        DinnerStatus status,
        DinnerTitle title,
        DinnerDescription description,
        MenuRef menuRef,
        MenuSnapshot? menuSnapshot,
        DinnerSchedule? schedule,
        Venue? venue,
        Capacity? capacity,
        Pricing? pricing,
        BookingPolicy? bookingPolicy,
        CancellationPolicy? cancellationPolicy,
        IEnumerable<string> houseRules,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<CuisineTag> cuisineTags,
        IEnumerable<SeatAllocation> allocations,
        int version,
        DateTime createdAtUtc,
        DateTime? publishedAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        HostId = hostId;
        Status = status;
        Title = title;
        Description = description;
        MenuRef = menuRef;
        MenuSnapshot = menuSnapshot;
        Schedule = schedule;
        Venue = venue;
        Capacity = capacity;
        Pricing = pricing;
        BookingPolicy = bookingPolicy;
        CancellationPolicy = cancellationPolicy;
        _houseRules.AddRange(houseRules);
        _dietaryTags.AddRange(dietaryTags);
        _cuisineTags.AddRange(cuisineTags);
        _allocations.AddRange(allocations);
        Version = version;
        CreatedAtUtc = createdAtUtc;
        PublishedAtUtc = publishedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public HostId HostId { get; private set; } = default!;
    public DinnerStatus Status { get; private set; } = default!;
    public DinnerTitle Title { get; private set; } = default!;
    public DinnerDescription Description { get; private set; } = default!;
    public MenuRef MenuRef { get; private set; } = default!;
    public MenuSnapshot? MenuSnapshot { get; private set; }
    public DinnerSchedule? Schedule { get; private set; }
    public Venue? Venue { get; private set; }
    public Capacity? Capacity { get; private set; }
    public Pricing? Pricing { get; private set; }
    public BookingPolicy? BookingPolicy { get; private set; }
    public CancellationPolicy? CancellationPolicy { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<SeatAllocation> Allocations => _allocations.AsReadOnly();
    public IReadOnlyList<string> HouseRules => _houseRules.AsReadOnly();
    public IReadOnlyList<DietaryTag> DietaryTags => _dietaryTags.AsReadOnly();
    public IReadOnlyList<CuisineTag> CuisineTags => _cuisineTags.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>Derived, never persisted (I-DIN-1).</summary>
    public int ReservedSlots => _allocations.Where(allocation => allocation.IsReserved).Sum(allocation => allocation.Slots);

    public int AvailableSlots => Capacity is null ? 0 : Capacity.TotalSlots - ReservedSlots;

    /// <summary>Derived: releasing a seat naturally reopens availability.</summary>
    public bool IsSoldOut => Capacity is not null && AvailableSlots == 0;

    private bool HasActiveReservations => _allocations.Any(allocation => allocation.IsReserved);

    private bool IsTerminal => Status == DinnerStatus.Cancelled || Status == DinnerStatus.Completed;

    /// <summary>US-DIN-01: a draft references a menu version; the remaining fields are set incrementally.</summary>
    public static Dinner Draft(
        HostId hostId,
        DinnerTitle title,
        DinnerDescription description,
        MenuRef menuRef,
        DateTime utcNow)
    {
        var dinner = new Dinner(
            DinnerId.CreateUnique(), hostId, DinnerStatus.Draft, title, description, menuRef,
            null, null, null, null, null, null, null,
            [], [], [], [], version: 1, utcNow, null, utcNow);

        dinner.Raise(new DinnerDrafted(
            dinner.Id.Value, hostId.Value, title.Value, menuRef.MenuId, utcNow));
        return dinner;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static Dinner Rehydrate(
        DinnerId id,
        HostId hostId,
        DinnerStatus status,
        DinnerTitle title,
        DinnerDescription description,
        MenuRef menuRef,
        MenuSnapshot? menuSnapshot,
        DinnerSchedule? schedule,
        Venue? venue,
        Capacity? capacity,
        Pricing? pricing,
        BookingPolicy? bookingPolicy,
        CancellationPolicy? cancellationPolicy,
        IEnumerable<string> houseRules,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<CuisineTag> cuisineTags,
        IEnumerable<SeatAllocation> allocations,
        int version,
        DateTime createdAtUtc,
        DateTime? publishedAtUtc,
        DateTime updatedAtUtc) =>
        new(id, hostId, status, title, description, menuRef, menuSnapshot, schedule, venue,
            capacity, pricing, bookingPolicy, cancellationPolicy, houseRules, dietaryTags,
            cuisineTags, allocations, version, createdAtUtc, publishedAtUtc, updatedAtUtc);

    /// <summary>I-DIN-7: venue is frozen while any RESERVED allocation exists.</summary>
    public ErrorOr<Success> SetVenue(Venue venue, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var editable = EnsureEditable();
        if (editable.IsError)
        {
            return editable.Errors;
        }

        var frozen = EnsureNoActiveReservations();
        if (frozen.IsError)
        {
            return frozen.Errors;
        }

        var publicArea = PublicAreaCalculator.From(
            venue.Address, venue.Location, venue.PublicArea.RadiusMeters);
        if (publicArea.IsError)
        {
            return publicArea.Errors;
        }

        Venue = VenueVo.Create(venue.Address, venue.Location, publicArea.Value, venue.AccessNotes);

        BumpVersion(utcNow);
        Raise(new DinnerVenueSet(
            Id.Value, Venue.PublicArea.Locality, Venue.PublicArea.RadiusMeters, utcNow));
        return Result.Success;
    }

    /// <summary>I-DIN-7/I-DIN-8: schedule is frozen while any RESERVED allocation exists.</summary>
    public ErrorOr<Success> SetSchedule(DinnerSchedule schedule, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var editable = EnsureEditable();
        if (editable.IsError)
        {
            return editable.Errors;
        }

        var frozen = EnsureNoActiveReservations();
        if (frozen.IsError)
        {
            return frozen.Errors;
        }

        Schedule = schedule;
        BumpVersion(utcNow);
        Raise(new DinnerScheduleSet(
            Id.Value,
            schedule.StartAtUtc,
            schedule.EndAtUtc,
            schedule.TimeZone,
            schedule.BookingClosesAtUtc,
            utcNow));
        return Result.Success;
    }

    /// <summary>
    /// I-DIN-6/I-DIN-9: capacity cannot drop below reserved slots; a price change bumps
    /// pricingVersion so stale reservations are rejected.
    /// </summary>
    public ErrorOr<Success> SetCapacityAndPrice(Capacity capacity, Money price, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var editable = EnsureEditable();
        if (editable.IsError)
        {
            return editable.Errors;
        }

        var coversReservations = EnsureCapacityCoversReservations(capacity);
        if (coversReservations.IsError)
        {
            return coversReservations.Errors;
        }

        Capacity = capacity;

        if (Pricing is null)
        {
            Pricing = PricingVo.Create(price);
        }
        else
        {
            var changed = Pricing.ChangePrice(price);
            if (changed.IsError)
            {
                return changed.Errors;
            }

            Pricing = changed.Value;
        }

        BumpVersion(utcNow);
        Raise(new DinnerCapacityAndPriceSet(
            Id.Value,
            capacity.TotalSlots,
            capacity.MinSlotsPerBooking,
            capacity.MaxSlotsPerBooking,
            Pricing.PricePerSlot.Amount,
            Pricing.PricePerSlot.Currency,
            Pricing.PricingVersion,
            utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> SetPolicies(
        BookingPolicy bookingPolicy,
        CancellationPolicy cancellationPolicy,
        IEnumerable<string> houseRules,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<CuisineTag> cuisineTags,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var editable = EnsureEditable();
        if (editable.IsError)
        {
            return editable.Errors;
        }

        BookingPolicy = bookingPolicy;
        CancellationPolicy = cancellationPolicy;
        _houseRules.Clear();
        _houseRules.AddRange(houseRules.Select(rule => rule.Trim()).Where(rule => rule.Length > 0));
        _dietaryTags.Clear();
        _dietaryTags.AddRange(dietaryTags);
        _cuisineTags.Clear();
        _cuisineTags.AddRange(cuisineTags);

        BumpVersion(utcNow);
        Raise(new DinnerPoliciesSet(
            Id.Value, bookingPolicy.Mode.Name, cancellationPolicy.Type.Name, utcNow));
        return Result.Success;
    }

    /// <summary>
    /// I-DIN-5/I-DIN-10: publishes only when every guard passes, then freezes the snapshot.
    /// <paramref name="menuIsActive"/> comes from the Menu ACL; the snapshot itself is a local copy.
    /// </summary>
    public ErrorOr<Success> Publish(MenuSnapshot snapshot, bool menuIsActive, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        if (Status != DinnerStatus.Draft)
        {
            return Errors.Dinner.NotDraft;
        }

        var publishable = DinnerPublicationPolicy.EnsurePublishable(
            Schedule, Venue, Capacity, Pricing, snapshot, menuIsActive, utcNow);
        if (publishable.IsError)
        {
            return publishable.Errors;
        }

        if (BookingPolicy is null)
        {
            var bookingPolicy = BookingPolicyVo.Create(BookingMode.Instant);
            if (bookingPolicy.IsError)
            {
                return bookingPolicy.Errors;
            }

            BookingPolicy = bookingPolicy.Value;
        }

        if (CancellationPolicy is null)
        {
            var cancellationPolicy = CancellationPolicyVo.Create(CancellationPolicyType.Moderate, 48);
            if (cancellationPolicy.IsError)
            {
                return cancellationPolicy.Errors;
            }

            CancellationPolicy = cancellationPolicy.Value;
        }

        MenuSnapshot = snapshot;
        Status = DinnerStatus.Published;
        PublishedAtUtc = utcNow;
        BumpVersion(utcNow);

        // Public projection only — no exact address or point leaves the context.
        Raise(new DinnerPublished(
            Id.Value,
            HostId.Value,
            MenuRef.MenuId,
            Title.Value,
            Venue!.PublicArea.Locality,
            Venue.PublicArea.ApproximatePoint.Latitude,
            Venue.PublicArea.ApproximatePoint.Longitude,
            Venue.PublicArea.RadiusMeters,
            Schedule!.StartAtUtc,
            Schedule.EndAtUtc,
            Schedule.TimeZone,
            Capacity!.TotalSlots,
            AvailableSlots,
            Pricing!.PricePerSlot.Amount,
            Pricing.PricePerSlot.Currency,
            Pricing.PricingVersion,
            BookingPolicy.Mode.Name,
            CancellationPolicy.Type.Name,
            utcNow));
        return Result.Success;
    }

    /// <summary>
    /// I-DIN-6/I-DIN-8: public fields stay editable, but capacity cannot fall below reserved
    /// slots and a price change bumps the version. Schedule and venue are not touched here.
    /// </summary>
    public ErrorOr<Success> ChangeDetails(
        DinnerTitle? title,
        DinnerDescription? description,
        Capacity? capacity,
        Money? newPrice,
        IEnumerable<string>? houseRules,
        IEnumerable<DietaryTag>? dietaryTags,
        IEnumerable<CuisineTag>? cuisineTags,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var editable = EnsureEditable();
        if (editable.IsError)
        {
            return editable.Errors;
        }

        if (title is not null)
        {
            Title = title;
        }

        if (description is not null)
        {
            Description = description;
        }

        if (capacity is not null)
        {
            var coversReservations = EnsureCapacityCoversReservations(capacity);
            if (coversReservations.IsError)
            {
                return coversReservations.Errors;
            }

            Capacity = capacity;
        }

        if (newPrice is not null)
        {
            if (Pricing is null)
            {
                return Errors.Dinner.Required("Pricing");
            }

            var changed = Pricing.ChangePrice(newPrice);
            if (changed.IsError)
            {
                return changed.Errors;
            }

            Pricing = changed.Value;
        }

        if (houseRules is not null)
        {
            _houseRules.Clear();
            _houseRules.AddRange(houseRules.Select(rule => rule.Trim()).Where(rule => rule.Length > 0));
        }

        if (dietaryTags is not null)
        {
            _dietaryTags.Clear();
            _dietaryTags.AddRange(dietaryTags);
        }

        if (cuisineTags is not null)
        {
            _cuisineTags.Clear();
            _cuisineTags.AddRange(cuisineTags);
        }

        BumpVersion(utcNow);
        Raise(new DinnerDetailsChanged(
            Id.Value, Title.Value, Description.Value, Capacity?.TotalSlots ?? 0,
            Pricing?.PricingVersion ?? 0, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> CloseBooking(Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        if (Status != DinnerStatus.Published)
        {
            return Errors.Dinner.NotPublished;
        }

        Status = DinnerStatus.BookingClosed;
        BumpVersion(utcNow);
        Raise(new DinnerBookingClosed(Id.Value, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> ReopenBooking(Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        if (Status != DinnerStatus.BookingClosed)
        {
            return Errors.Dinner.NotClosed;
        }

        Status = DinnerStatus.Published;
        BumpVersion(utcNow);
        Raise(new DinnerBookingReopened(Id.Value, utcNow));
        return Result.Success;
    }

    /// <summary>
    /// Saga participant. Returns null on success, otherwise the reason to publish in
    /// SeatsReservationRejected. Duplicate delivery for a bookingId is a no-op (I-DIN-2).
    /// </summary>
    public ReservationRejectionReason? ReserveSeats(
        BookingId bookingId,
        GuestId guestId,
        int slots,
        int expectedPricingVersion,
        DateTime utcNow)
    {
        if (IsTerminal)
        {
            return Reject(bookingId, ReservationRejectionReason.DinnerNotAvailable, utcNow);
        }

        if (Status != DinnerStatus.Published || Schedule is null || utcNow >= Schedule.BookingClosesAtUtc)
        {
            return Reject(bookingId, ReservationRejectionReason.BookingClosed, utcNow);
        }

        if (guestId.Value == HostId.Value)
        {
            return Reject(bookingId, ReservationRejectionReason.DinnerNotAvailable, utcNow);
        }

        if (Pricing is null || expectedPricingVersion != Pricing.PricingVersion)
        {
            return Reject(bookingId, ReservationRejectionReason.PriceChanged, utcNow);
        }

        if (Capacity is null ||
            slots < Capacity.MinSlotsPerBooking || slots > Capacity.MaxSlotsPerBooking)
        {
            return Reject(bookingId, ReservationRejectionReason.DinnerNotAvailable, utcNow);
        }

        // I-DIN-2: at most one RESERVED allocation per bookingId and per guestId.
        if (_allocations.Any(allocation => allocation.IsReserved && allocation.BookingId == bookingId))
        {
            return null;
        }

        if (_allocations.Any(allocation => allocation.IsReserved && allocation.GuestId == guestId))
        {
            return Reject(bookingId, ReservationRejectionReason.DinnerNotAvailable, utcNow);
        }

        // I-DIN-1: the core no-oversell guard.
        if (ReservedSlots + slots > Capacity.TotalSlots)
        {
            return Reject(bookingId, ReservationRejectionReason.SoldOut, utcNow);
        }

        var allocation = SeatAllocation.Reserve(bookingId, guestId, slots, utcNow);
        _allocations.Add(allocation);

        BumpVersion(utcNow);
        Raise(new SeatsReserved(
            Id.Value,
            bookingId.Value,
            guestId.Value,
            slots,
            AvailableSlots,
            Pricing.PricingVersion,
            BookingPolicy?.Mode.Name ?? BookingMode.Instant.Name,
            utcNow));
        return null;
    }

    /// <summary>Idempotent by bookingId; releasing reopens availability for search.</summary>
    public void ReleaseSeats(BookingId bookingId, DateTime utcNow)
    {
        var allocation = _allocations.SingleOrDefault(candidate =>
            candidate.IsReserved && candidate.BookingId == bookingId);

        if (allocation is null || !allocation.Release(utcNow))
        {
            return;
        }

        BumpVersion(utcNow);
        Raise(new SeatsReleased(Id.Value, bookingId.Value, allocation.Slots, AvailableSlots, utcNow));
    }

    /// <summary>I-DIN-11: COMPLETED and CANCELLED are terminal.</summary>
    public ErrorOr<Success> Cancel(string reason, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var notTerminal = EnsureNotTerminal();
        if (notTerminal.IsError)
        {
            return notTerminal.Errors;
        }

        Status = DinnerStatus.Cancelled;
        BumpVersion(utcNow);
        Raise(new DinnerCancelled(Id.Value, reason ?? string.Empty, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> Complete(DateTime utcNow, Guid actorId)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        if (Status != DinnerStatus.Published && Status != DinnerStatus.BookingClosed)
        {
            return Errors.Dinner.NotCompletable;
        }

        Status = DinnerStatus.Completed;
        BumpVersion(utcNow);
        Raise(new DinnerCompleted(Id.Value, utcNow, utcNow));
        return Result.Success;
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private ReservationRejectionReason Reject(
        BookingId bookingId,
        ReservationRejectionReason reason,
        DateTime utcNow)
    {
        Raise(new SeatsReservationRejected(Id.Value, bookingId.Value, reason, utcNow));
        return reason;
    }

    private ErrorOr<Success> EnsureOwner(Guid actorId)
    {
        if (actorId != HostId.Value)
        {
            return Errors.Dinner.NotOwner;
        }

        return Result.Success;
    }

    private ErrorOr<Success> EnsureNotTerminal()
    {
        if (IsTerminal)
        {
            return Errors.Dinner.Terminal;
        }

        return Result.Success;
    }

    private ErrorOr<Success> EnsureEditable() => EnsureNotTerminal();

    private ErrorOr<Success> EnsureNoActiveReservations()
    {
        if (HasActiveReservations)
        {
            return Errors.Dinner.Invalid(
                "Dinner schedule",
                "DINNER_SCHEDULE_FROZEN: cancel the dinner instead of moving it (I-DIN-7).");
        }

        return Result.Success;
    }

    private ErrorOr<Success> EnsureCapacityCoversReservations(Capacity capacity)
    {
        if (capacity.TotalSlots < ReservedSlots)
        {
            return Errors.Dinner.Invalid(
                "Capacity",
                "CAPACITY_BELOW_RESERVED: totalSlots cannot drop below reservedSlots (I-DIN-6).");
        }

        return Result.Success;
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
