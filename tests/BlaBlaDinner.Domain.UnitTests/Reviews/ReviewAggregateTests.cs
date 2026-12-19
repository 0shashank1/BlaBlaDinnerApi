using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Events;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class ReviewAggregateTests
{
    private static readonly DateTime Now = ReviewTestData.Now;

    [Fact]
    public void Submit_WithValidInputs_PublishesReviewAndRaisesEvent()
    {
        var review = ReviewTestData.Submit(
            out var authorId,
            out var ownerId,
            out var subject,
            out var reviewId,
            overall: 4,
            criteria: ReviewTestData.Criteria(Criterion.Food));

        Assert.Equal(reviewId, review.Id);
        Assert.Equal(authorId, review.Author.UserId);
        Assert.Equal(ownerId, review.SubjectOwnerId);
        Assert.Equal(subject, review.Subject);
        Assert.Equal(ReviewStatus.Published, review.Status);
        Assert.Equal(4, review.Rating.Overall.Value);
        Assert.Equal("Great dinner", review.Text.Title);
        Assert.Equal(1, review.Version);
        Assert.Equal(Now, review.SubmittedAtUtc);
        Assert.Equal(Now.AddHours(Review.EditWindowHours), review.EditableUntilUtc);
        Assert.Null(review.Reply);
        Assert.Empty(review.Reports);

        var evt = Assert.IsType<ReviewSubmitted>(Assert.Single(review.DomainEvents));
        Assert.Equal(reviewId.Value, evt.AggregateId);
        Assert.Equal(subject.Type.Name, evt.SubjectType);
        Assert.Equal(subject.Id, evt.SubjectId);
        Assert.Equal(4, evt.Score);
        Assert.Equal(authorId, evt.AuthorId);
        Assert.Equal(1, evt.AggregateVersion);
    }

    [Fact]
    public void Submit_WhenAuthorOwnsSubject_ReturnsSelfNotAllowed()
    {
        var userId = Guid.NewGuid();
        var author = ReviewerRef.Create(userId, ReviewerRole.Guest).Value;
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;

        var result = Review.Submit(
            ReviewId.CreateUnique(),
            BookingId.Create(Guid.NewGuid()).Value,
            DinnerId.Create(Guid.NewGuid()).Value,
            author,
            subject,
            userId,
            ReviewTestData.Score(5),
            Array.Empty<CriterionScore>(),
            ReviewTestData.Text(),
            Now);

        Assert.Equal("Review.SelfNotAllowed", result.FirstError.Code);
    }

    [Fact]
    public void Submit_WithInvalidCriteria_PropagatesRatingErrors()
    {
        var duplicate = ReviewTestData.SubmitResult(
            ReviewTestData.Criteria(Criterion.Food, Criterion.Food));
        var disallowed = ReviewTestData.SubmitResult(
            ReviewTestData.Criteria(Criterion.Hospitality));

        Assert.Equal("Review.DuplicateCriterion", duplicate.FirstError.Code);
        Assert.Equal("Review.Invalid", disallowed.FirstError.Code);
    }

    [Fact]
    public void Edit_AtWindowBoundary_ByAuthor_UpdatesContentAndRaisesEvent()
    {
        var review = ReviewTestData.Submit(out var authorId, out _, out _);

        var result = review.Edit(
            ReviewTestData.Score(2),
            ReviewTestData.Criteria(Criterion.Value),
            ReviewTestData.Text("Changed body", "Changed title"),
            authorId,
            review.EditableUntilUtc);

        Assert.False(result.IsError);
        Assert.Equal(2, review.Rating.Overall.Value);
        Assert.Equal("Changed body", review.Text.Body);
        Assert.Equal("Changed title", review.Text.Title);
        Assert.Equal(2, review.Version);
        Assert.Equal(review.EditableUntilUtc, review.UpdatedAtUtc);
        var evt = Assert.IsType<ReviewEdited>(review.DomainEvents.Last());
        Assert.Equal(4, evt.OldScore);
        Assert.Equal(2, evt.NewScore);
        Assert.Equal(2, evt.AggregateVersion);
    }

    [Fact]
    public void Edit_ByNonAuthor_ReturnsNotOwnedWithoutMutation()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);

        var result = review.Edit(
            ReviewTestData.Score(1),
            Array.Empty<CriterionScore>(),
            ReviewTestData.Text(),
            Guid.NewGuid(),
            Now.AddHours(1));

        Assert.Equal("Review.NotOwned", result.FirstError.Code);
        Assert.Equal(4, review.Rating.Overall.Value);
        Assert.Equal(1, review.Version);
    }

    [Fact]
    public void Edit_HiddenReview_ReturnsNotEditable()
    {
        var review = ReviewTestData.Submit(out var authorId, out _, out _);
        review.Hide(Guid.NewGuid(), Now.AddHours(1));

        var result = review.Edit(
            ReviewTestData.Score(1),
            Array.Empty<CriterionScore>(),
            ReviewTestData.Text(),
            authorId,
            Now.AddHours(2));

        Assert.Equal("Review.NotEditable", result.FirstError.Code);
    }

    [Fact]
    public void Edit_AfterWindow_ReturnsEditWindowClosed()
    {
        var review = ReviewTestData.Submit(out var authorId, out _, out _);

        var result = review.Edit(
            ReviewTestData.Score(1),
            Array.Empty<CriterionScore>(),
            ReviewTestData.Text(),
            authorId,
            review.EditableUntilUtc.AddTicks(1));

        Assert.Equal("Review.EditWindowClosed", result.FirstError.Code);
    }

    [Fact]
    public void Edit_WithInvalidRating_PropagatesErrorWithoutMutation()
    {
        var review = ReviewTestData.Submit(out var authorId, out _, out _);

        var result = review.Edit(
            ReviewTestData.Score(5),
            ReviewTestData.Criteria(Criterion.Food, Criterion.Food),
            ReviewTestData.Text(),
            authorId,
            Now.AddHours(1));

        Assert.Equal("Review.DuplicateCriterion", result.FirstError.Code);
        Assert.Equal(4, review.Rating.Overall.Value);
        Assert.Equal(1, review.Version);
    }

    [Fact]
    public void ReplyToReview_BySubjectOwner_StoresSingleReplyAndRaisesEvent()
    {
        var review = ReviewTestData.Submit(out _, out var ownerId, out _);

        var result = review.ReplyToReview(ownerId, "  Thanks for the feedback!  ", Now.AddHours(1));

        Assert.False(result.IsError);
        Assert.NotNull(review.Reply);
        Assert.Equal(ownerId, review.Reply.AuthorId);
        Assert.Equal("Thanks for the feedback!", review.Reply.Body);
        Assert.Equal(Now.AddHours(1), review.Reply.RepliedAtUtc);
        Assert.Equal(2, review.Version);
        var evt = Assert.IsType<ReviewReplied>(review.DomainEvents.Last());
        Assert.Equal(review.Reply.Id, evt.ReplyId);
        Assert.Equal(ownerId, evt.AuthorId);
    }

    [Fact]
    public void ReplyToReview_ByNonOwner_ReturnsReplyForbidden()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);

        var result = review.ReplyToReview(Guid.NewGuid(), "reply", Now.AddHours(1));

        Assert.Equal("Review.ReplyForbidden", result.FirstError.Code);
        Assert.Null(review.Reply);
    }

    [Fact]
    public void ReplyToReview_WhenReplyExists_ReturnsReplyExists()
    {
        var review = ReviewTestData.Submit(out _, out var ownerId, out _);
        Assert.False(review.ReplyToReview(ownerId, "first", Now.AddHours(1)).IsError);

        var result = review.ReplyToReview(ownerId, "second", Now.AddHours(2));

        Assert.Equal("Review.ReplyExists", result.FirstError.Code);
        Assert.Equal("first", review.Reply!.Body);
    }

    [Fact]
    public void ReplyToReview_WithBlankBody_ReturnsInvalid()
    {
        var review = ReviewTestData.Submit(out _, out var ownerId, out _);

        var result = review.ReplyToReview(ownerId, "  ", Now.AddHours(1));

        Assert.Equal("Review.Invalid", result.FirstError.Code);
        Assert.Null(review.Reply);
    }

    [Fact]
    public void ReplyToReview_OnHiddenReview_IsStillAllowed()
    {
        var review = ReviewTestData.Submit(out _, out var ownerId, out _);
        review.Hide(Guid.NewGuid(), Now.AddHours(1));

        var result = review.ReplyToReview(ownerId, "moderator note", Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.Equal(ReviewStatus.Hidden, review.Status);
        Assert.Equal("moderator note", review.Reply!.Body);
    }

    [Fact]
    public void Report_AppendsReportsAndRaisesEventWithoutChangingRating()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);
        var reporterId = Guid.NewGuid();

        var result = review.Report(reporterId, "  duplicate listing  ", Now.AddHours(1));
        var second = review.Report(reporterId, "duplicate listing", Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.False(second.IsError);
        Assert.Equal(2, review.Reports.Count);
        Assert.Equal("duplicate listing", review.Reports[0].Reason);
        Assert.Equal(3, review.Version);
        var evt = Assert.IsType<ReviewReported>(review.DomainEvents.Last());
        Assert.Equal(reporterId, evt.ReporterId);
        Assert.Equal("duplicate listing", evt.Reason);
        Assert.Equal(4, review.Rating.Overall.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Report_WithBlankReason_ReturnsRequired(string reason)
    {
        var review = ReviewTestData.Submit(out _, out _, out _);

        var result = review.Report(Guid.NewGuid(), reason, Now.AddHours(1));

        Assert.Equal("Review.Required", result.FirstError.Code);
        Assert.Empty(review.Reports);
    }

    [Fact]
    public void Report_WithEmptyReporter_ReturnsInvalid()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);

        var result = review.Report(Guid.Empty, "reason", Now.AddHours(1));

        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Hide_TransitionsToHiddenAndIsIdempotent()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);
        var moderatorId = Guid.NewGuid();

        review.Hide(moderatorId, Now.AddHours(1), "Contains personal information");
        var eventCount = review.DomainEvents.Count;
        review.Hide(moderatorId, Now.AddHours(2), "Duplicate request");

        Assert.Equal(ReviewStatus.Hidden, review.Status);
        Assert.Equal(2, review.Version);
        Assert.Equal(eventCount, review.DomainEvents.Count);
        var evt = Assert.IsType<ReviewHidden>(review.DomainEvents.Last());
        Assert.Equal(moderatorId, evt.ModeratorId);
        Assert.Equal(4, evt.Score);
        Assert.Equal("Contains personal information", evt.Reason);
    }

    [Fact]
    public void Restore_TransitionsToPublishedAndIsIdempotent()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);
        review.Hide(Guid.NewGuid(), Now.AddHours(1));
        review.PullDomainEvents();
        var moderatorId = Guid.NewGuid();

        review.Restore(moderatorId, Now.AddHours(2), "Appeal accepted");
        var version = review.Version;
        review.Restore(moderatorId, Now.AddHours(3), "Duplicate request");

        Assert.Equal(ReviewStatus.Published, review.Status);
        Assert.Equal(version, review.Version);
        var evt = Assert.IsType<ReviewRestored>(Assert.Single(review.DomainEvents));
        Assert.Equal(moderatorId, evt.ModeratorId);
        Assert.Equal(4, evt.Score);
        Assert.Equal(3, evt.AggregateVersion);
    }

    [Fact]
    public void PullDomainEvents_ReturnsEventsAndClearsBuffer()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);

        var events = review.PullDomainEvents();

        Assert.IsType<ReviewSubmitted>(Assert.Single(events));
        Assert.Empty(review.DomainEvents);
    }

    [Fact]
    public void Rehydrate_RestoresStateWithoutRaisingEvents()
    {
        var review = ReviewTestData.Submit(out _, out _, out _);
        review.Report(Guid.NewGuid(), "reason", Now.AddHours(1));

        var restored = Review.Rehydrate(
            review.Id,
            review.BookingId,
            review.DinnerId,
            review.Author,
            review.Subject,
            review.SubjectOwnerId,
            review.Rating,
            review.Text,
            ReviewStatus.Hidden,
            review.Reply,
            review.Reports,
            review.SubmittedAtUtc,
            review.EditableUntilUtc,
            version: 7,
            updatedAtUtc: Now.AddDays(1));

        Assert.Equal(ReviewStatus.Hidden, restored.Status);
        Assert.Equal(7, restored.Version);
        Assert.Equal(Now.AddDays(1), restored.UpdatedAtUtc);
        Assert.Single(restored.Reports);
        Assert.Empty(restored.DomainEvents);
    }
}
