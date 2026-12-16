using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

/// <summary>
/// Login security state: I-IAM-4 (5 consecutive failures lock the account for 15 minutes).
/// Immutable — every mutation returns a new instance which the aggregate root replaces.
/// </summary>
public sealed class LoginSecurity : ValueObject
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public int FailedLoginAttempts { get; }
    public DateTime? LockedUntil { get; }
    public DateTime? PasswordChangedAt { get; }

    private LoginSecurity(int failedLoginAttempts, DateTime? lockedUntil, DateTime? passwordChangedAt)
    {
        FailedLoginAttempts = failedLoginAttempts;
        LockedUntil = lockedUntil;
        PasswordChangedAt = passwordChangedAt;
    }

    public static LoginSecurity Create(DateTime? passwordChangedAt = null) =>
        new(0, null, passwordChangedAt);

    public bool IsLocked(DateTime utcNow) =>
        LockedUntil.HasValue && LockedUntil.Value > utcNow;

    public LoginSecurity RecordFailure(DateTime utcNow)
    {
        var attempts = FailedLoginAttempts + 1;
        DateTime? lockedUntil = attempts >= MaxFailedLoginAttempts
            ? utcNow.Add(LockoutDuration)
            : null;

        return new LoginSecurity(attempts, lockedUntil, PasswordChangedAt);
    }

    public LoginSecurity RecordSuccess() => new(0, null, PasswordChangedAt);

    public LoginSecurity RecordPasswordChange(DateTime utcNow) => new(0, null, utcNow);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return FailedLoginAttempts;
        yield return LockedUntil ?? DateTime.MinValue;
        yield return PasswordChangedAt ?? DateTime.MinValue;
    }
}
