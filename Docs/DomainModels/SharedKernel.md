# Shared Kernel & Tactical Design Rules

> Source: `blabladinner-domain-model.md` §6.1, §6.2, §7.1 and Appendix A.

---

## 1. Aggregate design rules applied

1. **Protect true invariants inside one transaction boundary** (e.g. `reservedSlots ≤ totalSlots` lives in `Dinner`).
2. **Keep aggregates small**; reference other aggregates **by identity only**.
3. **One aggregate per transaction**; cross-aggregate consistency is **eventual** via domain events (outbox).
4. **Optimistic concurrency** via an integer `version` on every aggregate root.
5. **Value Objects are immutable**, validated on construction, compared by value.
6. Aggregates raise **domain events** in-memory; the application layer persists state + outbox atomically.
7. Repositories are **interfaces in the domain layer**, implemented in infrastructure.

A module's `domain/` has **zero imports** from `application/`, `infrastructure/`, `presentation/`, or from other modules — except the shared kernel. Cross-module communication goes through published events or an application-layer facade.

---

## 2. Shared kernel value objects

| Value Object | Fields | Rules |
|---|---|---|
| `Money` | `amount: int` (minor units), `currency: ISO-4217` | `amount ≥ 0`; same-currency arithmetic only; rounding `HALF_UP` |
| `GeoPoint` | `latitude`, `longitude` | `lat ∈ [-90, 90]`, `lon ∈ [-180, 180]`; WGS-84 |
| `Address` | `line1`, `line2?`, `locality`, `city`, `region`, `postalCode`, `countryCode` | Required: `line1`, `city`, `countryCode` (ISO-3166-1 alpha-2) |
| `Distance` | `meters: int` | `≥ 0`; conversion helpers |
| `TimeZoneId` | IANA string | Must be a valid zone |
| `DateTimeUtc` | ISO-8601 UTC instant | Always UTC |
| `SlotCount` | `value: int` | `≥ 1` |
| `Rate` | `value: decimal` (`0.10` = 10 %) | `0 ≤ value ≤ 1` |
| `RatingScore` | `value: int` | `1 ≤ value ≤ 5` |
| `UserId`, `HostId`, `GuestId` | UUID v7 | `HostId` and `GuestId` are typed wrappers of the same `UserId` (1:1 shared key) |
| `Version` | `int` | Optimistic lock, starts at 1 |
| `DomainEvent` (base) | `eventId`, `occurredAt`, `aggregateId`, `aggregateVersion` | Immutable |

---

## 3. Enumerations

Enums are serialised in `UPPER_SNAKE_CASE`.

| Enum | Values |
|---|---|
| `Role` | `GUEST`, `HOST`, `ADMIN` |
| `AccountStatus` | `ACTIVE`, `SUSPENDED` |
| `MenuStatus` | `DRAFT`, `ACTIVE`, `ARCHIVED` |
| `CourseType` | `STARTER`, `MAIN`, `DESSERT`, `BEVERAGE`, `OTHER` |
| `DietaryTag` | `VEGETARIAN`, `VEGAN`, `NON_VEGETARIAN`, `HALAL`, `JAIN`, `GLUTEN_FREE`, `DAIRY_FREE`, `NUT_FREE` |
| `Allergen` | `GLUTEN`, `DAIRY`, `NUTS`, `PEANUTS`, `EGGS`, `SOY`, `FISH`, `SHELLFISH`, `SESAME`, `MUSTARD` |
| `SpiceLevel` | `NONE`, `MILD`, `MEDIUM`, `HOT` |
| `DinnerStatus` | `DRAFT`, `PUBLISHED`, `BOOKING_CLOSED`, `CANCELLED`, `COMPLETED` |
| `AllocationStatus` | `RESERVED`, `RELEASED` |
| `BookingMode` | `INSTANT`, `REQUIRES_APPROVAL` |
| `CancellationPolicyType` | `FLEXIBLE`, `MODERATE`, `STRICT` |
| `BookingStatus` | `REQUESTED`, `PENDING_HOST_APPROVAL`, `CONFIRMED`, `REJECTED`, `EXPIRED`, `CANCELLED_BY_GUEST`, `CANCELLED_BY_HOST`, `NO_SHOW`, `COMPLETED` |
| `PaymentMode` | `PAY_ON_ARRIVAL` |
| `BillLineCode` | `SEAT`, `PLATFORM_FEE`, `TAX`, `TOTAL` |
| `SubjectType` | `DINNER`, `HOST`, `MENU`, `GUEST` |
| `ReviewStatus` | `PUBLISHED`, `HIDDEN` |
| `SlotStatus` | `OPEN`, `COMPLETED`, `EXPIRED` |
| `VerificationStatus` | `UNVERIFIED`, `VERIFIED`, `REVOKED` |

---

## 4. JSON Schema (draft 2020-12)

Aggregate JSON documents reference these definitions via `$ref`.

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://api.blabladinner.example/schemas/shared-kernel.json",
  "title": "BlaBlaDinner shared kernel",
  "$defs": {
    "Uuid": {
      "type": "string",
      "pattern": "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$"
    },
    "InstantUtc": {
      "type": "string",
      "format": "date-time",
      "pattern": "Z$"
    },
    "Money": {
      "type": "object",
      "required": ["amount", "currency"],
      "additionalProperties": false,
      "properties": {
        "amount": { "type": "integer", "minimum": 0, "description": "Minor units, e.g. paise" },
        "currency": { "type": "string", "pattern": "^[A-Z]{3}$" }
      }
    },
    "GeoPoint": {
      "type": "object",
      "required": ["latitude", "longitude"],
      "additionalProperties": false,
      "properties": {
        "latitude": { "type": "number", "minimum": -90, "maximum": 90 },
        "longitude": { "type": "number", "minimum": -180, "maximum": 180 }
      }
    },
    "Address": {
      "type": "object",
      "required": ["line1", "city", "countryCode"],
      "additionalProperties": false,
      "properties": {
        "line1": { "type": "string", "minLength": 1, "maxLength": 120 },
        "line2": { "type": ["string", "null"], "maxLength": 120 },
        "locality": { "type": ["string", "null"], "maxLength": 80 },
        "city": { "type": "string", "minLength": 1, "maxLength": 80 },
        "region": { "type": ["string", "null"], "maxLength": 80 },
        "postalCode": { "type": ["string", "null"], "maxLength": 20 },
        "countryCode": { "type": "string", "pattern": "^[A-Z]{2}$" }
      }
    },
    "PublicArea": {
      "type": "object",
      "required": ["locality", "approximatePoint", "radiusMeters"],
      "additionalProperties": false,
      "properties": {
        "locality": { "type": "string" },
        "approximatePoint": { "$ref": "#/$defs/GeoPoint" },
        "radiusMeters": { "type": "integer", "minimum": 100, "maximum": 2000 }
      }
    },
    "Rate": { "type": "number", "minimum": 0, "maximum": 1 },
    "SlotCount": { "type": "integer", "minimum": 1, "maximum": 30 },
    "RatingScore": { "type": "integer", "minimum": 1, "maximum": 5 },
    "SubjectRef": {
      "type": "object",
      "required": ["type", "id"],
      "additionalProperties": false,
      "properties": {
        "type": { "enum": ["DINNER", "HOST", "MENU", "GUEST"] },
        "id": { "$ref": "#/$defs/Uuid" }
      }
    },
    "Actor": {
      "type": "object",
      "required": ["userId", "role"],
      "additionalProperties": false,
      "properties": {
        "userId": { "type": "string" },
        "role": { "enum": ["GUEST", "HOST", "ADMIN", "SYSTEM"] }
      }
    },
    "EventEnvelope": {
      "type": "object",
      "required": ["eventId", "eventType", "eventVersion", "occurredAt", "producer", "aggregate", "payload"],
      "properties": {
        "eventId": { "$ref": "#/$defs/Uuid" },
        "eventType": { "type": "string", "pattern": "^[a-z]+\\.[a-z-]+\\.v[0-9]+$" },
        "eventVersion": { "type": "integer", "minimum": 1 },
        "occurredAt": { "$ref": "#/$defs/InstantUtc" },
        "producer": { "type": "string" },
        "aggregate": {
          "type": "object",
          "required": ["type", "id", "version"],
          "properties": {
            "type": { "type": "string" },
            "id": { "type": "string" },
            "version": { "type": "integer", "minimum": 1 }
          }
        },
        "correlationId": { "$ref": "#/$defs/Uuid" },
        "causationId": { "$ref": "#/$defs/Uuid" },
        "actor": { "$ref": "#/$defs/Actor" },
        "payload": { "type": "object" }
      }
    }
  }
}
```
