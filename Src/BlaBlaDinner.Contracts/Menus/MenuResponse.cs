namespace BlaBlaDinner.Contracts.Menus;

public record MenuResponse(
    string Id,
    string Name,
    string Description,
    string Cuisine,
    string Status,
    List<MenuSectionResponse> Items,
    string HostId,
    DateTime CreatedDateTime,
    DateTime UpdatedDateTime
);

public record MenuSectionResponse(
    string Id,
    string Name,
    string Description,
    List<MenuItemResponse> Items
);

public record MenuItemResponse(
    string Id,
    string Name,
    string Description
);
