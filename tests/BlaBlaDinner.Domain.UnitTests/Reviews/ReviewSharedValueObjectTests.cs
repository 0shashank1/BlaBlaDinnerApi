using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class ReviewSharedValueObjectTests
{
    [Fact]
    public void RatingScore_Create_Accepts1To5AndRejectsOutsideRange()
    {
        Assert.Equal(1, RatingScore.Create(1).Value.Value);
        Assert.Equal(5, RatingScore.Create(5).Value.Value);
        Assert.Equal("Review.Invalid", RatingScore.Create(0).FirstError.Code);
        Assert.Equal("Review.Invalid", RatingScore.Create(6).FirstError.Code);
        Assert.Equal(RatingScore.Rehydrate(3), RatingScore.Create(3).Value);
    }

    [Fact]
    public void Identifiers_Create_RejectEmptyAndRehydrateIsTrusted()
    {
        var value = Guid.NewGuid();

        Assert.Equal(value, BookingId.Create(value).Value.Value);
        Assert.Equal(value, DinnerId.Create(value).Value.Value);
        Assert.Equal(value, HostId.Create(value).Value.Value);
        Assert.Equal(value, GuestId.Create(value).Value.Value);
        Assert.Equal(value, MenuId.Create(value).Value.Value);
        Assert.Equal(value, ReviewId.Create(value).Value.Value);

        Assert.Equal(BookingId.Rehydrate(value), BookingId.Create(value).Value);
        Assert.Equal(DinnerId.Rehydrate(value), DinnerId.Create(value).Value);
        Assert.Equal(HostId.Rehydrate(value), HostId.Create(value).Value);
        Assert.Equal(GuestId.Rehydrate(value), GuestId.Create(value).Value);
        Assert.Equal(MenuId.Rehydrate(value), MenuId.Create(value).Value);
        Assert.Equal(ReviewId.Rehydrate(value), ReviewId.Create(value).Value);

        Assert.True(BookingId.Create(Guid.Empty).IsError);
        Assert.True(DinnerId.Create(Guid.Empty).IsError);
        Assert.True(HostId.Create(Guid.Empty).IsError);
        Assert.True(GuestId.Create(Guid.Empty).IsError);
        Assert.True(MenuId.Create(Guid.Empty).IsError);
        Assert.True(ReviewId.Create(Guid.Empty).IsError);
        Assert.NotEqual(Guid.Empty, ReviewId.CreateUnique().Value);
    }

    [Fact]
    public void ReviewerRef_Create_RequiresUserIdAndIncludesRoleInEquality()
    {
        var userId = Guid.NewGuid();
        var guest = ReviewerRef.Create(userId, ReviewerRole.Guest).Value;

        Assert.Equal(userId, guest.UserId);
        Assert.Equal(ReviewerRole.Guest, guest.Role);
        Assert.Equal(guest, ReviewerRef.Rehydrate(userId, ReviewerRole.Guest));
        Assert.NotEqual(guest, ReviewerRef.Create(userId, ReviewerRole.Host).Value);
        Assert.Equal(
            "Review.Invalid",
            ReviewerRef.Create(Guid.Empty, ReviewerRole.Guest).FirstError.Code);
    }

    [Fact]
    public void SubjectRef_Create_RequiresIdAndFormatsSubjectAsString()
    {
        var id = Guid.NewGuid();
        var subject = SubjectRef.Create(SubjectType.Host, id).Value;

        Assert.Equal(SubjectType.Host, subject.Type);
        Assert.Equal(id, subject.Id);
        Assert.Equal(subject, SubjectRef.Rehydrate(SubjectType.Host, id));
        Assert.Equal($"HOST#{id}", subject.ToString());
        Assert.NotEqual(subject, SubjectRef.Create(SubjectType.Menu, id).Value);
        Assert.Equal(
            "Review.Invalid",
            SubjectRef.Create(SubjectType.Dinner, Guid.Empty).FirstError.Code);
    }

    [Fact]
    public void ReviewText_Create_TrimsAndValidatesBodyAndTitle()
    {
        var text = ReviewText.Create("  Great dinner  ", "  Tasty food and warm hosts.  ").Value;

        Assert.Equal("Great dinner", text.Title);
        Assert.Equal("Tasty food and warm hosts.", text.Body);
        Assert.Equal(text, ReviewText.Rehydrate("Great dinner", "Tasty food and warm hosts."));

        var untitled = ReviewText.Create("   ", "  body  ").Value;
        Assert.Null(untitled.Title);
        Assert.Equal("body", untitled.Body);

        Assert.Equal("Review.Required", ReviewText.Create(null, " ").FirstError.Code);
        Assert.Equal(
            "Review.Invalid",
            ReviewText.Create(null, new string('a', ReviewText.MaxBodyLength + 1)).FirstError.Code);
        Assert.Equal(
            "Review.Invalid",
            ReviewText.Create(new string('a', ReviewText.MaxTitleLength + 1), "body").FirstError.Code);
    }

    [Fact]
    public void Criterion_AllowedFor_ReturnsSubjectSpecificVocabulary()
    {
        Assert.Equal(
            new[] { Criterion.Food, Criterion.Ambience, Criterion.Value },
            Criterion.AllowedFor(SubjectType.Dinner).Value);
        Assert.Equal(
            new[] { Criterion.Hospitality, Criterion.Communication, Criterion.Cleanliness },
            Criterion.AllowedFor(SubjectType.Host).Value);
        Assert.Equal(
            new[] { Criterion.Taste, Criterion.Variety, Criterion.Accuracy },
            Criterion.AllowedFor(SubjectType.Menu).Value);
        Assert.Equal(
            new[] { Criterion.Respect, Criterion.Punctuality, Criterion.Communication },
            Criterion.AllowedFor(SubjectType.Guest).Value);
    }

    [Fact]
    public void Criterion_IsAllowedFor_RejectsCriteriaFromOtherSubjects()
    {
        Assert.True(Criterion.Food.IsAllowedFor(SubjectType.Dinner));
        Assert.False(Criterion.Food.IsAllowedFor(SubjectType.Host));
        Assert.True(Criterion.Communication.IsAllowedFor(SubjectType.Host));
        Assert.True(Criterion.Communication.IsAllowedFor(SubjectType.Guest));
        Assert.False(Criterion.Communication.IsAllowedFor(SubjectType.Menu));
    }

    [Fact]
    public void CriterionScore_Create_UsesCriterionAndScoreForEquality()
    {
        var score = ReviewTestData.Score(5);
        var first = CriterionScore.Create(Criterion.Food, score);
        var second = CriterionScore.Create(Criterion.Food, ReviewTestData.Score(5));

        Assert.Equal(Criterion.Food, first.Criterion);
        Assert.Equal(score, first.Score);
        Assert.Equal(first, second);
        Assert.NotEqual(first, CriterionScore.Create(Criterion.Ambience, score));
        Assert.NotEqual(first, CriterionScore.Create(Criterion.Food, ReviewTestData.Score(4)));
    }

    [Fact]
    public void ReviewEnums_ExposeExpectedNames()
    {
        Assert.Equal("PUBLISHED", ReviewStatus.Published.Name);
        Assert.Equal("HIDDEN", ReviewStatus.Hidden.Name);
        Assert.Equal("GUEST", ReviewerRole.Guest.Name);
        Assert.Equal("HOST", ReviewerRole.Host.Name);
        Assert.Equal("ADMIN", ReviewerRole.Admin.Name);
        Assert.Equal("SYSTEM", ReviewerRole.System.Name);
        Assert.Equal("DINNER", SubjectType.Dinner.Name);
        Assert.Equal("HOST", SubjectType.Host.Name);
        Assert.Equal("MENU", SubjectType.Menu.Name);
        Assert.Equal("GUEST", SubjectType.Guest.Name);
        Assert.Equal("OPEN", SlotStatus.Open.Name);
        Assert.Equal("COMPLETED", SlotStatus.Completed.Name);
        Assert.Equal("EXPIRED", SlotStatus.Expired.Name);
    }
}
