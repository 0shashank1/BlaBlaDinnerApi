# Menu Aggregate

| | |
|---|---|
| **Bounded context** | Menu — *Supporting* subdomain |
| **Aggregate root** | `Menu` (`menuId`) |
| **Child entities** | `MenuSection` (`sectionId`, a.k.a. sub-menu), `MenuItem` (`itemId`) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.5, §7.4 |

---

## 1. Purpose

`Menu` is a reusable, host-owned catalogue of food with the structure **Menu → Section (sub-menu) → Item**. A host authors it once and attaches it to many dinners. When a dinner is published, an immutable `MenuSnapshot` is captured into the `Dinner`; later menu edits never change already-published dinners.

---

## 2. Structure

```
Menu (root)
 └── MenuSection*   (a.k.a. sub-menu)
      └── MenuItem*
```

```csharp
class Menu                              // aggregate root
{
    MenuId        MenuId;
    HostId        HostId;
    MenuTitle     Title;                 // 3..80 chars
    string        Description;
    Cuisine       Cuisine;
    MenuStatus    Status;                // DRAFT | ACTIVE | ARCHIVED
    MenuId?       ClonedFrom;
    MenuSection[] Sections;              // <= 10
    int           Version;

    static Menu Create(hostId, title, description, cuisine);
    MenuSection AddSection(name, courseType, description, actorId);
    void RenameSection(sectionId, name, actorId);
    void RemoveSection(sectionId, actorId);
    MenuItem AddItem(sectionId, name, description, tags, allergens, spiceLevel, actorId);
    void UpdateItem(sectionId, itemId, ..., actorId);
    void RemoveItem(sectionId, itemId, actorId);
    void Reorder(sectionOrder, itemOrder, actorId);
    void Activate(actorId);              // raises MenuActivated, guard: every section has >= 1 item
    void Archive(actorId);               // raises MenuArchived, archived menus are immutable
    Menu Clone(actorId);                 // raises MenuCreated with clonedFrom
}
```

| Element | Details |
|---|---|
| **Root** | `Menu` (`menuId`, `hostId`, `version`) |
| **Entities** | `MenuSection` (`sectionId`, `name`, `courseType`, `description?`, `displayOrder`) · `MenuItem` (`itemId`, `name`, `description`, `displayOrder`) |
| **Value objects** | `MenuTitle`, `Cuisine`, `CourseType` {`STARTER`,`MAIN`,`DESSERT`,`BEVERAGE`,`OTHER`}, `DietaryTag`, `Allergen`, `SpiceLevel` {`NONE`,`MILD`,`MEDIUM`,`HOT`}, `DisplayOrder`, `MenuStatus` {`DRAFT`,`ACTIVE`,`ARCHIVED`}, `MenuSnapshot` |
| **Domain service** | `MenuSnapshotFactory` → creates an immutable `MenuSnapshot` (published language for the Dinner context) |

### Value object rules

| Value object | Rule |
|---|---|
| `MenuTitle` | 3–80 characters. |
| `CourseType` | `STARTER`, `MAIN`, `DESSERT`, `BEVERAGE`, `OTHER`. |
| `DietaryTag` / `Allergen` | Controlled vocabularies (see [Shared Kernel](./SharedKernel.md#3-enumerations)); mandatory allergen declaration per item (H11). |
| `SpiceLevel` | `NONE`, `MILD`, `MEDIUM`, `HOT`. |
| `DisplayOrder` | Contiguous `1..n` within the parent section/menu. |
| `MenuStatus` | `DRAFT` → `ACTIVE` → `ARCHIVED`; `ARCHIVED` menus are immutable and disappear from pickers. |
| `MenuSnapshot` | Immutable copy of title, cuisine, sections, items and tags, captured at dinner publish time; referenced by `menuId` + `menuVersion`. |

---

## 3. Invariants

- **I-MNU-1:** Only the owning host can modify the menu (`menu.hostId == actorId`).
- **I-MNU-2:** Title is 3–80 characters.
- **I-MNU-3:** At most 10 sections per menu; at most 20 items per section.
- **I-MNU-4:** Section names unique within a menu; item names unique within a section (case-insensitive).
- **I-MNU-5:** `ACTIVE` requires ≥ 1 section and every section ≥ 1 item.
- **I-MNU-6:** `ARCHIVED` menus are immutable.
- **I-MNU-7:** `displayOrder` is contiguous (`1..n`) within its parent.
- **I-MNU-8:** `version` increments on every committed change; published dinners keep their own snapshot and are unaffected by later edits.

---

## 4. Commands → events

| Command | Event(s) |
|---|---|
| `CreateMenu` | `MenuCreated` |
| `AddMenuSection` | `MenuSectionAdded` |
| `RenameMenuSection` | `MenuSectionRenamed` |
| `RemoveMenuSection` | `MenuSectionRemoved` |
| `AddMenuItem` | `MenuItemAdded` |
| `UpdateMenuItem` | `MenuItemUpdated` |
| `RemoveMenuItem` | `MenuItemRemoved` |
| `ReorderMenu` | `MenuReordered` |
| `ActivateMenu` | `MenuActivated` |
| `ArchiveMenu` | `MenuArchived` |
| `CloneMenu` | `MenuCreated` (with `clonedFrom`) |

All menu events project into `MyMenusView` for `ListMyMenus`. The `MenuSnapshotFactory` is exposed to the Dinner module through an **Open Host Service / ACL** (`MenuQueryFacade.getSnapshot(menuId, hostId)`).

---

## 5. User stories served

| Story | Use case | Acceptance notes |
|---|---|---|
| US-MNU-01 · Create menu | `CreateMenu` | Starts `DRAFT`, belongs to host, title 3–80 chars. |
| US-MNU-02 · Add section | `AddMenuSection` | Section name unique in menu; ≤ 10 sections; has `courseType`. |
| US-MNU-03 · Add item | `AddMenuItem` | Item name unique in section; ≤ 20 items/section; controlled tags and allergens. |
| US-MNU-04 · Edit/reorder/remove | `UpdateMenuItem`, `RemoveMenuItem`, `RenameMenuSection`, `RemoveMenuSection`, `ReorderMenu` | Never alters published dinners; each change increments `version`. |
| US-MNU-05 · Activate menu | `ActivateMenu` | Requires ≥ 1 section and every section ≥ 1 item; otherwise `MENU_NOT_ACTIVATABLE`. |
| US-MNU-06 · Clone menu | `CloneMenu` | Copies a menu quickly. |
| US-MNU-07 · Archive menu | `ArchiveMenu` | Hides from pickers, keeps history. |
| US-MNU-08 · List my menus | `ListMyMenus` | Query over `MyMenusView`. |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `MenuRepository` | `nextId()`, `findById`, `findByHost(hostId, status?)`, `save(menu, expectedVersion)` |
| `MenuSnapshotProvider` (application port in Dinner) | Implemented by `MenuQueryFacade` (ACL) — returns the snapshot only for an `ACTIVE`, host-owned menu |

---

## 7. JSON document

```json
{
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "version": 7,
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "title": "Deccan Home Feast",
  "description": "A seven-course homestyle Hyderabadi spread, cooked fresh on the day.",
  "cuisine": "HYDERABADI",
  "status": "ACTIVE",
  "clonedFrom": null,
  "sections": [
    {
      "sectionId": "5b7e2d90-3333-4d3b-9f02-00000000a001",
      "name": "Starters",
      "courseType": "STARTER",
      "description": "Crisp, tangy bites to begin.",
      "displayOrder": 1,
      "items": [
        {
          "itemId": "5b7e2d90-3333-4d3b-9f02-00000000b001",
          "name": "Mirchi Bajji",
          "description": "Gram-flour battered chillies stuffed with tamarind and sesame.",
          "displayOrder": 1,
          "dietaryTags": ["VEGETARIAN", "VEGAN", "GLUTEN_FREE"],
          "allergens": ["SESAME"],
          "spiceLevel": "MEDIUM"
        },
        {
          "itemId": "5b7e2d90-3333-4d3b-9f02-00000000b002",
          "name": "Dahi ke Kabab",
          "description": "Hung-curd kababs shallow fried until golden.",
          "displayOrder": 2,
          "dietaryTags": ["VEGETARIAN"],
          "allergens": ["DAIRY", "GLUTEN"],
          "spiceLevel": "MILD"
        }
      ]
    },
    {
      "sectionId": "5b7e2d90-3333-4d3b-9f02-00000000a002",
      "name": "Mains",
      "courseType": "MAIN",
      "description": "Slow-cooked classics.",
      "displayOrder": 2,
      "items": [
        {
          "itemId": "5b7e2d90-3333-4d3b-9f02-00000000b003",
          "name": "Chicken Dum Biryani",
          "description": "Basmati and chicken sealed and cooked on dum with saffron.",
          "displayOrder": 1,
          "dietaryTags": ["NON_VEGETARIAN", "HALAL", "GLUTEN_FREE"],
          "allergens": ["DAIRY"],
          "spiceLevel": "MEDIUM"
        },
        {
          "itemId": "5b7e2d90-3333-4d3b-9f02-00000000b004",
          "name": "Bagara Baingan",
          "description": "Baby aubergines in a peanut-sesame-tamarind gravy.",
          "displayOrder": 2,
          "dietaryTags": ["VEGETARIAN", "VEGAN", "GLUTEN_FREE"],
          "allergens": ["PEANUTS", "SESAME"],
          "spiceLevel": "MEDIUM"
        }
      ]
    },
    {
      "sectionId": "5b7e2d90-3333-4d3b-9f02-00000000a003",
      "name": "Desserts",
      "courseType": "DESSERT",
      "description": "Something sweet to finish.",
      "displayOrder": 3,
      "items": [
        {
          "itemId": "5b7e2d90-3333-4d3b-9f02-00000000b005",
          "name": "Double ka Meetha",
          "description": "Fried bread pudding soaked in saffron milk and nuts.",
          "displayOrder": 1,
          "dietaryTags": ["VEGETARIAN"],
          "allergens": ["DAIRY", "GLUTEN", "NUTS"],
          "spiceLevel": "NONE"
        }
      ]
    }
  ],
  "createdAt": "2026-12-10T07:30:00Z",
  "updatedAt": "2026-12-17T18:45:00Z"
}
```

---

## 8. Database tables

One row for the menu root plus owned section and item rows. IDs are UUID v7 and database-generated values are never used. The `MenuSnapshot` is a published-language copy produced by `MenuSnapshotFactory`; it is **not** stored here — Dinner keeps its own immutable local replica at publish time (I-DIN-10).

### `Menus`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `MenuId.Value`, never database-generated |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `HostId` | `uuid` | Required; identity-only reference to `HostProfile` |
| `Title` | `varchar(80)` | Required; `MenuTitle.Value` (3–80 chars) |
| `Description` | `text` | Required; may be empty |
| `Cuisine` | `varchar(200)` | Required; `Cuisine.Value` |
| `Status` | `varchar(20)` | `MenuStatus.Name` — `DRAFT` / `ACTIVE` / `ARCHIVED` |
| `ClonedFrom` | `uuid` | Nullable; source `MenuId` when this menu was cloned |
| `CreatedAtUtc` | `timestamptz` | Required |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; index on (`HostId`, `Status`) for a host's menu list.
- The ≤ 10 sections, ≤ 20 items per section and "ARCHIVED is immutable" rules (I-MNU-6/7/8) are aggregate invariants, not database constraints.

### `MenuSections`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `MenuSectionId.Value` |
| `MenuId` | `uuid` | Required FK → `Menus.Id`, `ON DELETE CASCADE` |
| `Name` | `varchar(200)` | Required |
| `CourseType` | `varchar(20)` | `CourseType.Name` — `STARTER` / `MAIN` / `DESSERT` / `BEVERAGE` / `OTHER` |
| `Description` | `text` | Nullable |
| `DisplayOrder` | `integer` | Required; `DisplayOrder.Value` |

**Indexes / constraints**
- PK on `Id`; index on `MenuId`; UNIQUE on (`MenuId`, `DisplayOrder`) to make presentation order stable.

### `MenuItems`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `MenuItemId.Value` |
| `MenuSectionId` | `uuid` | Required FK → `MenuSections.Id`, `ON DELETE CASCADE` |
| `Name` | `varchar(200)` | Required |
| `Description` | `text` | Required; may be empty |
| `DisplayOrder` | `integer` | Required |
| `DietaryTags` | `text[]` | `DietaryTag.Name` values |
| `Allergens` | `text[]` | `Allergen.Name` values |
| `SpiceLevel` | `varchar(20)` | `SpiceLevel.Name` — `NONE` / `MILD` / `MEDIUM` / `HOT` |

**Indexes / constraints**
- PK on `Id`; index on `MenuSectionId`; UNIQUE on (`MenuSectionId`, `DisplayOrder`).

---

## 9. Design notes

- **Why sections and items are inside the Menu aggregate:** the activation rule (every section has an item), case-insensitive uniqueness and contiguous ordering all span the whole tree. The tree is small (≤ 200 items) and edited by one host, so contention is negligible.
- **Snapshot boundary:** a menu change and a published dinner are intentionally **eventually consistent** — the dinner holds `menuId`, `menuVersion` and an immutable `MenuSnapshot`, so it can serve a stable detail view even while the host edits the live menu (I-MNU-8).
- **Menu rating** is aggregated by `menuId` across all dinners using that menu, not by menu version (H9).
