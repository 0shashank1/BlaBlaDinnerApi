using BlaBlaDinner.Application.Authentication.Commands.GrantHostRole;
using BlaBlaDinner.Application.Authentication.Commands.Logout;
using BlaBlaDinner.Application.Authentication.Commands.RefreshSession;
using BlaBlaDinner.Application.Authentication.Commands.Register;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Authentication.Queries.Login;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;
using Moq;

namespace BlaBlaDinner.Application.UnitTests.Authentication;

public class AuthenticationFlowHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime TokenExpiry = Now.AddMinutes(15);
    private static readonly DateTime RefreshExpiry = Now.AddDays(7);

    [Fact]
    public async Task Register_CreatesAccountAndGuestProfile_WithRotatableSession()
    {
        var jwt = CreateJwtGenerator();
        var refreshTokens = CreateRefreshTokenService();
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(x => x.Hash(It.IsAny<string>())).Returns("hashed-password");

        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.ExistsByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        UserAccount? addedAccount = null;
        accounts.Setup(x => x.AddAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()))
            .Callback<UserAccount, CancellationToken>((account, _) => addedAccount = account)
            .Returns(Task.CompletedTask);

        var profiles = new Mock<IGuestProfileRepository>();
        GuestProfile? addedProfile = null;
        profiles.Setup(x => x.AddAsync(It.IsAny<GuestProfile>(), It.IsAny<CancellationToken>()))
            .Callback<GuestProfile, CancellationToken>((profile, _) => addedProfile = profile)
            .Returns(Task.CompletedTask);

        var unitOfWork = CreateUnitOfWork();
        var handler = new RegisterCommandHandler(
            jwt.Object,
            refreshTokens.Object,
            passwordHasher.Object,
            accounts.Object,
            profiles.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RegisterCommand("Ada", "Lovelace", "ada@example.com", "password1", "web"),
            CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal("jwt", result.Value.Token);
        Assert.Equal("refresh-token", result.Value.RefreshToken);
        Assert.Equal(TokenExpiry, result.Value.TokenExpiresAtUtc);
        Assert.Equal(RefreshExpiry, result.Value.RefreshTokenExpiresAtUtc);
        Assert.NotNull(addedAccount);
        Assert.Single(addedAccount.Sessions);
        Assert.Equal("Ada Lovelace", addedProfile!.DisplayName.Value);
        Assert.Equal(addedAccount.Id.Value, addedProfile.UserId);
        accounts.Verify(x => x.AddAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()), Times.Once);
        profiles.Verify(x => x.AddAsync(It.IsAny<GuestProfile>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.ExistsByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var profiles = new Mock<IGuestProfileRepository>();
        var unitOfWork = CreateUnitOfWork();

        var handler = new RegisterCommandHandler(
            CreateJwtGenerator().Object,
            CreateRefreshTokenService().Object,
            new Mock<IPasswordHasher>().Object,
            accounts.Object,
            profiles.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RegisterCommand("Ada", "Lovelace", "ada@example.com", "password1", null),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("IAM.DuplicateEmail", result.FirstError.Code);
        accounts.Verify(x => x.AddAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()), Times.Never);
        profiles.Verify(x => x.AddAsync(It.IsAny<GuestProfile>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_WithValidCredentials_StartsSessionAndReturnsTokenPair()
    {
        var account = CreateAccount();
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(x => x.Verify("password1", "hashed-password")).Returns(true);

        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        var unitOfWork = CreateUnitOfWork();

        var handler = new LoginQueryHandler(
            CreateJwtGenerator().Object,
            CreateRefreshTokenService().Object,
            passwordHasher.Object,
            accounts.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new LoginQuery("ada@example.com", "password1", "web"),
            CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(account.Sessions);
        Assert.Equal("refresh-token", result.Value.RefreshToken);
        Assert.Equal(RefreshExpiry, result.Value.RefreshTokenExpiresAtUtc);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsInvalidCredentialsAndDoesNotStartSession()
    {
        var account = CreateAccount();
        var passwordHasher = new Mock<IPasswordHasher>();
        passwordHasher.Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        var unitOfWork = CreateUnitOfWork();

        var handler = new LoginQueryHandler(
            CreateJwtGenerator().Object,
            CreateRefreshTokenService().Object,
            passwordHasher.Object,
            accounts.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new LoginQuery("ada@example.com", "wrong-password", "web"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Auth.InvalidCredentials", result.FirstError.Code);
        Assert.Empty(account.Sessions);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_WithActiveSession_RotatesRefreshToken()
    {
        var account = CreateAccount();
        var sessionId = SessionId.CreateUnique();
        var session = account.StartSession("old-hash", "web", Now, sessionId).Value;

        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(account.Id, sessionId, RefreshExpiry));
        refreshTokens.Setup(x => x.Generate(It.IsAny<UserId>(), It.IsAny<SessionId>(), It.IsAny<DateTime>()))
            .Returns(new RefreshToken("rotated-token", "new-hash", RefreshExpiry));

        var accounts = CreateAccountRepository(account);
        var unitOfWork = CreateUnitOfWork();
        var jwt = CreateJwtGenerator();

        var handler = new RefreshSessionCommandHandler(
            jwt.Object,
            refreshTokens.Object,
            accounts.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RefreshSessionCommand(account.Id, "refresh-token"),
            CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal("rotated-token", result.Value.RefreshToken);
        Assert.Equal("new-hash", session.RefreshTokenHash);
        jwt.Verify(x => x.GenerateToken(It.IsAny<UserAccount>(), sessionId), Times.Once);
        accounts.Verify(x => x.SaveAsync(account, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_WithRevokedSession_RevokesWholeFamilyAndReturnsConflict()
    {
        var account = CreateAccount();
        var reusedId = SessionId.CreateUnique();
        var otherId = SessionId.CreateUnique();
        var reused = account.StartSession("old-hash", "web", Now, reusedId).Value;
        var other = account.StartSession("other-hash", "mobile", Now, otherId).Value;
        account.RevokeSession(reused.Id, Now.AddMinutes(1));

        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(account.Id, reusedId, RefreshExpiry));

        var accounts = CreateAccountRepository(account);
        var unitOfWork = CreateUnitOfWork();

        var handler = new RefreshSessionCommandHandler(
            CreateJwtGenerator().Object,
            refreshTokens.Object,
            accounts.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RefreshSessionCommand(account.Id, "refresh-token"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("IAM.SessionNotActive", result.FirstError.Code);
        Assert.NotNull(other.RevokedAtUtc);
        refreshTokens.Verify(
            x => x.Generate(It.IsAny<UserId>(), It.IsAny<SessionId>(), It.IsAny<DateTime>()),
            Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_WithTokenHashMismatch_RevokesWholeFamilyAndReturnsConflict()
    {
        var account = CreateAccount();
        var sessionId = SessionId.CreateUnique();
        var otherId = SessionId.CreateUnique();
        var session = account.StartSession("stored-hash", "web", Now, sessionId).Value;
        var other = account.StartSession("other-hash", "mobile", Now, otherId).Value;

        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(account.Id, sessionId, RefreshExpiry));
        refreshTokens.Setup(x => x.VerifyHash(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(false);

        var handler = new RefreshSessionCommandHandler(
            CreateJwtGenerator().Object,
            refreshTokens.Object,
            CreateAccountRepository(account).Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RefreshSessionCommand(account.Id, "refresh-token"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("IAM.SessionNotActive", result.FirstError.Code);
        Assert.NotNull(session.RevokedAtUtc);
        Assert.NotNull(other.RevokedAtUtc);
    }

    [Fact]
    public async Task Refresh_WithTokenForAnotherUser_ReturnsInvalidRefreshToken()
    {
        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(UserId.CreateUnique(), SessionId.CreateUnique(), RefreshExpiry));
        var accounts = new Mock<IUserAccountRepository>();

        var handler = new RefreshSessionCommandHandler(
            CreateJwtGenerator().Object,
            refreshTokens.Object,
            accounts.Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(
            new RefreshSessionCommand(UserId.CreateUnique(), "refresh-token"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Auth.InvalidRefreshToken", result.FirstError.Code);
        accounts.Verify(x => x.FindByIdAsync(It.IsAny<UserId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Logout_WithSessionToken_RevokesOnlyThatSession()
    {
        var account = CreateAccount();
        var sessionId = SessionId.CreateUnique();
        var session = account.StartSession("old-hash", "web", Now, sessionId).Value;
        var other = account.StartSession("other-hash", "mobile", Now, sessionId: null).Value;

        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(account.Id, sessionId, RefreshExpiry));

        var handler = new LogoutCommandHandler(
            refreshTokens.Object,
            CreateAccountRepository(account).Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(new LogoutCommand(account.Id, "refresh-token", false), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.True(result.Value.Revoked);
        Assert.NotNull(session.RevokedAtUtc);
        Assert.Null(other.RevokedAtUtc);
    }

    [Fact]
    public async Task Logout_WithAllFlag_RevokesEverySession()
    {
        var account = CreateAccount();
        var first = account.StartSession("hash-1", "web", Now).Value;
        var second = account.StartSession("hash-2", "mobile", Now).Value;

        var refreshTokens = CreateRefreshTokenService();
        refreshTokens.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns(new RefreshTokenPrincipal(account.Id, first.Id, RefreshExpiry));

        var handler = new LogoutCommandHandler(
            refreshTokens.Object,
            CreateAccountRepository(account).Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(new LogoutCommand(account.Id, "refresh-token", true), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.True(result.Value.Revoked);
        Assert.NotNull(first.RevokedAtUtc);
        Assert.NotNull(second.RevokedAtUtc);
    }

    private static UserAccount CreateAccount() =>
        UserAccount.Register(
            EmailAddress.Create("ada@example.com").Value,
            PasswordHash.Create("hashed-password").Value,
            Now).Value;

    [Fact]
    public async Task GrantHostRole_AddsRoleAndIssuesNewTokenPair()
    {
        var account = CreateAccount();
        var jwt = CreateJwtGenerator();
        var refreshTokens = CreateRefreshTokenService();
        var accounts = CreateAccountRepository(account);
        var guestProfile = GuestProfile.Create(
            GuestId.Rehydrate(account.Id.Value),
            account.Id.Value,
            DisplayName.Create("Ada Lovelace").Value,
            Now).Value;
        var guestProfiles = new Mock<IGuestProfileRepository>();
        guestProfiles.Setup(x => x.FindByIdAsync(It.IsAny<GuestId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(guestProfile);
        HostProfile? addedHostProfile = null;
        var hostProfiles = new Mock<IHostProfileRepository>();
        hostProfiles.Setup(x => x.FindByIdAsync(It.IsAny<HostId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((HostProfile?)null);
        hostProfiles.Setup(x => x.AddAsync(It.IsAny<HostProfile>(), It.IsAny<CancellationToken>()))
            .Callback<HostProfile, CancellationToken>((profile, _) => addedHostProfile = profile)
            .Returns(Task.CompletedTask);
        var unitOfWork = CreateUnitOfWork();
        var handler = new GrantHostRoleCommandHandler(
            jwt.Object,
            refreshTokens.Object,
            accounts.Object,
            guestProfiles.Object,
            hostProfiles.Object,
            unitOfWork.Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(new GrantHostRoleCommand(account.Id), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Contains("HOST", result.Value.User.Roles.Select(r => r.Name));
        Assert.Equal("jwt", result.Value.Token);
        Assert.Equal("refresh-token", result.Value.RefreshToken);
        Assert.Single(account.Sessions);
        Assert.NotNull(addedHostProfile);
        Assert.Equal("Ada Lovelace", addedHostProfile.DisplayName.Value);
        jwt.Verify(x => x.GenerateToken(account, It.IsAny<SessionId>()), Times.Once);
        accounts.Verify(x => x.SaveAsync(account, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        hostProfiles.Verify(x => x.AddAsync(It.IsAny<HostProfile>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GrantHostRole_WhenAccountMissing_ReturnsInvalidAccessToken()
    {
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(It.IsAny<UserId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);
        var handler = new GrantHostRoleCommandHandler(
            CreateJwtGenerator().Object,
            CreateRefreshTokenService().Object,
            accounts.Object,
            new Mock<IGuestProfileRepository>().Object,
            new Mock<IHostProfileRepository>().Object,
            CreateUnitOfWork().Object,
            CreateDateTimeProvider().Object);

        var result = await handler.Handle(new GrantHostRoleCommand(UserId.CreateUnique()), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Auth.InvalidAccessToken", result.FirstError.Code);
    }

    private static Mock<IJwtTokenGenerator> CreateJwtGenerator()
    {
        var mock = new Mock<IJwtTokenGenerator>();
        mock.Setup(x => x.GenerateToken(It.IsAny<UserAccount>(), It.IsAny<SessionId?>()))
            .Returns(new AccessToken("jwt", TokenExpiry));
        return mock;
    }

    private static Mock<IRefreshTokenService> CreateRefreshTokenService()
    {
        var mock = new Mock<IRefreshTokenService>();
        mock.Setup(x => x.Generate(It.IsAny<UserId>(), It.IsAny<SessionId>(), It.IsAny<DateTime>()))
            .Returns((UserId _, SessionId sessionId, DateTime expiresAt) =>
                new RefreshToken("refresh-token", $"hash-{sessionId.Value:N}", expiresAt));
        mock.Setup(x => x.Validate(It.IsAny<string>(), It.IsAny<DateTime>()))
            .Returns((ErrorOr<RefreshTokenPrincipal>)Errors.Authentication.InvalidRefreshToken);
        mock.Setup(x => x.VerifyHash(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);
        return mock;
    }

    private static Mock<IUserAccountRepository> CreateAccountRepository(UserAccount account)
    {
        var mock = new Mock<IUserAccountRepository>();
        mock.Setup(x => x.FindByIdAsync(It.IsAny<UserId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
        mock.Setup(x => x.SaveAsync(It.IsAny<UserAccount>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock;
    }

    private static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock;
    }

    private static Mock<IDateTimeProvider> CreateDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.SetupGet(x => x.UtcNow).Returns(Now);
        return mock;
    }
}
