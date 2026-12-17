using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Enums;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Profiles;

public class GuestProfileTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_InitializesProfile()
    {
        var userId = Guid.NewGuid();
        var profile = GuestProfile.Create(GuestId.Create(userId).Value, userId, DisplayName.Create("Alex").Value, Now).Value;

        Assert.Equal(userId, profile.UserId);
        Assert.Equal("Alex", profile.DisplayName.Value);
        Assert.Equal(ProfileStatus.Active, profile.Status);
        Assert.Equal(0, profile.Reliability.CompletedBookings);
        Assert.Equal(RatingSnapshot.Empty, profile.RatingSnapshot);
        var evt = Assert.IsType<GuestProfileCreated>(Assert.Single(profile.DomainEvents));
        Assert.Equal(userId, evt.UserId);
    }

    [Fact]
    public void Update_ByOwner_UpdatesFieldsAndRaisesEvent()
    {
        var userId = Guid.NewGuid();
        var profile = CreateProfile(userId);

        var result = profile.Update(
            DisplayName.Create("New Name").Value,
            Bio.Create("Bio").Value,
            PhotoUrl.Create("https://img"),
            HomeBase.Create("Pune", "MH", "IN").Value,
            new[] { DietaryTag.Vegetarian, DietaryTag.GlutenFree },
            new[] { Allergen.Nuts },
            actorId: userId,
            utcNow: Now);

        Assert.False(result.IsError);
        Assert.Equal("New Name", profile.DisplayName.Value);
        Assert.Equal("Bio", profile.Bio.Value);
        Assert.Equal("https://img", profile.PhotoUrl.Value);
        Assert.Equal("Pune", profile.HomeBase.City);
        Assert.Equal(2, profile.DietaryPreferences.Count);
        Assert.Single(profile.Allergies);
        Assert.Contains(profile.DomainEvents, e => e is GuestProfileUpdated);
    }

    [Fact]
    public void Update_ByNonOwner_ReturnsError()
    {
        var profile = CreateProfile(Guid.NewGuid());

        var result = profile.Update(
            DisplayName.Create("New").Value,
            Bio.Empty,
            PhotoUrl.Create(null),
            HomeBase.Unknown,
            Array.Empty<DietaryTag>(),
            Array.Empty<Allergen>(),
            actorId: Guid.NewGuid(),
            utcNow: Now);

        Assert.True(result.IsError);
        Assert.Equal("Profile.NotOwner", result.FirstError.Code);
    }

    [Fact]
    public void ApplyReliabilityEvent_RecordsCompletionAndIsIdempotentPerBooking()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var bookingId = Guid.NewGuid();

        var first = profile.ApplyReliabilityEvent(ReliabilityEventType.BookingCompleted, bookingId, Now);
        var duplicate = profile.ApplyReliabilityEvent(ReliabilityEventType.BookingCompleted, bookingId, Now);

        Assert.False(first.IsError);
        Assert.False(duplicate.IsError);
        Assert.Equal(1, profile.Reliability.CompletedBookings);
        Assert.Single(profile.DomainEvents.OfType<GuestReliabilityUpdated>());
    }

    [Fact]
    public void ApplyReliabilityEvent_TracksLateCancellationAndNoShow()
    {
        var profile = CreateProfile(Guid.NewGuid());

        profile.ApplyReliabilityEvent(ReliabilityEventType.BookingCancelledByGuestLate, Guid.NewGuid(), Now);
        profile.ApplyReliabilityEvent(ReliabilityEventType.NoShowRecorded, Guid.NewGuid(), Now);

        Assert.Equal(1, profile.Reliability.LateCancellations);
        Assert.Equal(1, profile.Reliability.NoShows);
    }

    [Fact]
    public void ApplyReliabilityEvent_EmptyBookingId_ReturnsError()
    {
        var profile = CreateProfile(Guid.NewGuid());

        var result = profile.ApplyReliabilityEvent(ReliabilityEventType.BookingCompleted, Guid.Empty, Now);

        Assert.True(result.IsError);
        Assert.Equal("Profile.Required", result.FirstError.Code);
    }

    [Fact]
    public void ApplyRatingSnapshot_UpdatesOnlyWhenChanged()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var snapshot = RatingSnapshot.Create(4.5m, 3).Value;

        profile.ApplyRatingSnapshot(snapshot, Now);
        var versionAfterFirst = profile.Version;
        profile.ApplyRatingSnapshot(snapshot, Now.AddMinutes(1));

        Assert.Equal(snapshot, profile.RatingSnapshot);
        Assert.Equal(versionAfterFirst, profile.Version);
    }

    private static GuestProfile CreateProfile(Guid userId) =>
        GuestProfile.Create(GuestId.Create(userId).Value, userId, DisplayName.Create("Alex").Value, Now).Value;
}
