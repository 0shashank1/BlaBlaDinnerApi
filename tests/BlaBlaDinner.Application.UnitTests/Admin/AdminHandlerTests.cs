using BlaBlaDinner.Application.Admin.Commands.HideReview;
using BlaBlaDinner.Application.Admin.Commands.GrantAdminRole;
using BlaBlaDinner.Application.Admin.Commands.ReinstateUser;
using BlaBlaDinner.Application.Admin.Commands.RevokeHostVerification;
using BlaBlaDinner.Application.Admin.Commands.RestoreReview;
using BlaBlaDinner.Application.Admin.Commands.SuspendUser;
using BlaBlaDinner.Application.Admin.Commands.VerifyHost;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Events;
using BlaBlaDinner.Domain.Reviews.Shared;
using ProfileHostId = BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects.HostId;
using Moq;
using ReviewBookingId = BlaBlaDinner.Domain.Reviews.Shared.BookingId;

namespace BlaBlaDinner.Application.UnitTests.Admin;

public class AdminHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Suspend_ByAdmin_SuspendsTargetAndRevokesSessions()
    {
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var admin = CreateAccount(adminId, Role.Admin);
        var target = CreateAccount(targetId, Role.Guest);
        Assert.False(target.StartSession("sha256:old", "web", Now.AddHours(-1)).IsError);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(adminId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(admin);
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(targetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        var unitOfWork = CreateUnitOfWork();

        var result = await new SuspendUserCommandHandler(
                accounts.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new SuspendUserCommand(adminId, targetId, "Repeated violations"), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(AccountStatus.Suspended, result.Value.Status);
        Assert.DoesNotContain(result.Value.Sessions, session => session.IsActive(Now));
        var evt = Assert.IsType<UserSuspended>(result.Value.DomainEvents.Last());
        Assert.Equal("Repeated violations", evt.Reason);
        // StartSession bumped the aggregate version before the moderation command.
        accounts.Verify(x => x.SaveAsync(target, 2, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Suspend_ByNonAdmin_ReturnsForbidden()
    {
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var actor = CreateAccount(actorId, Role.Guest);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(actorId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        var unitOfWork = CreateUnitOfWork();

        var result = await new SuspendUserCommandHandler(
                accounts.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new SuspendUserCommand(actorId, targetId, "Reason"), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.Forbidden", result.FirstError.Code);
        accounts.Verify(x => x.SaveAsync(It.IsAny<UserAccount>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Suspend_Self_ReturnsConflict()
    {
        var adminId = Guid.NewGuid();
        var admin = CreateAccount(adminId, Role.Admin);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(adminId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(admin);

        var result = await new SuspendUserCommandHandler(
                accounts.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new SuspendUserCommand(adminId, adminId, "Reason"), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.CannotSuspendSelf", result.FirstError.Code);
    }

    [Fact]
    public async Task Reinstate_ByAdmin_RestoresAccount()
    {
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var admin = CreateAccount(adminId, Role.Admin);
        var target = CreateAccount(targetId, Role.Guest, AccountStatus.Suspended);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(adminId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(admin);
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(targetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        var unitOfWork = CreateUnitOfWork();

        var result = await new ReinstateUserCommandHandler(
                accounts.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new ReinstateUserCommand(adminId, targetId), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(AccountStatus.Active, result.Value.Status);
        Assert.Equal(2, result.Value.Version);
        accounts.Verify(x => x.SaveAsync(target, 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Hide_ByAdmin_MakesReviewHiddenAndRemovesScore()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var review = CreateReview(subject, out _);
        var summary = RatingSummary.Create(subject, Now).Value;
        Assert.False(summary.Add(review.Id.Value, review.Version, 5, Now).IsError);

        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>())).ReturnsAsync(summary);
        var unitOfWork = CreateUnitOfWork();

        var result = await new HideReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new HideReviewCommand(adminId, review.Id.Value, "Contains PII"), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(ReviewStatus.Hidden, result.Value.Status);
        Assert.Equal(2, result.Value.Version);
        var evt = Assert.IsType<ReviewHidden>(result.Value.DomainEvents.Last());
        Assert.Equal("Contains PII", evt.Reason);
        Assert.Equal(0, summary.Count);
        Assert.Equal(0m, summary.Average);
        // The test seeded the summary with Add, which already advanced its version.
        summaries.Verify(x => x.SaveAsync(summary, 2, It.IsAny<CancellationToken>()), Times.Once);
        reviews.Verify(x => x.SaveAsync(review, 1, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Hide_WhenSummaryMissing_IsSafeNoOp()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Menu, Guid.NewGuid()).Value;
        var review = CreateReview(subject, out _);
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RatingSummary?)null);

        var result = await new HideReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new HideReviewCommand(adminId, review.Id.Value, "Spam"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(ReviewStatus.Hidden, result.Value.Status);
        summaries.Verify(x => x.AddAsync(It.IsAny<RatingSummary>(), It.IsAny<CancellationToken>()), Times.Never);
        summaries.Verify(x => x.SaveAsync(It.IsAny<RatingSummary>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Hide_ByNonAdmin_ReturnsForbidden()
    {
        var actorId = Guid.NewGuid();
        var actor = CreateAccount(actorId, Role.Guest);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(actorId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        var reviews = new Mock<IReviewRepository>();

        var result = await new HideReviewCommandHandler(
                accounts.Object, reviews.Object, Mock.Of<IRatingSummaryRepository>(),
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new HideReviewCommand(actorId, Guid.NewGuid(), "Reason"), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.Forbidden", result.FirstError.Code);
        reviews.Verify(x => x.FindByIdAsync(It.IsAny<ReviewId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Hide_RepeatedCall_DoesNotChangeVersionOrScore()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value;
        var review = CreateReview(subject, out _);
        review.Hide(adminId, Now, "First");
        review.PullDomainEvents();
        var summary = RatingSummary.Create(subject, Now).Value;
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>())).ReturnsAsync(summary);

        var result = await new HideReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new HideReviewCommand(adminId, review.Id.Value, "Again"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(2, result.Value.Version);
        Assert.Empty(result.Value.DomainEvents);
        Assert.Equal(0, summary.Count);
        summaries.Verify(x => x.SaveAsync(It.IsAny<RatingSummary>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Restore_ByAdmin_PublishesReviewAndAddsScoreBack()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Guest, Guid.NewGuid()).Value;
        // A GUEST subject is reviewed by the host, not by a guest.
        var review = CreateReviewForSubject(subject, ReviewerRole.Host, Guid.NewGuid());
        review.Hide(adminId, Now, "Hidden");
        var summary = RatingSummary.Create(subject, Now).Value;
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>())).ReturnsAsync(summary);

        var result = await new RestoreReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new RestoreReviewCommand(adminId, review.Id.Value), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(ReviewStatus.Published, result.Value.Status);
        Assert.Equal(1, summary.Count);
        Assert.Equal(5m, summary.Average);
        summaries.Verify(x => x.AddAsync(It.IsAny<RatingSummary>(), It.IsAny<CancellationToken>()), Times.Never);
        summaries.Verify(x => x.SaveAsync(summary, 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Restore_WhenSummaryMissing_SeedsDerivedRow()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var review = CreateReview(subject, out _);
        review.Hide(adminId, Now, "Hidden");
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RatingSummary?)null);
        RatingSummary? added = null;
        summaries.Setup(x => x.AddAsync(It.IsAny<RatingSummary>(), It.IsAny<CancellationToken>()))
            .Callback<RatingSummary, CancellationToken>((value, _) => added = value)
            .Returns(Task.CompletedTask);

        var result = await new RestoreReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new RestoreReviewCommand(adminId, review.Id.Value), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.NotNull(added);
        Assert.Equal(1, added!.Count);
        Assert.Equal(5m, added.Average);
    }

    [Fact]
    public async Task Restore_WhenAlreadyPublished_IsIdempotent()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var review = CreateReview(subject, out _);
        review.PullDomainEvents();
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>()))
            .ReturnsAsync(RatingSummary.Create(subject, Now).Value);

        var result = await new RestoreReviewCommandHandler(
                accounts.Object, reviews.Object, summaries.Object,
                CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new RestoreReviewCommand(adminId, review.Id.Value), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(1, result.Value.Version);
        Assert.Empty(result.Value.DomainEvents);
        summaries.Verify(x => x.SaveAsync(It.IsAny<RatingSummary>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (Guid AdminId, Mock<IUserAccountRepository> Repository) CreateAdminRepository()
    {
        var adminId = Guid.NewGuid();
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(adminId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAccount(adminId, Role.Admin));
        return (adminId, accounts);
    }

    private static UserAccount CreateAccount(Guid id, Role role) =>
        CreateAccount(id, role, AccountStatus.Active);

    private static UserAccount CreateAccount(Guid id, Role role, AccountStatus status) =>
        UserAccount.Rehydrate(
            UserId.Rehydrate(id),
            EmailAddress.Create($"user-{id:N}@example.com").Value,
            PasswordHash.Create("hashed-password").Value,
            [role, Role.Guest],
            status,
            LoginSecurity.Create(Now.AddDays(-1)),
            [],
            version: 1,
            Now.AddDays(-1),
            Now.AddDays(-1));

    private static Review CreateReview(SubjectRef subject, out Guid subjectOwnerId)
    {
        var authorId = Guid.NewGuid();
        subjectOwnerId = Guid.NewGuid();
        return Review.Submit(
            ReviewId.CreateUnique(),
            ReviewBookingId.Rehydrate(Guid.NewGuid()),
            DinnerId.Rehydrate(Guid.NewGuid()),
            ReviewerRef.Create(authorId, ReviewerRole.Guest).Value,
            subject,
            subjectOwnerId,
            RatingScore.Create(5).Value,
            [],
            ReviewText.Create("Title", "Body").Value,
            Now).Value;
    }

    private static Review CreateReviewForSubject(
        SubjectRef subject, ReviewerRole role, Guid authorId) =>
        Review.Submit(
            ReviewId.CreateUnique(),
            ReviewBookingId.Rehydrate(Guid.NewGuid()),
            DinnerId.Rehydrate(Guid.NewGuid()),
            ReviewerRef.Create(authorId, role).Value,
            subject,
            Guid.NewGuid(),
            RatingScore.Create(5).Value,
            [],
            ReviewText.Create("Title", "Body").Value,
            Now).Value;

    private static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return mock;
    }

    private static Mock<IDateTimeProvider> CreateDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.SetupGet(x => x.UtcNow).Returns(Now);
        return mock;
    }


    [Fact]
    public async Task GrantAdmin_ByAdmin_AddsRoleAndPersistsAudit()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var targetId = Guid.NewGuid();
        var target = CreateAccount(targetId, Role.Guest);
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(targetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        var unitOfWork = CreateUnitOfWork();

        var result = await new GrantAdminRoleCommandHandler(
                accounts.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new GrantAdminRoleCommand(adminId, targetId, "On-call moderator"), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Contains(Role.Admin, result.Value.Roles);
        var evt = Assert.IsType<AdminRoleGranted>(result.Value.DomainEvents.Last());
        Assert.Equal(targetId, evt.AggregateId);
        Assert.Equal(adminId, evt.GrantedByUserId);
        Assert.Equal("On-call moderator", evt.Reason);
        accounts.Verify(x => x.SaveAsync(target, 1, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GrantAdmin_WhenTargetAlreadyAdmin_IsIdempotent()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var targetId = Guid.NewGuid();
        var target = CreateAccount(targetId, Role.Admin);
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(targetId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        var unitOfWork = CreateUnitOfWork();

        var result = await new GrantAdminRoleCommandHandler(
                accounts.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new GrantAdminRoleCommand(adminId, targetId, "repeat"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(1, result.Value.Version);
        Assert.DoesNotContain(result.Value.DomainEvents, e => e is AdminRoleGranted);
        accounts.Verify(x => x.SaveAsync(It.IsAny<UserAccount>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GrantAdmin_ByNonAdmin_ReturnsForbidden()
    {
        var actorId = Guid.NewGuid();
        var actor = CreateAccount(actorId, Role.Guest);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(actorId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);

        var result = await new GrantAdminRoleCommandHandler(
                accounts.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new GrantAdminRoleCommand(actorId, Guid.NewGuid(), null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.Forbidden", result.FirstError.Code);
    }

    [Fact]
    public async Task GrantAdmin_TargetMissing_ReturnsNotFound()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var missingId = Guid.NewGuid();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(missingId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);

        var result = await new GrantAdminRoleCommandHandler(
                accounts.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new GrantAdminRoleCommand(adminId, missingId, null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("IAM.UserNotFound", result.FirstError.Code);
    }

    [Fact]
    public async Task VerifyHost_ByAdmin_SetsVerifiedAndPersistsAudit()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var hostId = Guid.NewGuid();
        var profile = CreateHostProfile(hostId);
        var profiles = new Mock<IHostProfileRepository>();
        profiles.Setup(x => x.FindByIdAsync(ProfileHostId.Rehydrate(hostId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var unitOfWork = CreateUnitOfWork();

        var result = await new VerifyHostCommandHandler(
                accounts.Object, profiles.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new VerifyHostCommand(adminId, hostId, "Documents checked"), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(VerificationStatus.Verified, result.Value.Verification.Status);
        Assert.Equal(adminId, result.Value.Verification.VerifiedBy);
        var evt = Assert.IsType<HostVerified>(result.Value.DomainEvents.Last());
        Assert.Equal("Documents checked", evt.Reason);
        profiles.Verify(x => x.SaveAsync(profile, 1, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyHost_WhenAlreadyVerified_IsIdempotent()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var hostId = Guid.NewGuid();
        var profile = CreateHostProfile(hostId);
        profile.Verify(adminId, Now, "Original");
        profile.PullDomainEvents();
        var profiles = new Mock<IHostProfileRepository>();
        profiles.Setup(x => x.FindByIdAsync(ProfileHostId.Rehydrate(hostId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var unitOfWork = CreateUnitOfWork();

        var result = await new VerifyHostCommandHandler(
                accounts.Object, profiles.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new VerifyHostCommand(adminId, hostId, "Repeat"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(2, result.Value.Version);
        Assert.Empty(result.Value.DomainEvents.OfType<HostVerified>());
        profiles.Verify(x => x.SaveAsync(It.IsAny<HostProfile>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VerifyHost_ByNonAdmin_ReturnsForbidden()
    {
        var actorId = Guid.NewGuid();
        var actor = CreateAccount(actorId, Role.Guest);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(actorId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        var profiles = new Mock<IHostProfileRepository>();

        var result = await new VerifyHostCommandHandler(
                accounts.Object, profiles.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new VerifyHostCommand(actorId, Guid.NewGuid(), null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.Forbidden", result.FirstError.Code);
        profiles.Verify(x => x.FindByIdAsync(It.IsAny<ProfileHostId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VerifyHost_MissingProfile_ReturnsNotFound()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var hostId = Guid.NewGuid();
        var profiles = new Mock<IHostProfileRepository>();
        profiles.Setup(x => x.FindByIdAsync(ProfileHostId.Rehydrate(hostId), It.IsAny<CancellationToken>()))
            .ReturnsAsync((HostProfile?)null);

        var result = await new VerifyHostCommandHandler(
                accounts.Object, profiles.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new VerifyHostCommand(adminId, hostId, null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Profile.NotFound", result.FirstError.Code);
    }

    [Fact]
    public async Task RevokeHostVerification_ByAdmin_SetsRevokedAndPersistsAudit()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var hostId = Guid.NewGuid();
        var profile = CreateHostProfile(hostId);
        profile.Verify(adminId, Now);
        profile.PullDomainEvents();
        var profiles = new Mock<IHostProfileRepository>();
        profiles.Setup(x => x.FindByIdAsync(ProfileHostId.Rehydrate(hostId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var unitOfWork = CreateUnitOfWork();

        var result = await new RevokeHostVerificationCommandHandler(
                accounts.Object, profiles.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new RevokeHostVerificationCommand(adminId, hostId, "Documents expired"), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(VerificationStatus.Revoked, result.Value.Verification.Status);
        var evt = Assert.IsType<HostVerificationRevoked>(result.Value.DomainEvents.Last());
        Assert.Equal("Documents expired", evt.Reason);
        profiles.Verify(x => x.SaveAsync(profile, 2, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeHostVerification_WhenAlreadyRevoked_IsIdempotent()
    {
        var (adminId, accounts) = CreateAdminRepository();
        var hostId = Guid.NewGuid();
        var profile = CreateHostProfile(hostId);
        profile.Verify(adminId, Now);
        profile.RevokeVerification(adminId, Now.AddMinutes(1), "Original");
        profile.PullDomainEvents();
        var profiles = new Mock<IHostProfileRepository>();
        profiles.Setup(x => x.FindByIdAsync(ProfileHostId.Rehydrate(hostId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        var unitOfWork = CreateUnitOfWork();

        var result = await new RevokeHostVerificationCommandHandler(
                accounts.Object, profiles.Object, unitOfWork.Object, CreateDateTimeProvider().Object)
            .Handle(new RevokeHostVerificationCommand(adminId, hostId, "Repeat"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(VerificationStatus.Revoked, result.Value.Verification.Status);
        Assert.Equal(3, result.Value.Version);
        Assert.Empty(result.Value.DomainEvents.OfType<HostVerificationRevoked>());
        profiles.Verify(x => x.SaveAsync(It.IsAny<HostProfile>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RevokeHostVerification_ByNonAdmin_ReturnsForbidden()
    {
        var actorId = Guid.NewGuid();
        var actor = CreateAccount(actorId, Role.Guest);
        var accounts = new Mock<IUserAccountRepository>();
        accounts.Setup(x => x.FindByIdAsync(UserId.Rehydrate(actorId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        var profiles = new Mock<IHostProfileRepository>();

        var result = await new RevokeHostVerificationCommandHandler(
                accounts.Object, profiles.Object, CreateUnitOfWork().Object, CreateDateTimeProvider().Object)
            .Handle(new RevokeHostVerificationCommand(actorId, Guid.NewGuid(), null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Admin.Forbidden", result.FirstError.Code);
        profiles.Verify(x => x.FindByIdAsync(It.IsAny<ProfileHostId>(), It.IsAny<CancellationToken>()), Times.Never);
    }


    private static HostProfile CreateHostProfile(Guid hostId) =>
        HostProfile.Create(
            ProfileHostId.Create(hostId).Value,
            hostId,
            DisplayName.Create("Host User").Value,
            Now).Value;
}
