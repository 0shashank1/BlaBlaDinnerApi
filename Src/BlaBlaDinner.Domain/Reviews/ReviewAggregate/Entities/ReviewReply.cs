using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate.Entities;

/// <summary>The single public reply allowed on a review (I-REV-7).</summary>
public sealed class ReviewReply : Entity<Guid>
{
    public const int MaxBodyLength = 2000;

    public Guid AuthorId { get; } = default!;
    public string Body { get; } = default!;
    public DateTime RepliedAtUtc { get; }

    private ReviewReply() { }

    private ReviewReply(Guid id, Guid authorId, string body, DateTime repliedAtUtc) : base(id)
    {
        AuthorId = authorId;
        Body = body;
        RepliedAtUtc = repliedAtUtc;
    }

    public static ErrorOr<ReviewReply> Create(Guid authorId, string body, DateTime repliedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > MaxBodyLength)
        {
            return Errors.Review.Invalid(
                "Reply body", $"Reply body must be 1..{MaxBodyLength} characters.");
        }

        return new ReviewReply(Guid.CreateVersion7(), authorId, body.Trim(), repliedAtUtc);
    }

    public static ReviewReply Rehydrate(Guid id, Guid authorId, string body, DateTime repliedAtUtc) =>
        new(id, authorId, body, repliedAtUtc);
}
