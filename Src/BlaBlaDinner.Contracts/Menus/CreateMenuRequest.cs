namespace BlaBlaDinner.Contracts.Menus;

public record CreateMenuRequest(
    string Title,
    string? Description,
    string? Cuisine,
    List<CreateMenuSectionRequest> Sections);

public record CreateMenuSectionRequest(
    string Name,
    string? CourseType,
    string? Description,
    List<CreateMenuItemRequest>? Items);

public record CreateMenuItemRequest(
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel);
