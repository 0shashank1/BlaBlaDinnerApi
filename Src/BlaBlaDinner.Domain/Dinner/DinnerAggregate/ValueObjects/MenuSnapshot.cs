using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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
    private MenuSnapshot()
    {
        Title = default!;
        Cuisine = default!;
        Sections = default!;
    }

    private MenuSnapshot(
        string title,
        string cuisine,
        Guid sourceMenuId,
        int sourceVersion,
        DateTime capturedAtUtc,
        IEnumerable<MenuSectionSnapshot> sections)
    {
        Title = title;
        Cuisine = cuisine;
        SourceMenuId = sourceMenuId;
        SourceVersion = sourceVersion;
        CapturedAtUtc = capturedAtUtc;
        Sections = sections.ToList().AsReadOnly();
    }

    public string Title { get; }
    public string Cuisine { get; }
    public Guid SourceMenuId { get; }
    public int SourceVersion { get; }
    public DateTime CapturedAtUtc { get; }
    public IReadOnlyList<MenuSectionSnapshot> Sections { get; }

    public static ErrorOr<MenuSnapshot> Create(
        string title,
        string cuisine,
        Guid sourceMenuId,
        int sourceVersion,
        DateTime capturedAtUtc,
        IEnumerable<MenuSectionSnapshot> sections)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Errors.Dinner.Required("Snapshot title");
        }

        if (string.IsNullOrWhiteSpace(cuisine))
        {
            return Errors.Dinner.Required("Snapshot cuisine");
        }

        if (sourceMenuId == Guid.Empty)
        {
            return Errors.Dinner.Invalid("Source menu id", "Source menu id cannot be empty.");
        }

        if (sourceVersion < 1)
        {
            return Errors.Dinner.Invalid("Source version", "Source version must be at least 1.");
        }

        return new MenuSnapshot(
            title.Trim(),
            cuisine.Trim(),
            sourceMenuId,
            sourceVersion,
            capturedAtUtc,
            sections);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuSnapshot Rehydrate(
        string title,
        string cuisine,
        Guid sourceMenuId,
        int sourceVersion,
        DateTime capturedAtUtc,
        IEnumerable<MenuSectionSnapshot> sections) =>
        new(title, cuisine, sourceMenuId, sourceVersion, capturedAtUtc, sections);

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
