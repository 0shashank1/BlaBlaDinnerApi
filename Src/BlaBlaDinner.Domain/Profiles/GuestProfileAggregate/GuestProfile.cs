using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Profiles.Events;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Enums;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;

/// <summary>
/// Public identity, food preferences and reliability of a guest (I-PRF-G1..G5).
/// Created reactively from UserRegistered (P01). Reliability counters are updated by booking
/// events (P18) and are strictly idempotent per bookingId because delivery is at-least-once.
/// </summary>
public sealed class GuestProfile : AggregateRoot<GuestId>
{
    private readonly List<DietaryTag> _dietaryPreferences = [];
    private readonly List<Allergen> _allergies = [];
    private readonly HashSet<Guid> _processedReliabilityBookingIds = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private GuestProfile() { }

    private GuestProfile(
        GuestId id,
        Guid userId,
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        HomeBase homeBase,
        IEnumerable<DietaryTag> dietaryPreferences,
        IEnumerable<Allergen> allergies,
        ReliabilityStats reliability,
        RatingSnapshot ratingSnapshot,
        ProfileStatus status,
        IEnumerable<Guid> processedReliabilityBookingIds,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        UserId = userId;
        DisplayName = displayName;
        Bio = bio;
        PhotoUrl = photoUrl;
        HomeBase = homeBase;
        _dietaryPreferences.AddRange(dietaryPreferences);
        _allergies.AddRange(allergies);
        Reliability = reliability;
        RatingSnapshot = ratingSnapshot;
        Status = status;
        foreach (var processedBookingId in processedReliabilityBookingIds)
        {
            _processedReliabilityBookingIds.Add(processedBookingId);
        }
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid UserId { get; private set; }
    public DisplayName DisplayName { get; private set; } = default!;
    public Bio Bio { get; private set; } = default!;
    public PhotoUrl PhotoUrl { get; private set; } = default!;
    public HomeBase HomeBase { get; private set; } = default!;
    public ReliabilityStats Reliability { get; private set; } = default!;
    public RatingSnapshot RatingSnapshot { get; private set; } = default!;
    public ProfileStatus Status { get; private set; } = default!;
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<DietaryTag> DietaryPreferences => _dietaryPreferences.AsReadOnly();
    public IReadOnlyList<Allergen> Allergies => _allergies.AsReadOnly();
    public IReadOnlyCollection<Guid> ProcessedReliabilityBookingIds => _processedReliabilityBookingIds;
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>I-PRF-G1: exactly one profile per user; id equals the user id.</summary>
    public static ErrorOr<GuestProfile> Create(GuestId guestId, Guid userId, DisplayName displayName, DateTime utcNow)
    {
        var profile = new GuestProfile(
            guestId,
            userId,
            displayName,
            Bio.Empty,
            PhotoUrl.Create(null),
            HomeBase.Unknown,
            [],
            [],
            ReliabilityStats.Empty,
            RatingSnapshot.Empty,
            ProfileStatus.Active,
            [],
            version: 1,
            utcNow,
            utcNow);

        profile.Raise(new GuestProfileCreated(guestId.Value, userId, displayName.Value, utcNow));
        return profile;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static GuestProfile Rehydrate(
        GuestId id,
        Guid userId,
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        HomeBase homeBase,
        IEnumerable<DietaryTag> dietaryPreferences,
        IEnumerable<Allergen> allergies,
        ReliabilityStats reliability,
        RatingSnapshot ratingSnapshot,
        ProfileStatus status,
        IEnumerable<Guid> processedReliabilityBookingIds,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, userId, displayName, bio, photoUrl, homeBase, dietaryPreferences, allergies,
            reliability, ratingSnapshot, status, processedReliabilityBookingIds, version,
            createdAtUtc, updatedAtUtc);

    /// <summary>I-PRF-G4: only the owning user may edit profile fields.</summary>
    public ErrorOr<Success> Update(
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        HomeBase homeBase,
        IEnumerable<DietaryTag> dietaryPreferences,
        IEnumerable<Allergen> allergies,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        DisplayName = displayName;
        Bio = bio;
        PhotoUrl = photoUrl;
        HomeBase = homeBase;
        _dietaryPreferences.Clear();
        _dietaryPreferences.AddRange(dietaryPreferences);
        _allergies.Clear();
        _allergies.AddRange(allergies);

        BumpVersion(utcNow);
        Raise(new GuestProfileUpdated(Id.Value, utcNow));
        return Result.Success;
    }

    /// <summary>
    /// I-PRF-G2/G3: applies a booking reliability event at most once per bookingId. Duplicate
    /// deliveries of BookingCompleted / BookingCancelledByGuest(late) / NoShowRecorded are no-ops.
    /// </summary>
    public ErrorOr<Success> ApplyReliabilityEvent(ReliabilityEventType type, Guid bookingId, DateTime utcNow)
    {
        if (bookingId == Guid.Empty)
        {
            return Errors.Profile.Required("Booking id");
        }

        ErrorOr<ReliabilityStats> updated = type switch
        {
            ReliabilityEventType.BookingCompleted => Reliability.RecordCompleted(),
            ReliabilityEventType.BookingCancelledByGuestLate => Reliability.RecordLateCancellation(),
            ReliabilityEventType.NoShowRecorded => Reliability.RecordNoShow(),
            _ => Errors.Profile.UnknownReliabilityEvent
        };

        if (updated.IsError)
        {
            return updated.Errors;
        }

        if (!_processedReliabilityBookingIds.Add(bookingId))
        {
            return Result.Success;
        }

        Reliability = updated.Value;
        BumpVersion(utcNow);
        Raise(new GuestReliabilityUpdated(
            Id.Value,
            Reliability.CompletedBookings,
            Reliability.LateCancellations,
            Reliability.NoShows,
            utcNow));
        return Result.Success;
    }

    /// <summary>
    /// I-PRF-G5: only the authoritative RatingSummaryUpdated event may refresh this snapshot.
    /// </summary>
    public void ApplyRatingSnapshot(RatingSnapshot snapshot, DateTime utcNow)
    {
        if (RatingSnapshot == snapshot)
        {
            return;
        }

        RatingSnapshot = snapshot;
        BumpVersion(utcNow);
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private ErrorOr<Success> EnsureOwner(Guid actorId)
    {
        if (actorId != UserId)
        {
            return Errors.Profile.NotOwner;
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
