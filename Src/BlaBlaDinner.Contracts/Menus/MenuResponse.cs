namespace BlaBlaDinner.Contracts.Menus;

public record MenuResponse(
    string Id,
    string HostId,
    string Title,
    string Description,
    string Cuisine,
    string Status,
    int Version,
    string? ClonedFrom,
    List<MenuSectionResponse> Sections,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public record MenuSectionResponse(
    string Id,
    string Name,
    string CourseType,
    string? Description,
    int DisplayOrder,
    List<MenuItemResponse> Items);

public record MenuItemResponse(
    string Id,
    string Name,
    string Description,
    int DisplayOrder,
    List<string> DietaryTags,
    List<string> Allergens,
    string SpiceLevel);
