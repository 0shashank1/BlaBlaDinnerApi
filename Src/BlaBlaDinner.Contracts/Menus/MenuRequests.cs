namespace BlaBlaDinner.Contracts.Menus;

public record AddMenuSectionRequest(
    string Name,
    string? CourseType,
    string? Description);

public record UpdateMenuSectionRequest(
    string Name,
    string? Description);

public record AddMenuItemRequest(
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel);

public record UpdateMenuItemRequest(
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel);

public record ReorderMenuRequest(
    List<Guid> SectionOrder,
    List<ReorderMenuSectionItemsRequest> ItemOrder);

public record ReorderMenuSectionItemsRequest(
    Guid SectionId,
    List<Guid> ItemIds);
