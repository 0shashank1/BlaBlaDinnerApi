using BlaBlaDinner.Api.Common.Mapping;
using BlaBlaDinner.Application.Authentication.Commands.Logout;
using BlaBlaDinner.Application.Authentication.Commands.RefreshSession;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Contracts.Authentication;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using Mapster;
using MapsterMapper;

namespace BlaBlaDinner.Api.UnitTests;

public class AuthenticationMappingConfigTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void AuthenticationResult_MapsTo_AuthenticationResponse()
    {
        var mapper = CreateMapper();
        var account = UserAccount.Register(
            EmailAddress.Create("ada@example.com").Value,
            PasswordHash.Create("hashed-password").Value,
            Now).Value;
        var result = new AuthenticationResult(
            account,
            "jwt",
            "refresh-token",
            Now.AddMinutes(15),
            Now.AddDays(7));

        var response = mapper.Map<AuthenticationResponse>(result);

        Assert.Equal(account.Id.Value, response.Id);
        Assert.Equal("ada@example.com", response.Email);
        Assert.Equal(new[] { "GUEST" }, response.Roles);
        Assert.Equal("jwt", response.Token);
        Assert.Equal("refresh-token", response.RefreshToken);
        Assert.Equal(Now.AddMinutes(15), response.ExpiresAt);
        Assert.Equal(Now.AddDays(7), response.RefreshTokenExpiresAt);
    }

    [Fact]
    public void RefreshRequestAndUserId_MapTo_RefreshSessionCommand()
    {
        var mapper = CreateMapper();
        var userId = UserId.CreateUnique();

        var command = mapper.Map<RefreshSessionCommand>((new RefreshTokenRequest("refresh-token"), userId));

        Assert.Equal(userId, command.UserId);
        Assert.Equal("refresh-token", command.RefreshToken);
    }

    [Fact]
    public void LogoutRequestAndUserId_MapTo_LogoutCommand()
    {
        var mapper = CreateMapper();
        var userId = UserId.CreateUnique();

        var command = mapper.Map<LogoutCommand>((new LogoutRequest("refresh-token", true), userId));

        Assert.Equal(userId, command.UserId);
        Assert.Equal("refresh-token", command.RefreshToken);
        Assert.True(command.All);
    }

    private static IMapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        new AuthenticationMappingConfig().Register(config);
        return new Mapper(config);
    }
}
