using BlaBlaDinner.Api.Common.Mapping;
using BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;
using BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;
using BlaBlaDinner.Contracts.Profiles;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Mapster;
using MapsterMapper;

namespace BlaBlaDinner.Api.UnitTests;

public class ProfileMappingConfigTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void GuestProfileRequestAndUserId_MapTo_UpsertGuestProfileCommand()
    {
        var mapper = CreateMapper();
        var userId = UserId.CreateUnique();
        var request = new GuestProfileRequest(
            "Ada Rao",
            "Hello",
            ["VEGETARIAN"],
            ["PEANUTS"],
            new HomeBaseRequest("Hyderabad", "Telangana", "IN"));

        var command = mapper.Map<UpsertGuestProfileCommand>((request, userId));

        Assert.Equal(userId, command.UserId);
        Assert.Equal("Ada Rao", command.DisplayName);
        Assert.Equal("Hello", command.Bio);
        Assert.Equal(new[] { "VEGETARIAN" }, command.DietaryPreferences);
        Assert.Equal(new[] { "PEANUTS" }, command.Allergies);
        Assert.Equal("Hyderabad", command.HomeBase!.City);
        Assert.Equal("Telangana", command.HomeBase.Region);
        Assert.Equal("IN", command.HomeBase.CountryCode);
    }

    [Fact]
    public void HostProfileRequestAndUserId_MapTo_UpsertHostProfileCommand()
    {
        var mapper = CreateMapper();
        var userId = UserId.CreateUnique();
        var request = new HostProfileRequest(
            "Asha Rao",
            "I cook on Sundays.",
            ["en-IN"],
            ["HYDERABADI"],
            new HomeBaseRequest("Hyderabad", "Telangana", "IN"));

        var command = mapper.Map<UpsertHostProfileCommand>((request, userId));

        Assert.Equal(userId, command.UserId);
        Assert.Equal("Asha Rao", command.DisplayName);
        Assert.Equal(new[] { "en-IN" }, command.Languages);
        Assert.Equal(new[] { "HYDERABADI" }, command.Cuisines);
        Assert.Equal("IN", command.HomeBase!.CountryCode);
    }

    [Fact]
    public void GuestProfile_MapsTo_GuestProfileResponse()
    {
        var mapper = CreateMapper();
        var guestId = Guid.CreateVersion7();
        var profile = GuestProfile.Create(
            GuestId.Rehydrate(guestId),
            guestId,
            DisplayName.Create("Ada Rao").Value,
            Now).Value;

        var response = mapper.Map<GuestProfileResponse>(profile);

        Assert.Equal(guestId, response.GuestId);
        Assert.Equal("Ada Rao", response.DisplayName);
        Assert.Empty(response.DietaryPreferences);
        Assert.Equal("Unknown", response.HomeBase.City);
        Assert.Equal(0, response.Rating.Average);
        Assert.Equal(0, response.ReliabilityStats.NoShows);
    }

    [Fact]
    public void HostProfile_MapsTo_HostProfileResponse()
    {
        var mapper = CreateMapper();
        var hostId = Guid.CreateVersion7();
        var profile = HostProfile.Create(
            HostId.Rehydrate(hostId),
            hostId,
            DisplayName.Create("Asha Rao").Value,
            Now).Value;

        var response = mapper.Map<HostProfileResponse>(profile);

        Assert.Equal(hostId, response.HostId);
        Assert.Equal("Asha Rao", response.DisplayName);
        Assert.Empty(response.Languages);
        Assert.Empty(response.Cuisines);
        Assert.Equal("UNVERIFIED", response.VerificationStatus);
        Assert.Equal(0, response.Rating.Count);
    }

    private static IMapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        new ProfileMappingConfig().Register(config);
        return new Mapper(config);
    }
}
