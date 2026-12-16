using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

public sealed class PhotoUrl : ValueObject
{
    public string? Value { get; }

    private PhotoUrl(string? value)
    {
        Value = value;
    }

    public static PhotoUrl Create(string? url)
    {
        var value = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        return new PhotoUrl(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value ?? string.Empty;
    }
}
