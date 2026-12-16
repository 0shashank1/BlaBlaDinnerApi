using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;

/// <summary>
/// A refresh session owned by the UserAccount aggregate. It is an entity, not an aggregate root:
/// it is always loaded/saved with the account and the active-session cap (I-IAM-5) spans all sessions.
/// </summary>
public sealed class Session : Entity<SessionId>
{
    public const int RefreshTokenLifetimeDays = 7;

    public string RefreshTokenHash { get; private set; } = default!;
    public string Device { get; private set; } = default!;
    public DateTime IssuedAtUtc { get; }
    public DateTime ExpiresAtUtc { get; }
    public DateTime? RevokedAtUtc { get; private set; }

    private Session() { }

    private Session(
        SessionId id,
        string refreshTokenHash,
        string device,
        DateTime issuedAtUtc,
        DateTime expiresAtUtc) : base(id)
    {
        RefreshTokenHash = refreshTokenHash;
        Device = device;
        IssuedAtUtc = issuedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public static Session Start(string refreshTokenHash, string device, DateTime utcNow) =>
        new(
            SessionId.CreateUnique(),
            refreshTokenHash,
            device,
            utcNow,
            utcNow.AddDays(RefreshTokenLifetimeDays));

    public bool IsActive(DateTime utcNow) =>
        RevokedAtUtc is null && utcNow < ExpiresAtUtc;

    public void Rotate(string newRefreshTokenHash, DateTime utcNow)
    {
        if (!IsActive(utcNow))
        {
            throw new InvalidOperationException("Cannot rotate an expired or revoked session.");
        }

        RefreshTokenHash = newRefreshTokenHash;
    }

    public void Revoke(DateTime utcNow)
    {
        RevokedAtUtc ??= utcNow;
    }
}
