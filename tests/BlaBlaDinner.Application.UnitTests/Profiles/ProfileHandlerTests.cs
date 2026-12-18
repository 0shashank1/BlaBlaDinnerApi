using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;
using BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;
using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Application.Profiles.Queries.GetGuestProfile;
using BlaBlaDinner.Application.Profiles.Queries.GetHostPublicProfile;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Moq;

namespace BlaBlaDinner.Application.UnitTests.Profiles;

public class ProfileHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task UpsertGuestProfile_ReplacesFieldsAndSavesExpectedVersion()
    {
        var userId = UserId.CreateUnique();
        var profile = GuestProfile.Create(
            GuestId.Rehydrate(userId.Value),
            userId.Value,
            DisplayName.Create("Old Name").Value,
            Now).Value;
        var guestProfiles = new Mock<IGuestProfileRepository>();
        guestProfiles.Setup(x => x.FindByIdAsync(It.IsAny<GuestId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var unitOfWork = CreateUnitOfWork();

        var handler = new UpsertGuestProfileCommandHandler(
            guestProfiles.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new UpsertGuestProfileCommand(
                userId,
                "New Name",
                "Hello",
                ["VEGETARIAN"],
                ["PEANUTS"],
                new HomeBaseCommand("Hyderabad", "Telangana", "IN")),
            CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal("New Name", result.Value.DisplayName.Value);
        Assert.Equal("Hello", result.Value.Bio.Value);
        Assert.Equal("Hyderabad", result.Value.HomeBase.City);
        Assert.Equal(new[] { "VEGETARIAN" }, result.Value.DietaryPreferences.Select(value => value.Name));
        Assert.Equal(new[] { "PEANUTS" }, result.Value.Allergies.Select(value => value.Name));
        guestProfiles.Verify(
            x => x.SaveAsync(profile, 1, It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetGuestProfile_WhenMissing_ReturnsProfileNotFound()
    {
        var guestProfiles = new Mock<IGuestProfileRepository>();
        guestProfiles.Setup(x => x.FindByIdAsync(It.IsAny<GuestId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GuestProfile?)null);

        var handler = new GetGuestProfileQueryHandler(guestProfiles.Object);

        var result = await handler.Handle(
            new GetGuestProfileQuery(UserId.CreateUnique()),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Profile.NotFound", result.FirstError.Code);
    }

    [Fact]
    public async Task UpsertHostProfile_WhenMissing_CreatesProfile()
    {
        var userId = UserId.CreateUnique();
        HostProfile? added = null;
        var hostProfiles = new Mock<IHostProfileRepository>();
        hostProfiles.Setup(x => x.FindByIdAsync(It.IsAny<HostId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((HostProfile?)null);
        hostProfiles.Setup(x => x.AddAsync(It.IsAny<HostProfile>(), It.IsAny<CancellationToken>()))
            .Callback<HostProfile, CancellationToken>((profile, _) => added = profile)
            .Returns(Task.CompletedTask);
        var unitOfWork = CreateUnitOfWork();

        var handler = new UpsertHostProfileCommandHandler(
            hostProfiles.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new UpsertHostProfileCommand(
                userId,
                "Asha Rao",
                "I cook on Sundays.",
                ["en-IN", "te-IN"],
                ["HYDERABADI"],
                new HomeBaseCommand("Hyderabad", "Telangana", "IN")),
            CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}")));
        Assert.NotNull(added);
        Assert.Equal(userId.Value, result.Value.Id.Value);
        Assert.Equal("Asha Rao", result.Value.DisplayName.Value);
        Assert.Equal(new[] { "en-in", "te-in" }, result.Value.Languages.Select(value => value.Value));
        Assert.Equal(new[] { "HYDERABADI" }, result.Value.CuisineSpecialties.Select(value => value.Value));
        Assert.Equal("UNVERIFIED", result.Value.Verification.Status.Name);
        Assert.Equal(2, result.Value.Version);
        hostProfiles.Verify(x => x.AddAsync(It.IsAny<HostProfile>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpsertHostProfile_WithInvalidLanguage_ReturnsValidationError()
    {
        var hostProfiles = new Mock<IHostProfileRepository>();
        var handler = new UpsertHostProfileCommandHandler(
            hostProfiles.Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new UpsertHostProfileCommand(
                UserId.CreateUnique(),
                "Asha Rao",
                null,
                ["english"],
                null,
                null),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Profile.Invalid", result.FirstError.Code);
        hostProfiles.Verify(x => x.FindByIdAsync(It.IsAny<HostId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetHostPublicProfile_ReturnsHostProfile()
    {
        var hostId = Guid.CreateVersion7();
        var profile = HostProfile.Create(
            HostId.Rehydrate(hostId),
            hostId,
            DisplayName.Create("Asha Rao").Value,
            Now).Value;
        var hostProfiles = new Mock<IHostProfileRepository>();
        hostProfiles.Setup(x => x.FindByIdAsync(It.IsAny<HostId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);

        var handler = new GetHostPublicProfileQueryHandler(hostProfiles.Object);

        var result = await handler.Handle(new GetHostPublicProfileQuery(hostId), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(hostId, result.Value.Id.Value);
        Assert.Equal("Asha Rao", result.Value.DisplayName.Value);
    }

    private static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock;
    }

    private static Mock<IDateTimeProvider> CreateDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.SetupGet(x => x.UtcNow).Returns(Now);
        return mock;
    }
}
