using BlaBlaDinner.Api.Common.Mapping;
using BlaBlaDinner.Application.Reviews.Queries.ListReviews;
using BlaBlaDinner.Contracts.Reviews;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using Mapster;
using MapsterMapper;

namespace BlaBlaDinner.Api.UnitTests;

public class ReviewsMappingConfigTests
{
    private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Review_MapsTo_ReviewResponse()
    {
        var mapper = CreateMapper();
        var subject = SubjectRef.Create(SubjectType.Host, Guid.NewGuid()).Value;
        var authorId = Guid.NewGuid();
        var review = Review.Submit(
            ReviewId.CreateUnique(),
            BookingId.Rehydrate(Guid.NewGuid()),
            DinnerId.Rehydrate(Guid.NewGuid()),
            ReviewerRef.Create(authorId, ReviewerRole.Guest).Value,
            subject,
            Guid.NewGuid(),
            RatingScore.Create(5).Value,
            [CriterionScore.Create(Criterion.Hospitality, RatingScore.Create(4).Value)],
            ReviewText.Create("Great", "Warm and welcoming").Value,
            Now).Value;

        var response = mapper.Map<ReviewResponse>(review);

        Assert.Equal(review.Id.Value, response.Id);
        Assert.Equal("HOST", response.Subject.Type);
        Assert.Equal(subject.Id, response.Subject.Id);
        Assert.Equal(5, response.Overall);
        Assert.Equal("HOSPITALITY", Assert.Single(response.Criteria).Criterion);
        Assert.Equal(4, response.Criteria[0].Score);
        Assert.Equal("Great", response.Title);
        Assert.Equal("Warm and welcoming", response.Body);
        Assert.Equal("PUBLISHED", response.Status);
        Assert.Null(response.Reply);
        Assert.Equal(1, response.Version);
        Assert.Equal(Now, response.SubmittedAtUtc);
        Assert.Equal(Now.AddHours(48), response.EditableUntilUtc);
    }

    [Fact]
    public void ReviewOpportunity_MapsTo_ReviewOpportunityResponse()
    {
        var mapper = CreateMapper();
        var guestId = Guid.NewGuid();
        var opportunity = ReviewOpportunity.Open(
            BookingId.Rehydrate(Guid.NewGuid()),
            DinnerId.Rehydrate(Guid.NewGuid()),
            HostId.Rehydrate(Guid.NewGuid()),
            GuestId.Rehydrate(guestId),
            MenuId.Rehydrate(Guid.NewGuid()),
            attended: true,
            Now,
            Now).Value;

        var response = mapper.Map<ReviewOpportunityResponse>(opportunity);

        Assert.Equal(opportunity.BookingId.Value, response.BookingId);
        Assert.Equal(Now, response.ReviewWindow.OpensAt);
        Assert.Equal(4, response.Slots.Count);
        Assert.Contains(response.Slots, slot => slot.Subject.Type == "HOST" && slot.Reviewer.Role == "GUEST");
        Assert.Contains(response.Slots, slot => slot.Subject.Type == "GUEST" && slot.Reviewer.Role == "HOST");
        Assert.All(response.Slots, slot => Assert.Null(slot.ReviewId));
    }

    [Fact]
    public void ListReviewsResult_MapsTo_ReviewListResponse()
    {
        var mapper = CreateMapper();
        var review = Review.Submit(
            ReviewId.CreateUnique(),
            BookingId.Rehydrate(Guid.NewGuid()),
            DinnerId.Rehydrate(Guid.NewGuid()),
            ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value,
            SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value,
            Guid.NewGuid(),
            RatingScore.Create(5).Value,
            [],
            ReviewText.Create(null, "Lovely").Value,
            Now).Value;
        var result = new ListReviewsResult([review], "next-cursor", 20);

        var response = mapper.Map<ReviewListResponse>(result);

        Assert.Equal("next-cursor", response.Page.NextCursor);
        Assert.Equal(20, response.Page.Limit);
        Assert.Equal(review.Id.Value, Assert.Single(response.Items).Id);
    }

    [Fact]
    public void RatingSummary_MapsTo_RatingSummaryResponse()
    {
        var mapper = CreateMapper();
        var subject = SubjectRef.Create(SubjectType.Menu, Guid.NewGuid()).Value;
        var summary = RatingSummary.Create(subject, Now).Value;
        Assert.False(summary.Add(Guid.NewGuid(), 1, 5, Now).IsError);
        Assert.False(summary.Add(Guid.NewGuid(), 1, 4, Now).IsError);

        var response = mapper.Map<RatingSummaryResponse>(summary);

        Assert.Equal("MENU", response.Subject.Type);
        Assert.Equal(subject.Id, response.Subject.Id);
        Assert.Equal(2, response.Count);
        Assert.Equal(4.5m, response.Average);
        Assert.Equal(1, response.Distribution.Five);
        Assert.Equal(1, response.Distribution.Four);
    }

    private static IMapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        new ReviewsMappingConfig().Register(config);
        return new Mapper(config);
    }
}
