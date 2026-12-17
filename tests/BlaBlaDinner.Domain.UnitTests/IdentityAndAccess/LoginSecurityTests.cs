using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.IdentityAndAccess;

public class LoginSecurityTests
{
    [Fact]
    public void RecordFailure_LocksOnFifthAttempt()
    {
        var now = DateTime.UtcNow;
        var security = LoginSecurity.Create();

        for (var i = 0; i < 4; i++)
        {
            security = security.RecordFailure(now);
            Assert.False(security.IsLocked(now));
            Assert.Null(security.LockedUntil);
        }

        security = security.RecordFailure(now);

        Assert.True(security.IsLocked(now));
        Assert.Equal(5, security.FailedLoginAttempts);
        Assert.Equal(now.AddMinutes(15), security.LockedUntil);
    }

    [Fact]
    public void RecordSuccess_ResetsFailuresAndLock()
    {
        var now = DateTime.UtcNow;
        var locked = LoginSecurity.Create()
            .RecordFailure(now).RecordFailure(now).RecordFailure(now).RecordFailure(now).RecordFailure(now);

        var reset = locked.RecordSuccess();

        Assert.Equal(0, reset.FailedLoginAttempts);
        Assert.Null(reset.LockedUntil);
        Assert.False(reset.IsLocked(now));
    }

    [Fact]
    public void RecordPasswordChange_SetsPasswordChangedAtAndResetsFailures()
    {
        var now = DateTime.UtcNow;
        var security = LoginSecurity.Create().RecordFailure(now);

        var changed = security.RecordPasswordChange(now);

        Assert.Equal(0, changed.FailedLoginAttempts);
        Assert.Null(changed.LockedUntil);
        Assert.Equal(now, changed.PasswordChangedAt);
    }
}
