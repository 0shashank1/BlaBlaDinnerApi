using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.IdentityAndAccess;

public class UserAccountTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Register_CreatesActiveGuestAccount()
    {
        var email = EmailAddress.Create("user@example.com").Value;
        var hash = PasswordHash.Create("hash-1").Value;

        var result = UserAccount.Register(email, hash, Now);

        Assert.False(result.IsError);
        var account = result.Value;
        Assert.Equal(AccountStatus.Active, account.Status);
        Assert.Single(account.Roles);
        Assert.Equal(Role.Guest, account.Roles[0]);
        Assert.Equal(1, account.Version);
        var evt = Assert.IsType<UserRegistered>(Assert.Single(account.DomainEvents));
        Assert.Equal(email.Value, evt.Email);
        Assert.Contains("GUEST", evt.Roles);
    }

    [Fact]
    public void Authenticate_WithCorrectPassword_ResetsFailuresAndRaisesEvent()
    {
        var account = CreateAccount();
        // record a failure first
        account.Authenticate(passwordMatches: false, Now);

        var result = account.Authenticate(passwordMatches: true, Now);

        Assert.False(result.IsError);
        Assert.True(result.Value);
        Assert.Equal(0, account.Security.FailedLoginAttempts);
        Assert.Contains(account.DomainEvents, e => e is UserLoggedIn);
    }

    [Fact]
    public void Authenticate_WithWrongPassword_IncrementsFailures()
    {
        var account = CreateAccount();

        var result = account.Authenticate(passwordMatches: false, Now);

        Assert.False(result.IsError);
        Assert.False(result.Value);
        Assert.Equal(1, account.Security.FailedLoginAttempts);
        Assert.Contains(account.DomainEvents, e => e is LoginFailed);
    }

    [Fact]
    public void Authenticate_LocksAfterFiveFailures_AndRejectsWhenLocked()
    {
        var account = CreateAccount();

        for (var i = 0; i < 5; i++)
        {
            account.Authenticate(passwordMatches: false, Now);
        }

        Assert.True(account.Security.IsLocked(Now));
        Assert.Contains(account.DomainEvents, e => e is UserLockedOut);

        var lockedResult = account.Authenticate(passwordMatches: true, Now.AddMinutes(1));
        Assert.True(lockedResult.IsError);
        Assert.Equal("IAM.AccountLocked", lockedResult.FirstError.Code);
    }

    [Fact]
    public void Authenticate_WhenSuspended_ReturnsError()
    {
        var account = CreateAccount();
        account.Suspend("abuse", Now);

        var result = account.Authenticate(passwordMatches: true, Now);

        Assert.True(result.IsError);
        Assert.Equal("IAM.Suspended", result.FirstError.Code);
    }

    [Fact]
    public void GrantHostRole_AddsRoleOnce()
    {
        var account = CreateAccount();

        var first = account.GrantHostRole(Now);
        var second = account.GrantHostRole(Now);

        Assert.False(first.IsError);
        Assert.False(second.IsError);
        Assert.Equal(2, account.Roles.Count);
        Assert.Contains(Role.Host, account.Roles);
        Assert.Single(account.DomainEvents.OfType<HostRoleGranted>());
    }

    [Fact]
    public void GrantAdminRole_AddsRoleOnceAndAuditsActor()
    {
        var account = CreateAccount();
        var adminId = Guid.NewGuid();

        var first = account.GrantAdminRole(adminId, "On-call moderator", Now);
        var second = account.GrantAdminRole(adminId, "repeat", Now.AddMinutes(1));

        Assert.False(first.IsError);
        Assert.False(second.IsError);
        Assert.Contains(Role.Admin, account.Roles);
        Assert.Equal(2, account.Version);
        var evt = Assert.Single(account.DomainEvents.OfType<AdminRoleGranted>());
        Assert.Equal(adminId, evt.GrantedByUserId);
        Assert.Equal("On-call moderator", evt.Reason);
    }

    [Fact]
    public void GrantAdminRole_WhenSuspended_ReturnsError()
    {
        var account = CreateAccount();
        account.Suspend("abuse", Now);

        var result = account.GrantAdminRole(Guid.NewGuid(), null, Now);

        Assert.True(result.IsError);
        Assert.Equal("IAM.Suspended", result.FirstError.Code);
    }

    [Fact]
    public void ChangePassword_WithCorrectCurrent_UpdatesHashAndRevokesSessions()
    {
        var account = CreateAccount();
        account.StartSession("refresh-hash-1", "web", Now);
        account.StartSession("refresh-hash-2", "mobile", Now);
        var current = PasswordHash.Create("hash-1").Value;
        var next = PasswordHash.Create("hash-2").Value;

        var result = account.ChangePassword(current, next, Now);

        Assert.False(result.IsError);
        Assert.Equal(next, account.PasswordHash);
        Assert.All(account.Sessions, s => Assert.NotNull(s.RevokedAtUtc));
        Assert.Contains(account.DomainEvents, e => e is PasswordChanged);
        Assert.True(account.DomainEvents.OfType<SessionRevoked>().Count() >= 2);
    }

    [Fact]
    public void ChangePassword_WithWrongCurrent_ReturnsError()
    {
        var account = CreateAccount();

        var result = account.ChangePassword(PasswordHash.Create("wrong").Value, PasswordHash.Create("new").Value, Now);

        Assert.True(result.IsError);
        Assert.Equal("IAM.CurrentPasswordIncorrect", result.FirstError.Code);
    }

    [Fact]
    public void StartSession_EnforcesMaxActiveSessions()
    {
        var account = CreateAccount();

        for (var i = 0; i < 11; i++)
        {
            var result = account.StartSession($"refresh-{i}", $"device-{i}", Now.AddMinutes(i));
            Assert.False(result.IsError);
        }

        var active = account.Sessions.Count(s => s.IsActive(Now.AddMinutes(20)));
        Assert.Equal(10, active);
        Assert.Contains(account.DomainEvents.OfType<SessionRevoked>(), e => e.Reason == "SessionLimitExceeded");
    }

    [Fact]
    public void RotateSession_WithActiveSession_RotatesHash()
    {
        var account = CreateAccount();
        var session = account.StartSession("refresh-1", "web", Now).Value;

        var result = account.RotateSession(session.Id, "refresh-2", Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal("refresh-2", session.RefreshTokenHash);
        Assert.Contains(account.DomainEvents, e => e is SessionRotated);
    }

    [Fact]
    public void RotateSession_WhenSessionInactive_RevokesAllOpenSessions()
    {
        var account = CreateAccount();
        var expiredSession = account.StartSession("refresh-1", "web", Now).Value;
        var activeSession = account.StartSession("refresh-2", "mobile", Now).Value;

        // Rotate after expiry -> inactive session triggers reuse protection.
        var result = account.RotateSession(expiredSession.Id, "refresh-1b", Now.AddDays(8));

        Assert.False(result.IsError); // reuse handling returns success but revokes family
        Assert.NotNull(activeSession.RevokedAtUtc);
        Assert.Contains(account.DomainEvents.OfType<SessionRevoked>(),
            e => e.SessionId == activeSession.Id.Value && e.Reason == "RefreshTokenReuse");
    }

    [Fact]
    public void StartSession_WithProvidedId_UsesThatId()
    {
        var account = CreateAccount();
        var sessionId = SessionId.CreateUnique();

        var session = account.StartSession("refresh-hash", "web", Now, sessionId);

        Assert.False(session.IsError);
        Assert.Equal(sessionId, session.Value.Id);
    }

    [Fact]
    public void RevokeSession_AlreadyRevoked_DoesNotRaiseAnotherEvent()
    {
        var account = CreateAccount();
        var session = account.StartSession("refresh-hash", "web", Now).Value;

        var first = account.RevokeSession(session.Id, Now.AddMinutes(1));
        var second = account.RevokeSession(session.Id, Now.AddMinutes(2));

        Assert.False(first.IsError);
        Assert.False(second.IsError);
        Assert.Single(account.DomainEvents.OfType<SessionRevoked>());
        Assert.Equal(Now.AddMinutes(1), session.RevokedAtUtc);
    }

    [Fact]
    public void RevokeAllSessions_RevokesActiveSessions()
    {
        var account = CreateAccount();
        account.StartSession("refresh-1", "web", Now);
        account.StartSession("refresh-2", "mobile", Now);

        account.RevokeAllSessions(Now);

        Assert.All(account.Sessions, s => Assert.NotNull(s.RevokedAtUtc));
        Assert.True(account.DomainEvents.OfType<SessionRevoked>().Count() >= 2);
    }

    [Fact]
    public void Suspend_And_Reinstate_TransitionsStatus()
    {
        var account = CreateAccount();

        account.Suspend("fraud", Now);
        Assert.Equal(AccountStatus.Suspended, account.Status);
        Assert.Contains(account.DomainEvents, e => e is UserSuspended);

        account.Reinstate(Now.AddMinutes(1));
        Assert.Equal(AccountStatus.Active, account.Status);
        Assert.Contains(account.DomainEvents, e => e is UserReinstated);
    }

    private static UserAccount CreateAccount()
    {
        return UserAccount.Register(
            EmailAddress.Create("user@example.com").Value,
            PasswordHash.Create("hash-1").Value,
            Now).Value;
    }
}
