using BlaBlaDinner.Domain.Common.Models;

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

    public static ReviewText Create(string? title, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Review body is required.", nameof(body));
        }

        var value = body.Trim();
        if (value.Length > MaxBodyLength)
        {
            throw new ArgumentException($"Review body cannot exceed {MaxBodyLength} characters.", nameof(body));
        }

        var titleValue = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        if (titleValue is { Length: > MaxTitleLength })
        {
            throw new ArgumentException($"Review title cannot exceed {MaxTitleLength} characters.", nameof(title));
        }

        return new ReviewText(titleValue, value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Title ?? string.Empty;
        yield return Body;
    }
}
