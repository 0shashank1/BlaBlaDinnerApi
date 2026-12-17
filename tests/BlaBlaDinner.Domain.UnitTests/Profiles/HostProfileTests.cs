using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Profiles;

public class HostProfileTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_InitializesProfile()
    {
        var userId = Guid.NewGuid();
        var profile = HostProfile.Create(HostId.Create(userId).Value, userId, DisplayName.Create("Host").Value, Now).Value;

        Assert.Equal(userId, profile.UserId);
        Assert.Equal(ProfileStatus.Active, profile.Status);
        Assert.Equal(VerificationStatus.Unverified, profile.Verification.Status);
        Assert.Equal(RatingSnapshot.Empty, profile.RatingSnapshot);
        var evt = Assert.IsType<HostProfileCreated>(Assert.Single(profile.DomainEvents));
        Assert.Equal(userId, evt.UserId);
    }

    [Fact]
    public void Update_ByOwner_UpdatesFieldsAndRaisesEvent()
    {
        var userId = Guid.NewGuid();
        var profile = CreateProfile(userId);

        var result = profile.Update(
            DisplayName.Create("Chef").Value,
            Bio.Create("Cook").Value,
            PhotoUrl.Create("https://photo"),
            new[] { LanguageCode.Create("en").Value, LanguageCode.Create("hi").Value },
            new[] { CuisineTag.Create("italian").Value },
            HomeBase.Create("Mumbai", "MH", "IN").Value,
            actorId: userId,
            utcNow: Now);

        Assert.False(result.IsError);
        Assert.Equal("Chef", profile.DisplayName.Value);
        Assert.Equal(2, profile.Languages.Count);
        Assert.Single(profile.CuisineSpecialties);
        Assert.Equal("ITALIAN", profile.CuisineSpecialties[0].Value);
        Assert.Contains(profile.DomainEvents, e => e is HostProfileUpdated);
    }

    [Fact]
    public void Update_ByNonOwner_ReturnsError()
    {
        var profile = CreateProfile(Guid.NewGuid());

        var result = profile.Update(
            DisplayName.Create("Chef").Value,
            Bio.Empty,
            PhotoUrl.Create(null),
            Array.Empty<LanguageCode>(),
            Array.Empty<CuisineTag>(),
            HomeBase.Unknown,
            actorId: Guid.NewGuid(),
            utcNow: Now);

        Assert.True(result.IsError);
        Assert.Equal("Profile.NotOwner", result.FirstError.Code);
    }

    [Fact]
    public void Verify_WithAdminId_SetsVerifiedStateAndEvent()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var adminId = Guid.NewGuid();

        var result = profile.Verify(adminId, Now);

        Assert.False(result.IsError);
        Assert.Equal(VerificationStatus.Verified, profile.Verification.Status);
        Assert.Equal(adminId, profile.Verification.VerifiedBy);
        Assert.Equal(Now, profile.Verification.VerifiedAtUtc);
        Assert.Contains(profile.DomainEvents, e => e is HostVerified);
    }

    [Fact]
    public void Verify_EmptyAdminId_ReturnsError()
    {
        var profile = CreateProfile(Guid.NewGuid());

        var result = profile.Verify(Guid.Empty, Now);

        Assert.True(result.IsError);
        Assert.Equal("Profile.Required", result.FirstError.Code);
    }

    [Fact]
    public void RevokeVerification_SetsRevokedStateAndEvent()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var adminId = Guid.NewGuid();
        profile.Verify(adminId, Now);

        var result = profile.RevokeVerification(adminId, Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(VerificationStatus.Revoked, profile.Verification.Status);
        Assert.Null(profile.Verification.VerifiedAtUtc);
        Assert.Contains(profile.DomainEvents, e => e is HostVerificationRevoked);
    }

    [Fact]
    public void ApplyRatingSnapshot_UpdatesOnlyWhenChanged()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var snapshot = RatingSnapshot.Create(4.2m, 5).Value;

        profile.ApplyRatingSnapshot(snapshot, Now);
        var version = profile.Version;
        profile.ApplyRatingSnapshot(snapshot, Now.AddMinutes(1));

        Assert.Equal(snapshot, profile.RatingSnapshot);
        Assert.Equal(version, profile.Version);
    }

    private static HostProfile CreateProfile(Guid userId) =>
        HostProfile.Create(HostId.Create(userId).Value, userId, DisplayName.Create("Host").Value, Now).Value;
}
