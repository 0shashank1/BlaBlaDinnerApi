using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

internal static class ReviewTestData
{
    public static readonly DateTime Now = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);

    public static RatingScore Score(int value) => RatingScore.Create(value).Value;

    public static ReviewText Text(string body = "A lovely evening", string? title = "Great dinner") =>
        ReviewText.Create(title, body).Value;

    public static CriterionScore[] Criteria(params Criterion[] criteria) =>
        criteria.Select(criterion => CriterionScore.Create(criterion, Score(5))).ToArray();

    public static Review Submit(
        out Guid authorId,
        out Guid subjectOwnerId,
        out SubjectRef subject) =>
        Submit(out authorId, out subjectOwnerId, out subject, out _);

    public static Review Submit(
        out Guid authorId,
        out Guid subjectOwnerId,
        out SubjectRef subject,
        out ReviewId reviewId,
        int overall = 4,
        IEnumerable<CriterionScore>? criteria = null,
        ReviewText? text = null,
        DateTime? utcNow = null)
    {
        var now = utcNow ?? Now;
        authorId = Guid.NewGuid();
        subjectOwnerId = Guid.NewGuid();
        subject = SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value;
        reviewId = ReviewId.CreateUnique();

        var result = Review.Submit(
            reviewId,
            BookingId.Create(Guid.NewGuid()).Value,
            DinnerId.Create(Guid.NewGuid()).Value,
            ReviewerRef.Create(authorId, ReviewerRole.Guest).Value,
            subject,
            subjectOwnerId,
            Score(overall),
            criteria ?? Array.Empty<CriterionScore>(),
            text ?? Text(),
            now);

        Assert.False(result.IsError);
        return result.Value;
    }

    public static ErrorOr<Review> SubmitResult(IEnumerable<CriterionScore> criteria) =>
        Review.Submit(
            ReviewId.CreateUnique(),
            BookingId.Create(Guid.NewGuid()).Value,
            DinnerId.Create(Guid.NewGuid()).Value,
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value,
            Guid.NewGuid(),
            Score(4),
            criteria,
            Text(),
            Now);

    public static ReviewOpportunity OpenOpportunity(
        out Guid guestId,
        out Guid hostId,
        out Guid dinnerId,
        out Guid menuId,
        bool attended = true,
        DateTime? completedAtUtc = null,
        DateTime? utcNow = null,
        int windowDays = ReviewWindow.DefaultDurationDays)
    {
        guestId = Guid.NewGuid();
        hostId = Guid.NewGuid();
        dinnerId = Guid.NewGuid();
        menuId = Guid.NewGuid();
        var now = utcNow ?? Now;

        var result = ReviewOpportunity.Open(
            BookingId.Create(Guid.NewGuid()).Value,
            DinnerId.Create(dinnerId).Value,
            HostId.Create(hostId).Value,
            GuestId.Create(guestId).Value,
            MenuId.Create(menuId).Value,
            attended,
            completedAtUtc ?? now,
            now,
            windowDays);

        Assert.False(result.IsError);
        return result.Value;
    }

    public static RatingSummary CreateSummary(out SubjectRef subject, DateTime? utcNow = null)
    {
        subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var result = RatingSummary.Create(subject, utcNow ?? Now);
        Assert.False(result.IsError);
        return result.Value;
    }
}
