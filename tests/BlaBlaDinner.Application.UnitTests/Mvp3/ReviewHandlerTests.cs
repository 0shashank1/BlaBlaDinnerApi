using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Reviews.Commands.EditReview;
using BlaBlaDinner.Application.Reviews.Commands.ReplyToReview;
using BlaBlaDinner.Application.Reviews.Commands.ReportReview;
using BlaBlaDinner.Application.Reviews.Commands.SubmitReview;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Application.Reviews.Queries.GetRatingSummary;
using BlaBlaDinner.Application.Reviews.Queries.ListMyReviewOpportunities;
using BlaBlaDinner.Application.Reviews.Queries.ListReviews;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using Moq;
using ReviewBookingId = BlaBlaDinner.Domain.Reviews.Shared.BookingId;

namespace BlaBlaDinner.Application.UnitTests.Mvp3;

public class ReviewHandlerTests
{
    [Fact]
    public async Task Submit_MatchingSlot_CreatesReviewConsumesSlotAndUpdatesRating()
    {
        var dinnerId = Guid.NewGuid();
        var hostId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var menuId = Guid.NewGuid();
        var bookingId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique();
        var opportunity = Mvp3TestData.CreateOpportunity(bookingId, dinnerId, hostId, guestId, menuId);
        var hostSlot = opportunity.Slots.Single(slot => slot.Subject.Type == SubjectType.Host);

        var opportunities = new Mock<IReviewOpportunityRepository>();
        opportunities.Setup(x => x.FindByBookingIdAsync(It.IsAny<ReviewBookingId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(opportunity);
        var reviews = new Mock<IReviewRepository>();
        Review? added = null;
        reviews.Setup(x => x.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()))
            .Callback<Review, CancellationToken>((review, _) => added = review)
            .Returns(Task.CompletedTask);
        var summaries = new Mock<IRatingSummaryRepository>();
        RatingSummary? summary = null;
        summaries.Setup(x => x.FindBySubjectAsync(It.IsAny<SubjectRef>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => summary);
        summaries.Setup(x => x.AddAsync(It.IsAny<RatingSummary>(), It.IsAny<CancellationToken>()))
            .Callback<RatingSummary, CancellationToken>((value, _) => summary = value)
            .Returns(Task.CompletedTask);
        var unitOfWork = Mvp3TestData.CreateUnitOfWork();

        var result = await new SubmitReviewCommandHandler(
            opportunities.Object, reviews.Object, summaries.Object, unitOfWork.Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new SubmitReviewCommand(
                guestId, bookingId.Value, hostSlot.Id.Value, "HOST", hostId, 5,
                [new ReviewCriterionData("HOSPITALITY", 5)], "Warm host", "Lovely evening"),
            CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}")));
        Assert.NotNull(added);
        Assert.Equal(hostId, result.Value.SubjectOwnerId);
        Assert.Equal("HOST", result.Value.Subject.Type.Name);
        Assert.Equal("COMPLETED", hostSlot.Status.Name);
        Assert.NotNull(summary);
        Assert.Equal(1, summary!.Count);
        Assert.Equal(5m, summary.Average);
        opportunities.Verify(x => x.SaveAsync(opportunity, 1, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Submit_WhenSubjectDoesNotMatchSlot_ReturnsValidationError()
    {
        var dinnerId = Guid.NewGuid();
        var hostId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var bookingId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique();
        var opportunity = Mvp3TestData.CreateOpportunity(bookingId, dinnerId, hostId, guestId, Guid.NewGuid());
        var hostSlot = opportunity.Slots.Single(slot => slot.Subject.Type == SubjectType.Host);
        var opportunities = new Mock<IReviewOpportunityRepository>();
        opportunities.Setup(x => x.FindByBookingIdAsync(It.IsAny<ReviewBookingId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(opportunity);

        var result = await new SubmitReviewCommandHandler(
            opportunities.Object, Mock.Of<IReviewRepository>(), Mock.Of<IRatingSummaryRepository>(),
            Mvp3TestData.CreateUnitOfWork().Object, Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new SubmitReviewCommand(
                guestId, bookingId.Value, hostSlot.Id.Value, "DINNER", dinnerId, 5, null, null, "Body"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public async Task Submit_WhenDuplicateReviewExists_ReturnsAlreadySubmitted()
    {
        var dinnerId = Guid.NewGuid();
        var hostId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var bookingId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique();
        var opportunity = Mvp3TestData.CreateOpportunity(bookingId, dinnerId, hostId, guestId, Guid.NewGuid());
        var hostSlot = opportunity.Slots.Single(slot => slot.Subject.Type == SubjectType.Host);
        var opportunities = new Mock<IReviewOpportunityRepository>();
        opportunities.Setup(x => x.FindByBookingIdAsync(It.IsAny<ReviewBookingId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(opportunity);
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.ExistsByBookingAndSubjectAsync(
                It.IsAny<ReviewBookingId>(), It.IsAny<SubjectType>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await new SubmitReviewCommandHandler(
            opportunities.Object, reviews.Object, Mock.Of<IRatingSummaryRepository>(),
            Mvp3TestData.CreateUnitOfWork().Object, Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new SubmitReviewCommand(
                guestId, bookingId.Value, hostSlot.Id.Value, "HOST", hostId, 5, null, null, "Body"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Review.AlreadySubmitted", result.FirstError.Code);
    }

    [Fact]
    public async Task Edit_ReplacesScoreInRatingSummary()
    {
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var review = Mvp3TestData.SubmitReview(
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique(),
            Guid.NewGuid(),
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            subject, Guid.NewGuid(), overall: 5);
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);
        var summary = Mvp3TestData.CreateSummary(subject);
        Assert.False(summary.Add(review.Id.Value, review.Version, review.Rating.Overall.Value, Mvp3TestData.Now).IsError);
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>())).ReturnsAsync(summary);

        var result = await new EditReviewCommandHandler(
            reviews.Object, summaries.Object, Mvp3TestData.CreateUnitOfWork().Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new EditReviewCommand(
                review.Author.UserId, review.Id.Value, 3, null, null, "Edited body"),
            CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal(3, result.Value.Rating.Overall.Value);
        Assert.Equal(1, summary.Count);
        Assert.Equal(3m, summary.Average);
        reviews.Verify(x => x.SaveAsync(review, 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reply_ByNonOwner_ReturnsReplyForbidden()
    {
        var review = Mvp3TestData.SubmitReview(
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique(),
            Guid.NewGuid(),
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value, Guid.NewGuid());
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);

        var result = await new ReplyToReviewCommandHandler(
            reviews.Object, Mvp3TestData.CreateUnitOfWork().Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new ReplyToReviewCommand(Guid.NewGuid(), review.Id.Value, "Thanks"), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Review.ReplyForbidden", result.FirstError.Code);
    }

    [Fact]
    public async Task Report_RecordsReportAndReturnsReview()
    {
        var review = Mvp3TestData.SubmitReview(
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique(),
            Guid.NewGuid(),
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value, Guid.NewGuid());
        var reviews = new Mock<IReviewRepository>();
        reviews.Setup(x => x.FindByIdAsync(review.Id, It.IsAny<CancellationToken>())).ReturnsAsync(review);

        var result = await new ReportReviewCommandHandler(
            reviews.Object, Mvp3TestData.CreateUnitOfWork().Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new ReportReviewCommand(Guid.NewGuid(), review.Id.Value, "Contains PII"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Value.Reports);
        Assert.Equal(2, result.Value.Version);
    }

    [Fact]
    public async Task GetRatingSummary_WhenMissing_ReturnsZeroedSummary()
    {
        var subject = SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value;
        var summaries = new Mock<IRatingSummaryRepository>();
        summaries.Setup(x => x.FindBySubjectAsync(subject, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RatingSummary?)null);

        var result = await new GetRatingSummaryQueryHandler(
            summaries.Object, Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new GetRatingSummaryQuery("DINNER", subject.Id), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(0, result.Value.Count);
        Assert.Equal(0m, result.Value.Average);
    }

    [Fact]
    public async Task ListMyReviewOpportunities_ReturnsCallerSlotsOnly()
    {
        var guestId = Guid.NewGuid();
        var opportunity = Mvp3TestData.CreateOpportunity(
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique(),
            Guid.NewGuid(), Guid.NewGuid(), guestId, Guid.NewGuid());
        var other = Mvp3TestData.CreateOpportunity(
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId.CreateUnique(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var opportunities = new Mock<IReviewOpportunityRepository>();
        opportunities.Setup(x => x.ListByReviewerAsync(guestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([opportunity]);
        opportunities.Setup(x => x.ListByReviewerAsync(other.GuestId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync([other]);

        var result = await new ListMyReviewOpportunitiesQueryHandler(opportunities.Object)
            .Handle(new ListMyReviewOpportunitiesQuery(guestId), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Value);
        Assert.Equal(opportunity.Id, result.Value[0].Id);
    }

    [Fact]
    public async Task ListReviews_MalformedCursor_ReturnsValidationError()
    {
        var handler = new ListReviewsQueryHandler(Mock.Of<IReviewRepository>());

        var result = await handler.Handle(
            new ListReviewsQuery("HOST", Guid.NewGuid(), null, null, "not-a-cursor"),
            CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }
}
