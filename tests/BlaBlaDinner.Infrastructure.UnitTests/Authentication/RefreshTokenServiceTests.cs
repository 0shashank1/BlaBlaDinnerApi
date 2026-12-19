using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace BlaBlaDinner.Infrastructure.UnitTests.Authentication;

public class RefreshTokenServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Generate_And_Validate_RoundTripsSessionIdentity()
    {
        var service = CreateService();
        var userId = UserId.CreateUnique();
        var sessionId = SessionId.CreateUnique();
        var expiresAt = Now.AddDays(7);

        var token = service.Generate(userId, sessionId, expiresAt);
        var result = service.Validate(token.Value, Now);

        Assert.False(result.IsError);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal(sessionId, result.Value.SessionId);
        Assert.Equal(expiresAt, result.Value.ExpiresAtUtc);
        Assert.StartsWith("sha256:", token.Hash);
    }

    [Fact]
    public void VerifyHash_AcceptsIssuedTokenAndRejectsTamperedToken()
    {
        var service = CreateService();
        var token = service.Generate(UserId.CreateUnique(), SessionId.CreateUnique(), Now.AddDays(7));
        var tampered = Tamper(token.Value);

        Assert.True(service.VerifyHash(token.Value, token.Hash));
        Assert.False(service.VerifyHash(tampered, token.Hash));
    }

    [Fact]
    public void Validate_WithTamperedToken_ReturnsInvalidRefreshToken()
    {
        var service = CreateService();
        var token = service.Generate(UserId.CreateUnique(), SessionId.CreateUnique(), Now.AddDays(7));
        var tampered = Tamper(token.Value);

        var result = service.Validate(tampered, Now);

        Assert.True(result.IsError);
        Assert.Equal("Auth.InvalidRefreshToken", result.FirstError.Code);
    }

    [Fact]
    public void Validate_WithExpiredToken_ReturnsInvalidRefreshToken()
    {
        var service = CreateService();
        var expiresAt = Now.AddMinutes(-1);
        var token = service.Generate(UserId.CreateUnique(), SessionId.CreateUnique(), expiresAt);

        var result = service.Validate(token.Value, Now);

        Assert.True(result.IsError);
        Assert.Equal("Auth.InvalidRefreshToken", result.FirstError.Code);
    }

    /// <summary>
    /// Mutates a character inside the signature segment. The final base64url character carries
    /// unused padding bits for a 32-byte HMAC, so changing only that character can decode to the
    /// same bytes and produce a flaky "tampered token" test.
    /// </summary>
    private static string Tamper(string token)
    {
        var chars = token.ToCharArray();
        var index = token.LastIndexOf('.') + 5;
        chars[index] = chars[index] == 'A' ? 'B' : 'A';
        return new string(chars);
    }

    private static RefreshTokenService CreateService() =>
        new(Options.Create(new JwtSettings
        {
            Secret = "integration-test-secret-with-at-least-32-bytes",
            Issuer = "BlaBlaDinner",
            Audience = "BlaBlaDinner",
            ExpiryMinutes = 15
        }));
}
