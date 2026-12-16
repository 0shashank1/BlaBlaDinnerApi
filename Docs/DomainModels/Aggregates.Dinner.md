# Dinner Aggregate

| | |
|---|---|
| **Bounded context** | Dinner Hosting — *Core* subdomain |
| **Aggregate root** | `Dinner` (`dinnerId`) |
| **Child entity** | `SeatAllocation` (`allocationId`, `bookingId`) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.6, §7.5 |

---

## 1. Purpose

`Dinner` is a scheduled, located, priced event hosted by a host and based on a menu. It owns the **slot inventory** — the single most important consistency boundary in the system — plus schedule, venue, pricing basis and policies. It never stores bookings or bills; it stores only `SeatAllocation` records that represent reserved slots for a `bookingId`.

---

## 2. Structure

```csharp
class Dinner                            // aggregate root
{
    DinnerId        DinnerId;
    HostId          HostId;
    DinnerStatus    Status;              // DRAFT | PUBLISHED | BOOKING_CLOSED | CANCELLED | COMPLETED
    DinnerTitle     Title;
    DinnerDescription Description;
    MenuRef         MenuRef;             // menuId + menuVersion
    MenuSnapshot    MenuSnapshot;        // immutable, captured at publish
    DinnerSchedule  Schedule;            // startAt, endAt, timeZone, bookingClosesAt
    Venue           Venue;               // exact Address + GeoPoint + PublicArea + accessNotes
    Capacity        Capacity;            // totalSlots, min/maxSlotsPerBooking
    Pricing         Pricing;             // pricePerSlot (Money), pricingVersion
    BookingPolicy   BookingPolicy;       // INSTANT | REQUIRES_APPROVAL, approvalTimeoutHours
    CancellationPolicy CancellationPolicy;
    HouseRule[]     HouseRules;
    DietaryTag[]    DietaryTags;
    CuisineTag[]    CuisineTags;
    SeatAllocation[] Allocations;        // child entities
    int             Version;

    // derived, not persisted
    int ReservedSlots  => Allocations.Where(RESERVED).Sum(slots);
    int AvailableSlots => Capacity.TotalSlots - ReservedSlots;
    bool IsSoldOut     => AvailableSlots == 0;

    static Dinner Draft(...);
    void SetVenue(Venue venue, actorId);
    void SetSchedule(DinnerSchedule schedule, actorId);
    void SetCapacityAndPrice(Capacity capacity, Money price, actorId);  // increments pricingVersion
    void SetPolicies(...);
    void Publish(MenuSnapshot snapshot, Instant now, actorId);         // raises DinnerPublished
    void ChangeDetails(..., actorId);                                  // raises DinnerDetailsChanged
    void CloseBooking(actorId) / ReopenBooking(actorId);
    void ReserveSeats(bookingId, guestId, slots, expectedPricingVersion, now, actorId);
                                                                       // raises SeatsReserved | SeatsReservationRejected
    void ReleaseSeats(bookingId, now);                                 // raises SeatsReleased (no-op if already released)
    void Cancel(reason, actorId);                                      // raises DinnerCancelled
    void Complete(now, actorId);                                       // raises DinnerCompleted
}

class SeatAllocation                    // local entity
{
    AllocationId   AllocationId;
    BookingId      BookingId;
    GuestId        GuestId;
    int            Slots;
    AllocationStatus Status;            // RESERVED | RELEASED
    Instant        ReservedAt;
    Instant?       ReleasedAt;
}
```

| Element | Details |
|---|---|
| **Root** | `Dinner` (`dinnerId`, `hostId`, `version`) |
| **Entities** | `SeatAllocation` (`allocationId`, `bookingId`, `guestId`, `slots`, `status` {`RESERVED`,`RELEASED`}, `reservedAt`, `releasedAt?`) |
| **Value objects** | `MenuRef` (`menuId`, `menuVersion`) · `MenuSnapshot` · `DinnerTitle` · `DinnerDescription` · `DinnerSchedule` (`startAt`, `endAt`, `timeZone`, `bookingClosesAt`) · `Venue` (`Address`, `GeoPoint`, `PublicArea`, `accessNotes?`) · `PublicArea` (`locality`, `approximatePoint`, `radiusMeters`) · `Capacity` (`totalSlots`, `minSlotsPerBooking`, `maxSlotsPerBooking`) · `Pricing` (`pricePerSlot: Money`, `pricingVersion`) · `BookingPolicy` (`mode`, `approvalTimeoutHours`) · `CancellationPolicy` (`type`, `freeCancellationHoursBeforeStart`) · `HouseRule[]` · `DietaryTag[]` · `CuisineTag[]` · `DinnerStatus` |
| **Derived** | `reservedSlots = Σ slots of RESERVED allocations` · `availableSlots = totalSlots − reservedSlots` · `isSoldOut = availableSlots == 0` |
| **Domain services** | `DinnerPublicationPolicy`, `PublicAreaCalculator` (fuzzes exact point → approximate area), `CancellationPolicyEvaluator` |

### Key rules per value object

| Value object | Rule |
|---|---|
| `DinnerSchedule` | `startAt < endAt`, `bookingClosesAt ≤ startAt`; publication requires `startAt ≥ now + 12 h`; IANA `timeZone`; instants stored as UTC. |
| `Venue` | Full `Address` + exact `GeoPoint` (lat ∈ [-90,90], lon ∈ [-180,180]) required before publishing. Exact address is **never** published to Discovery. |
| `PublicArea` | Derived from the exact point: `locality`, `approximatePoint` (rounded), `radiusMeters` (100–2000). This is what appears in search results and map pins. |
| `Capacity` | `1 ≤ totalSlots ≤ 30`; `1 ≤ minPerBooking ≤ maxPerBooking ≤ totalSlots`. |
| `Pricing` | `pricePerSlot.amount ≥ 0` (minor units), one currency per dinner (default INR); `pricingVersion` increments on any price change. |
| `BookingPolicy` | `INSTANT` (auto-confirm) or `REQUIRES_APPROVAL` (host decides); approval timeout default 24 h or until 6 h before start, whichever is earlier. |
| `CancellationPolicy` | `FLEXIBLE`, `MODERATE`, `STRICT`; `freeCancellationHoursBeforeStart` drives the guest `late` flag. |
| `MenuSnapshot` | Immutable copy of the menu content at publish time; `DinnerPublicationPolicy` requires the source menu to be `ACTIVE`. |

---

## 3. Invariants

- **I-DIN-1 (core):** `reservedSlots ≤ totalSlots` at all times.
- **I-DIN-2:** At most one `RESERVED` allocation per `bookingId` (idempotency) and per `guestId`.
- **I-DIN-3:** Seats can be reserved only when `status = PUBLISHED`, `now < bookingClosesAt`, and `guestId ≠ hostId`.
- **I-DIN-4:** `minSlotsPerBooking ≤ slots ≤ maxSlotsPerBooking`.
- **I-DIN-5:** Publish requires an ACTIVE menu snapshot, full venue, `startAt ≥ now + 12h`, capacity and price.
- **I-DIN-6:** `totalSlots` can never be set below `reservedSlots`.
- **I-DIN-7:** Schedule and venue are frozen while any `RESERVED` allocation exists.
- **I-DIN-8:** `startAt < endAt` and `bookingClosesAt ≤ startAt`.
- **I-DIN-9:** `pricingVersion` increments on price change; `reserveSeats(expectedPricingVersion)` fails with `PRICE_CHANGED` on mismatch.
- **I-DIN-10:** `MenuSnapshot` is immutable after publish.
- **I-DIN-11:** `COMPLETED` and `CANCELLED` are terminal.

---

## 4. Lifecycle state machine

```mermaid
stateDiagram-v2
  [*] --> DRAFT: DinnerDrafted
  DRAFT --> PUBLISHED: DinnerPublished
  DRAFT --> CANCELLED: DinnerCancelled
  PUBLISHED --> BOOKING_CLOSED: DinnerBookingClosed
  BOOKING_CLOSED --> PUBLISHED: DinnerBookingReopened
  PUBLISHED --> CANCELLED: DinnerCancelled
  BOOKING_CLOSED --> CANCELLED: DinnerCancelled
  PUBLISHED --> COMPLETED: DinnerCompleted
  BOOKING_CLOSED --> COMPLETED: DinnerCompleted
  COMPLETED --> [*]
  CANCELLED --> [*]
```

`SOLD_OUT` is **derived** (`availableSlots == 0`), not a stored state, so releasing a seat naturally reopens availability.

---

## 5. Commands → events

| Command | Event(s) |
|---|---|
| `DraftDinner` | `DinnerDrafted` |
| `SetDinnerVenue` / `SetDinnerSchedule` / `SetDinnerCapacityAndPrice` / `SetDinnerPolicies` | `DinnerVenueSet` / `DinnerScheduleSet` / `DinnerCapacityAndPriceSet` / `DinnerPoliciesSet` |
| `PublishDinner` | `DinnerPublished` |
| `ChangeDinnerDetails` | `DinnerDetailsChanged` |
| `CloseDinnerBooking` / `ReopenDinnerBooking` | `DinnerBookingClosed` / `DinnerBookingReopened` |
| `ReserveSeats` | `SeatsReserved` \| `SeatsReservationRejected` |
| `ReleaseSeats` | `SeatsReleased` (no-op if already released) |
| `CancelDinner` | `DinnerCancelled` |
| `CompleteDinner` | `DinnerCompleted` |

### Event payloads (key fields)

| Event | Payload |
|---|---|
| `DinnerPublished` | Full public projection: `dinnerId`, `hostId`, `menuId`, title, schedule, `publicArea`, capacity, `availableSlots`, `pricePerSlot`, `pricingVersion`, `bookingMode`, `cancellationPolicy`, tags. **No exact address.** |
| `DinnerDetailsChanged` | Changed public fields, `pricingVersion` |
| `SeatsReserved` | `dinnerId`, `bookingId`, `guestId`, `slots`, `availableSlots`, `pricingVersion`, `bookingMode` |
| `SeatsReservationRejected` | `dinnerId`, `bookingId`, `reason` (`SOLD_OUT`, `BOOKING_CLOSED`, `PRICE_CHANGED`, `DINNER_NOT_AVAILABLE`) |
| `SeatsReleased` | `dinnerId`, `bookingId`, `slots`, `availableSlots` |
| `DinnerCancelled` | `dinnerId`, `reason` |
| `DinnerCompleted` | `dinnerId`, `completedAt` |

Published dinner events feed `DinnerSearchView` (Discovery, P03), the `DinnerOffer` replica (Booking, P04) and the booking saga (P05/P09).

---

## 6. Seat reservation flow (saga participant)

When `BookingRequested` is observed, policy P05 issues `ReserveSeats(bookingId, guestId, slots, expectedPricingVersion)`:

1. Dinner reloads by id and calls `reserveSeats(...)`; the aggregate checks status, booking window, host≠guest, slot range, price version and `reservedSlots + slots ≤ totalSlots`.
2. Success → creates a `RESERVED` `SeatAllocation` and raises `SeatsReserved`.
3. Failure → raises `SeatsReservationRejected(reason)`; the booking saga compensates by moving the Booking to `REJECTED`.
4. Duplicate delivery → ignored because a `RESERVED` allocation for that `bookingId` already exists (I-DIN-2).
5. `ReleaseSeats` is idempotent by `bookingId`; releasing reopens availability for search (P09, P03/P04).

See [Event Storming §4](./EventStorming.md#4-booking-saga--sequence) for the full sequence and compensation rules.

---

## 7. User stories served

| Story | Use case | Acceptance notes |
|---|---|---|
| US-DIN-01 · Create draft dinner | `DraftDinner` | References `menuId` + `menuVersion`, starts `DRAFT`; fields saved incrementally. |
| US-DIN-02 · Set venue | `SetDinnerVenue` | Address + valid `GeoPoint`; public approximate area derived; exact address hidden until confirmed booking. |
| US-DIN-03 · Configure slots and price | `SetDinnerCapacityAndPrice` | Capacity 1–30, min/max within capacity, price ≥ 0; price change increments `pricingVersion`. |
| US-DIN-04 · Set policies | `SetDinnerPolicies` | Booking mode, cancellation policy, house rules, dietary tags. |
| US-DIN-05 · Publish dinner | `PublishDinner` | ACTIVE menu, valid venue, start ≥ 12 h ahead, capacity + price; snapshot captured; `DinnerPublished` emitted. |
| US-DIN-06 · Edit published | `ChangeDinnerDetails` | Capacity ≥ reserved; schedule/venue frozen while bookings active; description/rules/tags editable anytime. |
| US-DIN-07 · Close/reopen booking | `CloseDinnerBooking`, `ReopenDinnerBooking` | Stop/resume new bookings. |
| US-DIN-08 · Cancel dinner | `CancelDinner` | Allowed in `DRAFT`, `PUBLISHED`, `BOOKING_CLOSED`; active bookings become `CANCELLED_BY_HOST`, no guest penalty. |
| US-DIN-09 · View dinner bookings | `ListDinnerBookings` | Query over `BookingListView` in Booking context. |
| US-DIN-10 · Approve/reject request | `ApproveBooking`, `RejectBooking` | For `REQUIRES_APPROVAL`; seats held until approval timeout. |
| US-DIN-11 · Record no-show | `RecordNoShow` | Handled by the Booking aggregate; feeds guest reliability. |
| US-DIN-12 · Complete dinner | `CompleteDinner` | Manual or timer at `endAt + 3 h`; opens review opportunities. |

---

## 8. Ports / repository

| Port | Methods |
|---|---|
| `DinnerRepository` | `nextId()`, `findById`, `save(dinner, expectedVersion)`, `findPublishedEndingBefore(instant)` (timer) |
| `MenuSnapshotProvider` (ACL to Menu) | Supplies the immutable snapshot on `DraftDinner`/`PublishDinner` |

**Concurrency:** save uses `UPDATE … WHERE id = :id AND version = :expected`; on `VersionConflict`, reload and retry up to 3 times. A unique constraint on `(dinner_id, booking_id)` plus the aggregate check enforce no oversell (NFR-02).

---

## 9. JSON document

```json
{
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "version": 9,
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "status": "PUBLISHED",
  "title": "Sunday Deccan Feast in Banjara Hills",
  "description": "A relaxed communal dinner at my family table with a seven-course Hyderabadi menu.",
  "menuRef": {
    "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
    "menuVersion": 7
  },
  "menuSnapshot": {
    "title": "Deccan Home Feast",
    "cuisine": "HYDERABADI",
    "sections": [
      {
        "name": "Starters",
        "courseType": "STARTER",
        "displayOrder": 1,
        "items": [
          { "name": "Mirchi Bajji", "dietaryTags": ["VEGETARIAN", "VEGAN", "GLUTEN_FREE"], "allergens": ["SESAME"], "spiceLevel": "MEDIUM" },
          { "name": "Dahi ke Kabab", "dietaryTags": ["VEGETARIAN"], "allergens": ["DAIRY", "GLUTEN"], "spiceLevel": "MILD" }
        ]
      },
      {
        "name": "Mains",
        "courseType": "MAIN",
        "displayOrder": 2,
        "items": [
          { "name": "Chicken Dum Biryani", "dietaryTags": ["NON_VEGETARIAN", "HALAL", "GLUTEN_FREE"], "allergens": ["DAIRY"], "spiceLevel": "MEDIUM" },
          { "name": "Bagara Baingan", "dietaryTags": ["VEGETARIAN", "VEGAN", "GLUTEN_FREE"], "allergens": ["PEANUTS", "SESAME"], "spiceLevel": "MEDIUM" }
        ]
      },
      {
        "name": "Desserts",
        "courseType": "DESSERT",
        "displayOrder": 3,
        "items": [
          { "name": "Double ka Meetha", "dietaryTags": ["VEGETARIAN"], "allergens": ["DAIRY", "GLUTEN", "NUTS"], "spiceLevel": "NONE" }
        ]
      }
    ],
    "capturedAt": "2026-12-18T09:00:00Z"
  },
  "schedule": {
    "startAt": "2027-01-10T14:30:00Z",
    "endAt": "2027-01-10T17:30:00Z",
    "timeZone": "Asia/Kolkata",
    "bookingClosesAt": "2027-01-09T14:30:00Z"
  },
  "venue": {
    "address": {
      "line1": "Road No. 12, Banjara Hills",
      "line2": "Flat 4B",
      "locality": "Banjara Hills",
      "city": "Hyderabad",
      "region": "Telangana",
      "postalCode": "500034",
      "countryCode": "IN"
    },
    "location": { "latitude": 17.4126, "longitude": 78.4482 },
    "publicArea": {
      "locality": "Banjara Hills",
      "approximatePoint": { "latitude": 17.413, "longitude": 78.448 },
      "radiusMeters": 500
    },
    "accessNotes": "Ring the bell at gate 2. Parking available on the street."
  },
  "capacity": {
    "totalSlots": 8,
    "minSlotsPerBooking": 1,
    "maxSlotsPerBooking": 4
  },
  "pricing": {
    "pricePerSlot": { "amount": 120000, "currency": "INR" },
    "pricingVersion": 2
  },
  "bookingPolicy": {
    "mode": "INSTANT",
    "approvalTimeoutHours": 24
  },
  "cancellationPolicy": {
    "type": "MODERATE",
    "freeCancellationHoursBeforeStart": 48
  },
  "houseRules": [
    "Please arrive within 15 minutes of the start time.",
    "Shoes off inside the house.",
    "No smoking."
  ],
  "dietaryTags": ["VEGETARIAN", "NON_VEGETARIAN", "HALAL", "GLUTEN_FREE"],
  "cuisineTags": ["HYDERABADI"],
  "seatAllocations": [
    {
      "allocationId": "8c4f1e70-4444-4e4c-a003-00000000a001",
      "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
      "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
      "slots": 3,
      "status": "RESERVED",
      "reservedAt": "2026-12-20T10:15:01Z",
      "releasedAt": null
    },
    {
      "allocationId": "8c4f1e70-4444-4e4c-a003-00000000a002",
      "bookingId": "9d5a2f80-5555-4f5d-b004-000000000002",
      "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b003",
      "slots": 2,
      "status": "RELEASED",
      "reservedAt": "2026-12-19T12:00:00Z",
      "releasedAt": "2026-12-21T07:30:00Z"
    }
  ],
  "createdAt": "2026-12-17T18:00:00Z",
  "publishedAt": "2026-12-18T09:00:00Z",
  "updatedAt": "2026-12-21T07:30:00Z"
}
```

> **Derived (not stored):** `reservedSlots = 3`, `availableSlots = 5`, `isSoldOut = false`.

---

## 10. Database tables

The root row flattens its value objects into scalar columns using the dotted field name below (e.g. `Schedule.StartAtUtc` → column `ScheduleStartAtUtc`). The immutable `MenuSnapshot` is a local published-language replica, stored as `jsonb` so it can never be edited after publish (I-DIN-10). `Version` is the optimistic-lock token; seat allocations are owned children and their count is bounded by `Capacity.TotalSlots` (≤ 30). The exact address and `GeoPoint` are stored here as **private** write-model data — `DinnerPublished` exposes only the public area.

### `Dinners`

| Field (flattened) | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `DinnerId.Value`, never database-generated |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `HostId` | `uuid` | Required; identity-only reference |
| `Status` | `varchar(20)` | `DinnerStatus.Name` — `DRAFT` / `PUBLISHED` / `BOOKING_CLOSED` / `CANCELLED` / `COMPLETED` |
| `Title` | `varchar(200)` | Required; `DinnerTitle.Value` |
| `Description` | `varchar(2000)` | Required; `DinnerDescription.Value` |
| `MenuRef.MenuId` | `uuid` | Required; identity-only reference to `Menu` |
| `MenuRef.MenuVersion` | `integer` | Required; used to detect a changed menu |
| `MenuSnapshot` | `jsonb` | Nullable until publish; immutable local replica of title, cuisine, sections and items |
| `Schedule.StartAtUtc` | `timestamptz` | Nullable while drafting |
| `Schedule.EndAtUtc` | `timestamptz` | Nullable; must be after `StartAtUtc` (I-DIN-8) |
| `Schedule.TimeZone` | `varchar(64)` | IANA time zone, e.g. `Asia/Kolkata` |
| `Schedule.BookingClosesAtUtc` | `timestamptz` | Nullable; must be before `StartAtUtc` (I-DIN-3) |
| `Venue.Address.Line1` | `varchar(300)` | Private; exact venue address |
| `Venue.Address.Line2` | `varchar(300)` | Nullable |
| `Venue.Address.Locality` | `varchar(200)` | Nullable; also used to derive the public area |
| `Venue.Address.City` | `varchar(200)` | Required |
| `Venue.Address.Region` | `varchar(200)` | Nullable |
| `Venue.Address.PostalCode` | `varchar(20)` | Nullable |
| `Venue.Address.CountryCode` | `varchar(2)` | Required; ISO-3166 alpha-2 |
| `Venue.Location.Latitude` | `double precision` | Private exact point |
| `Venue.Location.Longitude` | `double precision` | Private exact point |
| `Venue.PublicArea.Locality` | `varchar(200)` | Public projection |
| `Venue.PublicArea.ApproximateLatitude` | `double precision` | Fuzzed point from `PublicAreaCalculator` — safe to publish |
| `Venue.PublicArea.ApproximateLongitude` | `double precision` | Fuzzed point |
| `Venue.PublicArea.RadiusMeters` | `integer` | Public radius, e.g. `500` |
| `Venue.AccessNotes` | `text` | Nullable; private instructions shared after booking |
| `Capacity.TotalSlots` | `integer` | Required; ≤ 30 (I-DIN-4) |
| `Capacity.MinSlotsPerBooking` | `integer` | Required |
| `Capacity.MaxSlotsPerBooking` | `integer` | Required |
| `Pricing.Amount` | `bigint` | Minor units, e.g. `120000` |
| `Pricing.Currency` | `varchar(3)` | Required; ISO-4217 |
| `Pricing.PricingVersion` | `integer` | Required; bumped on price change (I-DIN-9) |
| `BookingPolicy.Mode` | `varchar(30)` | `INSTANT` / `REQUIRES_APPROVAL` |
| `BookingPolicy.ApprovalTimeoutHours` | `integer` | Required; default 24 |
| `CancellationPolicy.Type` | `varchar(20)` | `FLEXIBLE` / `MODERATE` / `STRICT` |
| `CancellationPolicy.FreeCancellationHoursBeforeStart` | `integer` | Required; default 48 |
| `HouseRules` | `text[]` | Host rules |
| `DietaryTags` | `text[]` | `DietaryTag.Name` values |
| `CuisineTags` | `text[]` | `CuisineTag.Value` values |
| `CreatedAtUtc` | `timestamptz` | Required |
| `PublishedAtUtc` | `timestamptz` | Nullable until publish |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; index on (`Status`, `Schedule.StartAtUtc`) for host views and the completion timer; index on `Schedule.BookingClosesAtUtc`.
- Derived (not stored): `ReservedSlots`, `AvailableSlots`, `IsSoldOut`, `SeatAllocation.IsReserved`. Availability is always recomputed from the allocation rows so it cannot drift (I-DIN-1).
- The no-oversell check, capacity floor (I-DIN-6) and schedule/venue freeze (I-DIN-7) are aggregate invariants guarded by `Version`, not database constraints.

### `DinnerSeatAllocations`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `AllocationId.Value` |
| `DinnerId` | `uuid` | Required FK → `Dinners.Id`, `ON DELETE CASCADE` |
| `BookingId` | `uuid` | Required; identity-only `BookingId` |
| `GuestId` | `uuid` | Required; identity-only `GuestId` |
| `Slots` | `integer` | Required; 1–`MaxSlotsPerBooking` |
| `Status` | `varchar(20)` | `AllocationStatus.Name` — `RESERVED` / `RELEASED` |
| `ReservedAtUtc` | `timestamptz` | Required |
| `ReleasedAtUtc` | `timestamptz` | Nullable; idempotent `ReleaseSeats` sets it once |

**Indexes / constraints**
- PK on `Id`; index on `DinnerId`.
- Partial UNIQUE on (`DinnerId`, `BookingId`) **where** `Status = 'RESERVED'` — at most one active allocation per booking (I-DIN-2, duplicate saga delivery).
- Partial UNIQUE on (`DinnerId`, `GuestId`) **where** `Status = 'RESERVED'` — one active reservation per guest (I-DIN-2).

---

## 11. Design notes

- **Why allocations live inside `Dinner`:** invariant I-DIN-1 must hold under concurrency. With ≤ 30 slots there are at most 30 allocations, so the aggregate stays small and a single optimistic-lock check guarantees no overselling.
- **Privacy boundary:** `venue.address` and `venue.location` are stored here but never published; the `DinnerPublished` event carries only `publicArea`. Exact address is returned by `GetBooking` / host queries only for a `CONFIRMED` booking or the host (see [Architecture §6](./Architecture.md#6-security-and-privacy)).
- **Menu versioning:** the dinner holds both a `MenuRef` and an immutable `MenuSnapshot`; editing the live menu cannot change a published dinner (I-MNU-8 / I-DIN-10).
- **Schedule/venue freeze** (I-DIN-7, H2): once a booking is active the host must cancel and recreate rather than move the event.
