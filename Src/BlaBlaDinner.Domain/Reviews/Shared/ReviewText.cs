using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>Optional title and a required body of at most 2000 characters.</summary>
public sealed class ReviewText : ValueObject
{
    public const int MaxBodyLength = 2000;
    public const int MaxTitleLength = 120;

    public string? Title { get; }
    public string Body { get; }

    private ReviewText(string? title, string body)
    {
        Title = title;
        Body = body;
    }

    public static ErrorOr<ReviewText> Create(string? title, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return Errors.Review.Required("Review body");
        }

        var value = body.Trim();
        if (value.Length > MaxBodyLength)
        {
            return Errors.Review.Invalid(
                "Review body", $"Review body cannot exceed {MaxBodyLength} characters.");
        }

        var titleValue = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        if (titleValue is { Length: > MaxTitleLength })
        {
            return Errors.Review.Invalid(
                "Review title", $"Review title cannot exceed {MaxTitleLength} characters.");
        }

        return new ReviewText(titleValue, value);
    }

    public static ReviewText Rehydrate(string? title, string body) => new(title, body);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Title ?? string.Empty;
        yield return Body;
    }
}
