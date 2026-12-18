using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;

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
        Start(SessionId.CreateUnique(), refreshTokenHash, device, utcNow);

    /// <summary>
    /// Starts a session with a caller-supplied id. The application generates the id so the
    /// refresh token can embed it before the session is added to the aggregate.
    /// </summary>
    public static Session Start(
        SessionId sessionId,
        string refreshTokenHash,
        string device,
        DateTime utcNow) =>
        new(
            sessionId,
            refreshTokenHash,
            device,
            utcNow,
            utcNow.AddDays(RefreshTokenLifetimeDays));

    public bool IsActive(DateTime utcNow) =>
        RevokedAtUtc is null && utcNow < ExpiresAtUtc;

    public ErrorOr<Success> Rotate(string newRefreshTokenHash, DateTime utcNow)
    {
        if (!IsActive(utcNow))
        {
            return Errors.IdentityAndAccess.SessionNotActive;
        }

        if (string.IsNullOrWhiteSpace(newRefreshTokenHash))
        {
            return Errors.IdentityAndAccess.Required("Refresh token hash");
        }

        RefreshTokenHash = newRefreshTokenHash;
        return Result.Success;
    }

    public void Revoke(DateTime utcNow)
    {
        RevokedAtUtc ??= utcNow;
    }
}
