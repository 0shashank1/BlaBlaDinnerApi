using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using Microsoft.Extensions.Options;

namespace BlaBlaDinner.Infrastructure.Authentication;

/// <summary>
/// Issues opaque, signed refresh tokens. The payload embeds the session id so the application
/// can link a rotated token back to its session family without trusting client input. Only the
/// SHA-256 hash of the complete token is stored on the UserAccount session.
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private const int Version = 1;
    private const string KeyContext = "BlaBlaDinner:refresh-token:v1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly byte[] _key;

    public RefreshTokenService(IOptions<JwtSettings> jwtSettings)
    {
        var secret = jwtSettings.Value.Secret;
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException("JwtSettings:Secret must be configured.");
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        _key = hmac.ComputeHash(Encoding.UTF8.GetBytes(KeyContext));
    }

    public RefreshToken Generate(UserId userId, SessionId sessionId, DateTime expiresAtUtc)
    {
        var payload = new RefreshTokenPayload(
            Version,
            userId.Value.ToString("N"),
            sessionId.Value.ToString("N"),
            new DateTimeOffset(expiresAtUtc.ToUniversalTime()).ToUnixTimeSeconds(),
            Guid.CreateVersion7().ToString("N"));

        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadSegment = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signatureSegment = Base64UrlEncode(Sign(Encoding.UTF8.GetBytes(payloadSegment)));
        var token = $"{payloadSegment}.{signatureSegment}";

        var hash = Hash(token);
        return new RefreshToken(token, hash, expiresAtUtc);
    }

    public bool VerifyHash(string token, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(expectedHash))
        {
            return false;
        }

        var actual = Encoding.UTF8.GetBytes(Hash(token));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public ErrorOr<RefreshTokenPrincipal> Validate(string token, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        byte[] providedSignature;
        byte[] payloadBytes;
        try
        {
            providedSignature = Base64UrlDecode(parts[1]);
            payloadBytes = Base64UrlDecode(parts[0]);
        }
        catch (FormatException)
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        var expectedSignature = Sign(Encoding.UTF8.GetBytes(parts[0]));
        if (!CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature))
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        RefreshTokenPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<RefreshTokenPayload>(payloadBytes, JsonOptions);
        }
        catch (JsonException)
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        if (payload is null ||
            payload.V != Version ||
            !Guid.TryParse(payload.Uid, out var userId) ||
            !Guid.TryParse(payload.Sid, out var sessionId) ||
            userId == Guid.Empty ||
            sessionId == Guid.Empty)
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        DateTime expiresAtUtc;
        try
        {
            expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(payload.Exp).UtcDateTime;
        }
        catch (ArgumentOutOfRangeException)
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        if (expiresAtUtc <= utcNow.ToUniversalTime())
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        return new RefreshTokenPrincipal(
            UserId.Rehydrate(userId),
            SessionId.Rehydrate(sessionId),
            expiresAtUtc);
    }

    private byte[] Sign(byte[] payload) => HMACSHA256.HashData(_key, payload);

    private static string Hash(string token) =>
        $"sha256:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant()}";

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new FormatException();
        }

        var normalized = value.Replace('-', '+').Replace('_', '/');
        var remainder = normalized.Length % 4;
        if (remainder == 1)
        {
            throw new FormatException();
        }

        if (remainder > 0)
        {
            normalized = normalized.PadRight(normalized.Length + (4 - remainder), '=');
        }

        return Convert.FromBase64String(normalized);
    }

    private sealed record RefreshTokenPayload(
        int V,
        string Uid,
        string Sid,
        long Exp,
        string Jti);
}
