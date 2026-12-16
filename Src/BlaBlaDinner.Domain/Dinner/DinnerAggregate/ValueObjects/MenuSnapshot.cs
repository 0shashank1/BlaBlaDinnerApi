using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Dinner-context copy of the Menu context's published language.</summary>
public sealed record MenuItemSnapshot(
    string Name,
    string Description,
    int DisplayOrder,
    IReadOnlyList<string> DietaryTags,
    IReadOnlyList<string> Allergens,
    string SpiceLevel);

/// <summary>Dinner-context copy of a menu section snapshot.</summary>
public sealed record MenuSectionSnapshot(
    string Name,
    string CourseType,
    string? Description,
    int DisplayOrder,
    IReadOnlyList<MenuItemSnapshot> Items);

/// <summary>
/// Immutable copy of a menu's content captured at publish time (I-DIN-10). The Dinner context
/// owns this replica so it does not depend on the Menu context; the Menu ACL supplies its content.
/// </summary>
public sealed class MenuSnapshot : ValueObject
{
    public string Title { get; }
    public string Cuisine { get; }
    public Guid SourceMenuId { get; }
    public int SourceVersion { get; }
    public DateTime CapturedAtUtc { get; }
    public IReadOnlyList<MenuSectionSnapshot> Sections { get; }

    public MenuSnapshot(
        string title,
        string cuisine,
        Guid sourceMenuId,
        int sourceVersion,
        DateTime capturedAtUtc,
        IEnumerable<MenuSectionSnapshot> sections)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Snapshot title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(cuisine))
        {
            throw new ArgumentException("Snapshot cuisine is required.", nameof(cuisine));
        }

        if (sourceMenuId == Guid.Empty)
        {
            throw new ArgumentException("Source menu id cannot be empty.", nameof(sourceMenuId));
        }

        if (sourceVersion < 1)
        {
            throw new ArgumentException("Source version must be at least 1.", nameof(sourceVersion));
        }

        Title = title.Trim();
        Cuisine = cuisine.Trim();
        SourceMenuId = sourceMenuId;
        SourceVersion = sourceVersion;
        CapturedAtUtc = capturedAtUtc;
        Sections = sections.ToList().AsReadOnly();
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Title;
        yield return Cuisine;
        yield return SourceMenuId;
        yield return SourceVersion;
        yield return CapturedAtUtc;
        yield return string.Join("|", Sections.Select(section =>
            $"{section.Name}:{section.CourseType}:{section.DisplayOrder}[" +
            string.Join(";", section.Items.Select(item =>
                $"{item.Name},{item.DisplayOrder},{item.SpiceLevel}")) + "]"));
    }
}
