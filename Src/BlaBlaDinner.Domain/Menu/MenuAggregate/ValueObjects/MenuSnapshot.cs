using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed record MenuItemSnapshot(
    string Name,
    string Description,
    int DisplayOrder,
    IReadOnlyList<string> DietaryTags,
    IReadOnlyList<string> Allergens,
    string SpiceLevel);

public sealed record MenuSectionSnapshot(
    string Name,
    string CourseType,
    string? Description,
    int DisplayOrder,
    IReadOnlyList<MenuItemSnapshot> Items);

/// <summary>
/// Immutable copy of a menu's content, captured when a dinner is published (I-DIN-10 / I-MNU-8).
/// Later menu edits never mutate an existing snapshot.
/// </summary>
public sealed class MenuSnapshot : ValueObject
{
    public string Title { get; }
    public string Cuisine { get; }
    public MenuId SourceMenuId { get; }
    public int SourceVersion { get; }
    public DateTime CapturedAtUtc { get; }
    public IReadOnlyList<MenuSectionSnapshot> Sections { get; }

    public MenuSnapshot(
        string title,
        string cuisine,
        MenuId sourceMenuId,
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

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Title;
        yield return Cuisine;
        yield return SourceMenuId;
        yield return SourceVersion;
        yield return string.Join("|", Sections.Select(Serialize));
    }

    private static string Serialize(MenuSectionSnapshot section) =>
        $"{section.Name}:{section.CourseType}:{section.DisplayOrder}[" +
        string.Join(";", section.Items.Select(item =>
            $"{item.Name},{item.DisplayOrder},{item.SpiceLevel}," +
            $"{string.Join("+", item.DietaryTags)},{string.Join("+", item.Allergens)}")) + "]";
}
