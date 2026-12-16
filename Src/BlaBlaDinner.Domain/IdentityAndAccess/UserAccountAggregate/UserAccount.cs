using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;

/// <summary>
/// Identity &amp; Access aggregate root. One account can hold several roles, so a user who is both
/// guest and host has one account (with GUEST + HOST) and two profiles in the Profiles context.
/// Implements I-IAM-1..6 from the redesigned domain model.
/// </summary>
public sealed class UserAccount : AggregateRoot<UserId>
{
    public const int MaxActiveSessions = 10;

    private readonly List<Role> _roles = [];
    private readonly List<Session> _sessions = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private UserAccount() { }

    private UserAccount(
        UserId id,
        EmailAddress email,
        PasswordHash passwordHash,
        IEnumerable<Role> roles,
        AccountStatus status,
        LoginSecurity security,
        IEnumerable<Session> sessions,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        Email = email;
        PasswordHash = passwordHash;
        _roles.AddRange(roles);
        Status = status;
        Security = security;
        _sessions.AddRange(sessions);
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public EmailAddress Email { get; private set; } = default!;
    public PasswordHash PasswordHash { get; private set; } = default!;
    public AccountStatus Status { get; private set; } = default!;
    public LoginSecurity Security { get; private set; } = default!;
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<Role> Roles => _roles.AsReadOnly();
    public IReadOnlyList<Session> Sessions => _sessions.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// I-IAM-1/2: e-mail uniqueness is enforced by a domain service + unique index in the
    /// application layer. A newly registered account is ACTIVE with the GUEST role (I-IAM-2).
    /// </summary>
    public static UserAccount Register(EmailAddress email, PasswordHash passwordHash, DateTime utcNow)
    {
        var account = new UserAccount(
            UserId.CreateUnique(),
            email,
            passwordHash,
            [Role.Guest],
            AccountStatus.Active,
            LoginSecurity.Create(utcNow),
            [],
            version: 1,
            utcNow,
            utcNow);

        account.Raise(new UserRegistered(
            account.Id.Value,
            email.Value,
            account.Roles.Select(role => role.Name).ToList(),
            utcNow));

        return account;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static UserAccount Rehydrate(
        UserId id,
        EmailAddress email,
        PasswordHash passwordHash,
        IEnumerable<Role> roles,
        AccountStatus status,
        LoginSecurity security,
        IEnumerable<Session> sessions,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, email, passwordHash, roles, status, security, sessions, version, createdAtUtc, updatedAtUtc);

    /// <summary>
    /// Credential check. The application verifies the password with a PasswordHasher port and
    /// passes the result here. Enforces I-IAM-3 (suspended) and I-IAM-4 (lockout after 5 failures).
    /// </summary>
    public void Authenticate(bool passwordMatches, DateTime utcNow)
    {
        EnsureActive();

        if (Security.IsLocked(utcNow))
        {
            throw new InvalidOperationException("Account is temporarily locked after repeated failed logins.");
        }

        if (!passwordMatches)
        {
            var wasLocked = Security.LockedUntil.HasValue;
            Security = Security.RecordFailure(utcNow);

            Raise(new LoginFailed(Id.Value, Security.FailedLoginAttempts, Security.LockedUntil, utcNow));

            if (!wasLocked && Security.LockedUntil.HasValue)
            {
                Raise(new UserLockedOut(Id.Value, Security.LockedUntil.Value, utcNow));
            }

            return;
        }

        Security = Security.RecordSuccess();
        Raise(new UserLoggedIn(Id.Value, utcNow));
    }

    /// <summary>I-IAM-2: adds HOST to the role set. Idempotent when the role already exists.</summary>
    public void GrantHostRole(DateTime utcNow)
    {
        EnsureActive();

        if (_roles.Contains(Role.Host))
        {
            return;
        }

        _roles.Add(Role.Host);
        BumpVersion(utcNow);
        Raise(new HostRoleGranted(Id.Value, utcNow));
    }

    /// <summary>
    /// US-IDN-05: requires the current password, updates the hash and revokes every session.
    /// </summary>
    public void ChangePassword(PasswordHash currentPasswordHash, PasswordHash newPasswordHash, DateTime utcNow)
    {
        EnsureActive();

        if (currentPasswordHash != PasswordHash)
        {
            throw new InvalidOperationException("Current password is incorrect.");
        }

        if (currentPasswordHash == newPasswordHash)
        {
            throw new InvalidOperationException("New password must be different from the current password.");
        }

        PasswordHash = newPasswordHash;
        Security = Security.RecordPasswordChange(utcNow);
        RevokeAllSessionsCore(utcNow, "PasswordChanged");
        BumpVersion(utcNow);
        Raise(new PasswordChanged(Id.Value, utcNow));
    }

    /// <summary>I-IAM-5: at most 10 active sessions; the oldest are revoked first.</summary>
    public Session StartSession(string refreshTokenHash, string device, DateTime utcNow)
    {
        EnsureActive();

        if (string.IsNullOrWhiteSpace(refreshTokenHash))
        {
            throw new ArgumentException("Refresh token hash is required.", nameof(refreshTokenHash));
        }

        var activeSessions = _sessions
            .Where(session => session.IsActive(utcNow))
            .OrderBy(session => session.IssuedAtUtc)
            .ToList();

        if (activeSessions.Count >= MaxActiveSessions)
        {
            foreach (var evicted in activeSessions.Take(activeSessions.Count - MaxActiveSessions + 1))
            {
                evicted.Revoke(utcNow);
                Raise(new SessionRevoked(Id.Value, evicted.Id.Value, "SessionLimitExceeded", utcNow));
            }
        }

        var session = Session.Start(refreshTokenHash, device, utcNow);
        _sessions.Add(session);
        BumpVersion(utcNow);
        Raise(new SessionStarted(Id.Value, session.Id.Value, device, utcNow));

        return session;
    }

    /// <summary>
    /// I-IAM-6: a rotated token cannot be reused. Reuse revokes the whole session family.
    /// </summary>
    public void RotateSession(SessionId sessionId, string newRefreshTokenHash, DateTime utcNow)
    {
        EnsureActive();

        var session = _sessions.SingleOrDefault(candidate => candidate.Id == sessionId)
            ?? throw new InvalidOperationException("Session does not belong to this account.");

        if (!session.IsActive(utcNow))
        {
            foreach (var open in _sessions.Where(candidate => candidate.RevokedAtUtc is null))
            {
                open.Revoke(utcNow);
                Raise(new SessionRevoked(Id.Value, open.Id.Value, "RefreshTokenReuse", utcNow));
            }

            BumpVersion(utcNow);
            return;
        }

        session.Rotate(newRefreshTokenHash, utcNow);
        BumpVersion(utcNow);
        Raise(new SessionRotated(Id.Value, session.Id.Value, utcNow));
    }

    public void RevokeSession(SessionId sessionId, DateTime utcNow)
    {
        var session = _sessions.SingleOrDefault(candidate => candidate.Id == sessionId)
            ?? throw new InvalidOperationException("Session does not belong to this account.");

        session.Revoke(utcNow);
        BumpVersion(utcNow);
        Raise(new SessionRevoked(Id.Value, session.Id.Value, "UserLogout", utcNow));
    }

    public void RevokeAllSessions(DateTime utcNow)
    {
        RevokeAllSessionsCore(utcNow, "LogoutEverywhere");
        BumpVersion(utcNow);
    }

    /// <summary>I-IAM-3 / US-ADM-01: suspension revokes sessions and closes the account.</summary>
    public void Suspend(string reason, DateTime utcNow)
    {
        if (Status == AccountStatus.Suspended)
        {
            return;
        }

        RevokeAllSessionsCore(utcNow, "AccountSuspended");
        Status = AccountStatus.Suspended;
        BumpVersion(utcNow);
        Raise(new UserSuspended(Id.Value, string.IsNullOrWhiteSpace(reason) ? "No reason provided" : reason, utcNow));
    }

    public void Reinstate(DateTime utcNow)
    {
        if (Status == AccountStatus.Active)
        {
            return;
        }

        Status = AccountStatus.Active;
        Security = Security.RecordSuccess();
        BumpVersion(utcNow);
        Raise(new UserReinstated(Id.Value, utcNow));
    }

    /// <summary>Take the pending events so the application can append them to the outbox.</summary>
    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private void EnsureActive()
    {
        if (Status == AccountStatus.Suspended)
        {
            throw new InvalidOperationException("Suspended accounts cannot authenticate or start sessions.");
        }
    }

    private void RevokeAllSessionsCore(DateTime utcNow, string reason)
    {
        foreach (var session in _sessions.Where(candidate => candidate.RevokedAtUtc is null))
        {
            session.Revoke(utcNow);
            Raise(new SessionRevoked(Id.Value, session.Id.Value, reason, utcNow));
        }
    }

    private void BumpVersion(DateTime utcNow)
    {
        Version++;
        UpdatedAtUtc = utcNow;
    }

    private void Raise(DomainEvent domainEvent)
    {
        domainEvent.AggregateVersion = Version;
        _domainEvents.Add(domainEvent);
    }
}
