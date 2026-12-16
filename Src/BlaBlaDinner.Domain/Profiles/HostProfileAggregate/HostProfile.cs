using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Profiles.Events;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;

namespace BlaBlaDinner.Domain.Profiles.HostProfileAggregate;

/// <summary>
/// Public identity and reputation of a host (I-PRF-H1..H5). Created reactively from HostRoleGranted
/// (P02). The rating snapshot is denormalised from RatingSummaryUpdated (P16) and is read-only to
/// the profile's own commands. No child entities.
/// </summary>
public sealed class HostProfile : AggregateRoot<HostId>
{
    private readonly List<LanguageCode> _languages = [];
    private readonly List<CuisineTag> _cuisineSpecialties = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private HostProfile() { }

    private HostProfile(
        HostId id,
        Guid userId,
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        IEnumerable<LanguageCode> languages,
        IEnumerable<CuisineTag> cuisineSpecialties,
        HomeBase homeBase,
        Verification verification,
        RatingSnapshot ratingSnapshot,
        ProfileStatus status,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        UserId = userId;
        DisplayName = displayName;
        Bio = bio;
        PhotoUrl = photoUrl;
        _languages.AddRange(languages);
        _cuisineSpecialties.AddRange(cuisineSpecialties);
        HomeBase = homeBase;
        Verification = verification;
        RatingSnapshot = ratingSnapshot;
        Status = status;
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid UserId { get; private set; }
    public DisplayName DisplayName { get; private set; } = default!;
    public Bio Bio { get; private set; } = default!;
    public PhotoUrl PhotoUrl { get; private set; } = default!;
    public HomeBase HomeBase { get; private set; } = default!;
    public Verification Verification { get; private set; } = default!;
    public RatingSnapshot RatingSnapshot { get; private set; } = default!;
    public ProfileStatus Status { get; private set; } = default!;
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<LanguageCode> Languages => _languages.AsReadOnly();
    public IReadOnlyList<CuisineTag> CuisineSpecialties => _cuisineSpecialties.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>I-PRF-H1: exactly one profile per user; id equals the user id.</summary>
    public static HostProfile Create(HostId hostId, Guid userId, DisplayName displayName, DateTime utcNow)
    {
        var profile = new HostProfile(
            hostId,
            userId,
            displayName,
            Bio.Create(null),
            PhotoUrl.Create(null),
            [],
            [],
            HomeBase.Create("Unknown", null, "IN"),
            Verification.Unverified,
            RatingSnapshot.Empty,
            ProfileStatus.Active,
            version: 1,
            utcNow,
            utcNow);

        profile.Raise(new HostProfileCreated(hostId.Value, userId, displayName.Value, utcNow));
        return profile;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static HostProfile Rehydrate(
        HostId id,
        Guid userId,
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        IEnumerable<LanguageCode> languages,
        IEnumerable<CuisineTag> cuisineSpecialties,
        HomeBase homeBase,
        Verification verification,
        RatingSnapshot ratingSnapshot,
        ProfileStatus status,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, userId, displayName, bio, photoUrl, languages, cuisineSpecialties, homeBase,
            verification, ratingSnapshot, status, version, createdAtUtc, updatedAtUtc);

    /// <summary>I-PRF-H4: only the owning user may edit public profile fields.</summary>
    public void Update(
        DisplayName displayName,
        Bio bio,
        PhotoUrl photoUrl,
        IEnumerable<LanguageCode> languages,
        IEnumerable<CuisineTag> cuisineSpecialties,
        HomeBase homeBase,
        Guid actorId,
        DateTime utcNow)
    {
        EnsureOwner(actorId);

        DisplayName = displayName;
        Bio = bio;
        PhotoUrl = photoUrl;
        HomeBase = homeBase;
        _languages.Clear();
        _languages.AddRange(languages);
        _cuisineSpecialties.Clear();
        _cuisineSpecialties.AddRange(cuisineSpecialties);

        BumpVersion(utcNow);
        Raise(new HostProfileUpdated(Id.Value, utcNow));
    }

    /// <summary>I-PRF-H2: verification is an Admin action, not something the host can self-grant.</summary>
    public void Verify(Guid adminId, DateTime utcNow)
    {
        if (Verification.Status == VerificationStatus.Verified)
        {
            return;
        }

        Verification = Verification.Verify(adminId, utcNow);
        BumpVersion(utcNow);
        Raise(new HostVerified(Id.Value, adminId, utcNow));
    }

    public void RevokeVerification(Guid adminId, DateTime utcNow)
    {
        if (Verification.Status == VerificationStatus.Unverified)
        {
            return;
        }

        Verification = Verification.Revoke(adminId);
        BumpVersion(utcNow);
        Raise(new HostVerificationRevoked(Id.Value, adminId, utcNow));
    }

    /// <summary>
    /// I-PRF-H3/I-PRF-H5: only the authoritative RatingSummaryUpdated event may refresh this snapshot.
    /// No new domain event is raised — this is a denormalisation, not a profile fact.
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

    private void EnsureOwner(Guid actorId)
    {
        if (actorId != UserId)
        {
            throw new InvalidOperationException("Only the owning user may update this profile.");
        }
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
