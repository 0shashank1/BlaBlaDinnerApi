using BlaBlaDinner.Domain.Common.Models;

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

    public static ReviewerRef Create(Guid userId, ReviewerRole role)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Reviewer id cannot be empty.", nameof(userId));
        }

        return new ReviewerRef(userId, role);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return UserId;
        yield return Role;
    }
}
