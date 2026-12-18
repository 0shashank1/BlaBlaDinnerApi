# Menu endpoints

Controller: `Src/BlaBlaDinner.Api/Controllers/MenusController.cs`
Contracts: `Src/BlaBlaDinner.Contracts/Menus/`
Application use case: `CreateMenuCommand` / `CreateMenuCommandHandler`

Only menu **creation** is live. The designed list/get/update/lifecycle endpoints are documented below and are **not implemented** — calling them returns `404`.

---

<a id="post-apiv1hostshostidmenus"></a>

## `POST /api/v1/hosts/{hostId}/menus`

Creates a draft menu with its sections and items. `hostId` comes from the route; the JSON body supplies the rest.

### Authorization

- Requires `Authorization: Bearer <token>` (inherited `[Authorize]`).
- **No role or ownership check is performed.** The handler parses `hostId` as a GUID but never compares it with the token's `sub` claim. Any authenticated caller can create a menu for any host id. This is a current implementation limitation, not an intentional authorization rule.

### Path parameters

| Parameter | Type | Required | Notes |
|---|---|---|---|
| `hostId` | `string` → GUID | yes | Bound from route; empty/malformed values produce `Menu.Invalid` (400) |

### Request body: `CreateMenuRequest`

`CreateMenuRequest.cs:3-21`.

| Field | Type | Required | Notes |
|---|---|---|---|
| `name` | `string` | yes | FluentValidation `NotEmpty`; domain requires 3–80 chars after trim |
| `description` | `string` | no | Passed through to the menu; no validation |
| `sections` | `MenuSection[]` | yes | FluentValidation `NotEmpty`; at most 10 |

`MenuSection`:

| Field | Type | Required | Notes |
|---|---|---|---|
| `name` | `string` | yes | Domain requires non-blank; unique per menu (case-insensitive) |
| `description` | `string` | no | No validation; null becomes `""` in the response |
| `items` | `MenuItem[]` | yes in practice | At most 20 per section |

`MenuItem`:

| Field | Type | Required | Notes |
|---|---|---|---|
| `name` | `string` | yes | Domain requires non-blank; unique per section (case-insensitive) |
| `description` | `string` | no | No validation |

Example:

```json
{
  "name": "Sunday lunch",
  "description": "Home-cooked seasonal dishes",
  "sections": [
    {
      "name": "Mains",
      "description": "Served family style",
      "items": [
        { "name": "Pasta", "description": "Tomato and basil" },
        { "name": "Salad", "description": "Garden greens" }
      ]
    }
  ]
}
```

### Fixed values applied by the handler

The request cannot control these; they are set in `CreateMenuCommandHandler`:

| Value | Applied |
|---|---|
| Cuisine | `"UNKNOWN"` |
| Status | `"DRAFT"` |
| Section course type | `Other` for every section |
| Item dietary tags / allergens | empty arrays |
| Item spice level | `None` |

### Response: `MenuResponse` (200 OK)

Mapped from the `Menu` aggregate by `MenuMappingConfig`.

| Field | Type | Notes |
|---|---|---|
| `id` | `string` | Generated menu id |
| `name` | `string` | From `Menu.Title.Value` (trimmed) |
| `description` | `string` | Request description |
| `cuisine` | `string` | Always `"UNKNOWN"` for this endpoint |
| `status` | `string` | Always `"DRAFT"` for a newly created menu |
| `items` | `MenuSectionResponse[]` | Despite the name, this holds **sections** (mapped from `Menu.Sections`) |
| `hostId` | `string` | From the route |
| `createdDateTime` | `DateTime` | UTC |
| `updatedDateTime` | `DateTime` | UTC |

`MenuSectionResponse`: `id`, `name`, `description` (null → `""`), `items` (`MenuItemResponse[]`).
`MenuItemResponse`: `id`, `name`, `description`.

```json
{
  "id": "019b4d10-...",
  "name": "Sunday lunch",
  "description": "Home-cooked seasonal dishes",
  "cuisine": "UNKNOWN",
  "status": "DRAFT",
  "items": [
    {
      "id": "019b4d11-...",
      "name": "Mains",
      "description": "Served family style",
      "items": [
        { "id": "019b4d12-...", "name": "Pasta", "description": "Tomato and basil" }
      ]
    }
  ],
  "hostId": "11111111-1111-4111-8111-111111111111",
  "createdDateTime": "2026-02-01T10:00:00Z",
  "updatedDateTime": "2026-02-01T10:00:00Z"
}
```

The endpoint returns **200** even though it creates a resource; there is no `201` and no `Location` header.

### Errors

| Condition | Code | Status | Location in response |
|---|---|---|---|
| Missing JWT / invalid token | — | 401 | Authorization middleware; no ProblemDetails body guaranteed |
| Empty `hostId`, `name`, or `sections` | FluentValidation property name | 400 | `errors` key `HostId` / `Name` / `Sections` |
| Malformed/empty GUID in route | `Menu.Invalid` | 400 | `errors` key `Menu.Invalid` |
| Menu name blank or outside 3–80 chars | `Menu.Required` / `Menu.Invalid` | 400 | `errors` key `Menu.Required` / `Menu.Invalid` |
| More than 10 sections | `Menu.SectionLimit` | 400 | `errors` key `Menu.SectionLimit` |
| More than 20 items in a section | `Menu.ItemLimit` | 400 | `errors` key `Menu.ItemLimit` |
| Blank section or item name | `Menu.Required` | 400 | `errors` key `Menu.Required` |
| Duplicate section name (case-insensitive) | `Menu.DuplicateSection` | 409 | `errorCodes: ["Menu.DuplicateSection"]`, title = description |
| Duplicate item name within a section | `Menu.DuplicateItem` | 409 | `errorCodes: ["Menu.DuplicateItem"]`, title = description |
| Unexpected exception | — | 500 | ProblemDetails from `/error` |

Domain codes such as `Menu.NotOwner` and `Menu.Archived` exist but cannot be produced by this create-only handler.

Mixed error lists (for example a validation error followed by a conflict) are classified by the **first** error; see [Error handling](./ErrorHandling.md#how-an-erroror-result-becomes-a-response).

Example duplicate-name conflict (409):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Section names must be unique within a menu.",
  "status": 409,
  "traceId": "00-9c1f...-01",
  "errorCodes": ["Menu.DuplicateSection"]
}
```

### Step-by-step notes

1. Obtain a JWT via `POST /api/v1/auth/login` (see [Authentication](./Authentication.md#post-apiv1authlogin)).
2. Use a GUID for `{hostId}`; it is stored verbatim on the menu.
3. Send at least one section (`Sections` has a `NotEmpty()` validator) and keep section/item names unique within their scope.
4. Read the created ids from the 200 response; there is no separate GET endpoint to retrieve them later.

---

# Designed menu endpoints (not implemented)

> The remainder of this page documents the menu API from `blabladinner-domain-model.md` §11 / `Docs/DomainModels/Architecture.md` §10 and the `Menu` aggregate (§6.5). **None of these routes exist in the running API.** They share the live `/api/v1` prefix convention. When implemented, they should produce Problem Details exactly as documented in [Error handling](./ErrorHandling.md); the `422`/`code` format in the design sketch §8.4 is not the factory's format.

Domain rules reused by every endpoint below:

- I-MNU-1: only the owning host may modify the menu (`Menu.NotOwner`, 409).
- I-MNU-2/3/4: title 3–80 chars; ≤ 10 sections; ≤ 20 items per section; names unique within their scope (case-insensitive).
- I-MNU-5: activation requires ≥ 1 section and each section ≥ 1 item.
- I-MNU-6: `ARCHIVED` menus are immutable (`Menu.Archived`, 409).
- I-MNU-7: `displayOrder` is contiguous 1..n within each parent.
- I-MNU-8: `version` increments on every committed change; published dinners hold their own immutable `MenuSnapshot`.

<a id="post-apiv1menus"></a>

## `POST /api/v1/menus`

Canonical designed create-menu endpoint. Maps to `CreateMenu`, raising `MenuCreated`.

### Authorization

- Role: `host`. The `hostId` should come from the token's `sub`, not from the body.

### Request

```json
{
  "title": "Sunday lunch",
  "description": "Home-cooked seasonal dishes",
  "cuisine": "HYDERABADI",
  "sections": [
    {
      "name": "Mains",
      "courseType": "MAIN",
      "description": "Served family style",
      "items": [
        { "name": "Pasta", "description": "Tomato and basil", "dietaryTags": ["VEGETARIAN"], "allergens": ["GLUTEN"], "spiceLevel": "MILD" }
      ]
    }
  ]
}
```

Compared with the live `POST /api/v1/hosts/{hostId}/menus`, this contract exposes `title` instead of `name`, accepts `cuisine`, and allows section course types, item dietary tags, allergens, and spice level instead of hard-coding `UNKNOWN`/`Other`/empty.

### Response: 200 OK

The `MenuResponse` shape from the live endpoint plus `version`:

```json
{
  "id": "019b4d10-...",
  "hostId": "7f3c1a52-...",
  "title": "Sunday lunch",
  "description": "Home-cooked seasonal dishes",
  "cuisine": "HYDERABADI",
  "status": "DRAFT",
  "version": 1,
  "sections": [
    {
      "id": "019b4d11-...",
      "name": "Mains",
      "courseType": "MAIN",
      "description": "Served family style",
      "displayOrder": 1,
      "items": [
        { "id": "019b4d12-...", "name": "Pasta", "description": "Tomato and basil", "displayOrder": 1 }
      ]
    }
  ]
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Blank/short title, missing sections | `Menu.Required` / `Menu.Invalid` | 400 | `errors` key |
| > 10 sections or > 20 items per section | `Menu.SectionLimit` / `Menu.ItemLimit` | 400 | `errors` key |
| Duplicate section/item name | `Menu.DuplicateSection` / `Menu.DuplicateItem` | 409 | `errorCodes` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="get-apiv1menus"></a>

## `GET /api/v1/menus`

`ListMyMenus`. Returns the authenticated host's menus (no token → 401).

### Response: 200 OK

```json
{
  "items": [
    { "id": "019b4d10-...", "title": "Sunday lunch", "cuisine": "HYDERABADI", "status": "DRAFT", "version": 1 }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

The design sketch does not fix pagination parameters; `limit`/`cursor` are the natural convention.

<a id="get-apiv1menusmenuid"></a>

## `GET /api/v1/menus/{menuId}`

`GetMenu`. Role: `host`; owner only.

### Response: 200 OK

Same `MenuResponse` shape as `POST /api/v1/menus`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown menu | no dedicated code in `Errors.Menu` | 404 | ProblemDetails with `title` |
| Caller is not the owner | `Menu.NotOwner` | 409 | `errorCodes` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="post-apiv1menusmenuidsections"></a>

## `POST /api/v1/menus/{menuId}/sections`

`AddMenuSection`. Role: host owner.

### Request

```json
{
  "name": "Desserts",
  "courseType": "DESSERT",
  "description": "Something sweet",
  "items": []
}
```

`courseType` ∈ `STARTER`, `MAIN`, `DESSERT`, `BEVERAGE`, `OTHER`.

### Response: 200 OK

The full updated `MenuResponse` (with the new section and incremented `version`).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Blank/duplicate name | `Menu.Required` / `Menu.DuplicateSection` | 400 / 409 | `errors` / `errorCodes` |
| > 10 sections | `Menu.SectionLimit` | 400 | `errors` |
| Other than owner / archived menu | `Menu.NotOwner` / `Menu.Archived` | 409 | `errorCodes` |
| Unknown menu | — | 404 | ProblemDetails with `title` |

<a id="post-apiv1menusmenuidsectionssectioniditems"></a>

## `POST /api/v1/menus/{menuId}/sections/{sectionId}/items`

`AddMenuItem`. Role: host owner.

### Request

```json
{
  "name": "Pasta",
  "description": "Tomato and basil",
  "dietaryTags": ["VEGETARIAN"],
  "allergens": ["GLUTEN"],
  "spiceLevel": "MILD"
}
```

`spiceLevel` ∈ `NONE`, `MILD`, `MEDIUM`, `HOT`.

### Response: 200 OK

Full updated `MenuResponse`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Blank/duplicate item name | `Menu.Required` / `Menu.DuplicateItem` | 400 / 409 | `errors` / `errorCodes` |
| > 20 items in section | `Menu.ItemLimit` | 400 | `errors` |
| Section not in menu | `Menu.SectionNotFound` | 404 | `errorCodes` |
| Archived menu / non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="put-apiv1menusmenuidsectionssectionid"></a>

## `PUT /api/v1/menus/{menuId}/sections/{sectionId}`

Updates a section's name, course type, description, or display order. Role: host owner.

### Request

```json
{
  "name": "Mains",
  "courseType": "MAIN",
  "description": "Served family style",
  "displayOrder": 1
}
```

### Response: 200 OK

Full updated `MenuResponse`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid fields | `Menu.Required` / `Menu.Invalid` | 400 | `errors` |
| Duplicate name | `Menu.DuplicateSection` | 409 | `errorCodes` |
| Section not found | `Menu.SectionNotFound` | 404 | `errorCodes` |
| Non-contiguous display order | `Menu.Invalid` | 400 | `errors` |
| Archived/non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="delete-apiv1menusmenuidsectionssectionid"></a>

## `DELETE /api/v1/menus/{menuId}/sections/{sectionId}`

`RemoveMenuSection`, raising `MenuSectionRemoved`. Role: host owner. No request body.

### Response: 200 OK

Full updated `MenuResponse` (or 204 No Content; the design sketch does not fix this).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Section not found | `Menu.SectionNotFound` | 404 | `errorCodes` |
| Archived/non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="put-apiv1menusmenuidsectionssectioniditemsitemid"></a>

## `PUT /api/v1/menus/{menuId}/sections/{sectionId}/items/{itemId}`

`UpdateMenuItem`, raising `MenuItemUpdated`. Role: host owner.

### Request

```json
{
  "name": "Pasta",
  "description": "Tomato and basil",
  "dietaryTags": ["VEGETARIAN"],
  "allergens": ["GLUTEN"],
  "spiceLevel": "MILD",
  "displayOrder": 1
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid fields / duplicate name | `Menu.Required` / `Menu.Invalid` / `Menu.DuplicateItem` | 400 / 409 | `errors` / `errorCodes` |
| Section or item not found | `Menu.SectionNotFound` / `Menu.ItemNotFound` | 404 | `errorCodes` |
| Archived/non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="delete-apiv1menusmenuidsectionssectioniditemsitemid"></a>

## `DELETE /api/v1/menus/{menuId}/sections/{sectionId}/items/{itemId}`

`RemoveMenuItem`, raising `MenuItemRemoved`. Role: host owner. No request body.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Section or item not found | `Menu.SectionNotFound` / `Menu.ItemNotFound` | 404 | `errorCodes` |
| Archived/non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="post-apiv1menusmenuidreorder"></a>

## `POST /api/v1/menus/{menuId}/reorder`

`ReorderMenu`, raising `MenuReordered`. Role: host owner.

### Request

```json
{
  "sections": [
    {
      "sectionId": "019b4d11-...",
      "displayOrder": 1,
      "items": [
        { "itemId": "019b4d12-...", "displayOrder": 1 }
      ]
    }
  ]
}
```

The exact body is not fixed in the design model; the example enforces I-MNU-7 (contiguous 1..n).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Non-contiguous or unknown ids | `Menu.Invalid` / `Menu.SectionNotFound` / `Menu.ItemNotFound` | 400 / 404 | `errors` / `errorCodes` |
| Archived/non-owner | `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

<a id="post-apiv1menusmenuidactivate"></a>

## `POST /api/v1/menus/{menuId}/activate`

`ActivateMenu` → `MenuActivated`. Role: host owner. No body.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Empty menu or a section with no items (I-MNU-5) | `Menu.Invalid` | 400 | `errors` |
| Already active / archived / non-owner | `Menu.Invalid` / `Menu.Archived` / `Menu.NotOwner` | 409 | `errorCodes` |

> Design sketch §8.4 lists `MENU_NOT_ACTIVATABLE` at 422. With this repository's factory, a domain validation error is **400** and a conflict is **409**.

<a id="post-apiv1menusmenuidarchive"></a>

## `POST /api/v1/menus/{menuId}/archive`

`ArchiveMenu` → `MenuArchived`. Role: host owner. No body. Archived menus are immutable (I-MNU-6).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Already archived | `Menu.Archived` | 409 | `errorCodes` |
| Non-owner | `Menu.NotOwner` | 409 | `errorCodes` |

<a id="post-apiv1menusmenuidclone"></a>

## `POST /api/v1/menus/{menuId}/clone`

`CloneMenu` → `MenuCreated(clonedFrom)`. Role: host owner. Creates a new `DRAFT` menu with a new id and `version` 1; the published `MenuSnapshot` of a dinner is unaffected.

### Request

```json
{ "title": "Sunday lunch — autumn edition" }
```

### Response: 200 OK

New `MenuResponse` with a new `id`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid new title | `Menu.Required` / `Menu.Invalid` | 400 | `errors` |
| Source menu not found | — | 404 | ProblemDetails with `title` |
| Non-owner | `Menu.NotOwner` | 409 | `errorCodes` |

### Notes

- `Menu.SnapshotUnavailable` (409) exists in `Errors.Menu` for dinners trying to snapshot a non-active/incomplete menu; it belongs to the Dinner context's publish flow, not to these endpoints.
