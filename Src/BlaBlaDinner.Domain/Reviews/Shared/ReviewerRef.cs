using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>Who wrote the review (or who may consume a review slot): userId + role.</summary>
public sealed class ReviewerRef : ValueObject
{
    public Guid UserId { get; }
    public ReviewerRole Role { get; }

    private ReviewerRef(Guid userId, ReviewerRole role)
    {
        UserId = userId;
        Role = role;
    }

    public static ErrorOr<ReviewerRef> Create(Guid userId, ReviewerRole role) => userId == Guid.Empty
        ? Errors.Review.Invalid("Reviewer id", "Reviewer id cannot be empty.")
        : new ReviewerRef(userId, role);

    public static ReviewerRef Rehydrate(Guid userId, ReviewerRole role) => new(userId, role);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return UserId;
        yield return Role;
    }
}
