using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class ReviewValueObjectTests
{
    private static readonly DateTime Now = ReviewTestData.Now;

    [Fact]
    public void Rating_Create_AcceptsCriteriaAllowedForSubject()
    {
        var overall = ReviewTestData.Score(5);
        var criteria = ReviewTestData.Criteria(Criterion.Food, Criterion.Ambience);

        var result = Rating.Create(SubjectType.Dinner, overall, criteria);

        Assert.False(result.IsError);
        Assert.Equal(overall, result.Value.Overall);
        Assert.Equal(criteria, result.Value.Criteria);
        Assert.Equal(result.Value, Rating.Rehydrate(overall, criteria));
    }

    [Fact]
    public void Rating_Create_WithNoCriteria_IsAllowed()
    {
        var result = Rating.Create(SubjectType.Host, ReviewTestData.Score(4), Array.Empty<CriterionScore>());

        Assert.False(result.IsError);
        Assert.Empty(result.Value.Criteria);
    }

    [Fact]
    public void Rating_Create_WithDuplicateCriterion_ReturnsDuplicateCriterion()
    {
        var criteria = ReviewTestData.Criteria(Criterion.Food, Criterion.Food);

        var result = Rating.Create(SubjectType.Dinner, ReviewTestData.Score(5), criteria);

        Assert.True(result.IsError);
        Assert.Equal("Review.DuplicateCriterion", result.FirstError.Code);
    }

    [Fact]
    public void Rating_Create_WithCriterionFromAnotherSubject_ReturnsInvalid()
    {
        var result = Rating.Create(
            SubjectType.Dinner,
            ReviewTestData.Score(5),
            ReviewTestData.Criteria(Criterion.Hospitality));

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
        Assert.Contains("DINNER", result.FirstError.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Rating_Equality_DependsOnCriterionOrder()
    {
        var overall = ReviewTestData.Score(5);
        var first = Rating.Create(
            SubjectType.Dinner, overall, ReviewTestData.Criteria(Criterion.Food, Criterion.Ambience)).Value;
        var reversed = Rating.Create(
            SubjectType.Dinner, overall, ReviewTestData.Criteria(Criterion.Ambience, Criterion.Food)).Value;

        Assert.NotEqual(first, reversed);
    }

    [Fact]
    public void ReviewReport_Create_TrimsReasonAndValidatesReporter()
    {
        var reporterId = Guid.NewGuid();
        var report = ReviewReport.Create(reporterId, "  duplicate listing  ", Now).Value;

        Assert.Equal(reporterId, report.ReporterId);
        Assert.Equal("duplicate listing", report.Reason);
        Assert.Equal(Now, report.ReportedAtUtc);
        Assert.Equal(report, ReviewReport.Rehydrate(reporterId, "duplicate listing", Now));
        Assert.NotEqual(report, ReviewReport.Rehydrate(reporterId, "duplicate listing", Now.AddMinutes(1)));

        Assert.Equal(
            "Review.Invalid",
            ReviewReport.Create(Guid.Empty, "reason", Now).FirstError.Code);
        Assert.Equal(
            "Review.Required",
            ReviewReport.Create(reporterId, "  ", Now).FirstError.Code);
    }

    [Fact]
    public void ReviewReply_Create_TrimsBodyAndGeneratesId()
    {
        var authorId = Guid.NewGuid();
        var reply = ReviewReply.Create(authorId, "  Thanks for coming!  ", Now).Value;

        Assert.NotEqual(Guid.Empty, reply.Id);
        Assert.Equal(authorId, reply.AuthorId);
        Assert.Equal("Thanks for coming!", reply.Body);
        Assert.Equal(Now, reply.RepliedAtUtc);

        var rehydrated = ReviewReply.Rehydrate(reply.Id, authorId, "Thanks for coming!", Now);
        Assert.Equal(reply.Id, rehydrated.Id);
        Assert.Equal(reply, rehydrated);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReviewReply_Create_WithBlankBody_ReturnsInvalid(string body)
    {
        var result = ReviewReply.Create(Guid.NewGuid(), body, Now);

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void ReviewReply_Create_WithOverlongBody_ReturnsInvalid()
    {
        var result = ReviewReply.Create(
            Guid.NewGuid(), new string('a', ReviewReply.MaxBodyLength + 1), Now);

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }
}
