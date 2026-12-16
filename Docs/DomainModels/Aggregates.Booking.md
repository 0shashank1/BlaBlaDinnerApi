# Booking Aggregate

| | |
|---|---|
| **Bounded context** | Booking & Billing — *Core* subdomain |
| **Aggregate root** | `Booking` (`bookingId`) |
| **Child entity** | `Attendee` (`attendeeId`) |
| **Value objects** | `Bill` (with `BillLine`), `PriceBasis`, `Decision`, `CancellationInfo`, and snapshotted references |
| **Local replica** | `DinnerOffer` (read model fed by Dinner events — **not** an aggregate) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.8, §7.6 |

---

## 1. Purpose

`Booking` is a guest's reservation of *N* slots for one dinner. It owns the booking lifecycle and the **immutable Bill** calculated at request time. Seat inventory is owned by the `Dinner` aggregate, so the two aggregates cooperate through a saga (see [Event Storming §4](./EventStorming.md#4-booking-saga--sequence)); cross-aggregate consistency is eventual, never transactional.

> There is **no separate Bill aggregate**. `Bill` is a value object inside `Booking`, created by `PricingService` and snapshotted at booking time. The stateless **Quote** uses the same service and the same `DinnerOffer` input.

---

## 2. Structure

```csharp
class Booking                           // aggregate root
{
    BookingId       BookingId;
    DinnerId        DinnerId;            // reference by id only
    HostId          HostId;              // reference by id only
    GuestId         GuestId;             // reference by id only
    MenuId          MenuId;              // reference by id only
    BookingStatus   Status;
    SlotCount       Slots;
    Attendee[]      Attendees;           // child entities
    GuestNote?      GuestNote;
    DinnerTiming    DinnerTiming;        // startAt + timeZone snapshot
    CancellationPolicy CancellationPolicy; // snapshot
    BookingMode     BookingMode;         // snapshot
    ApprovalDeadline? ApprovalDeadline;
    Bill            Bill;                // immutable value object
    Decision?       Decision;
    CancellationInfo? Cancellation;
    int             Version;

    static Booking Request(id, offer, guestId, slots, attendees, note, bill, now);
    void AwaitHostApproval(deadline);    // raises BookingAwaitingApproval
    void Confirm(actorId);               // raises BookingConfirmed
    void Reject(reason, actorId);        // raises BookingRejected
    void Expire(now);                    // raises BookingExpired
    void CancelByGuest(now, actorId);    // raises BookingCancelledByGuest(late)
    void CancelByHost(reason);           // raises BookingCancelledByHost
    void RecordNoShow(actorId);          // raises NoShowRecorded
    void Complete();                     // raises BookingCompleted
    void ReduceSlots(slots, config);     // raises BookingSlotsReduced (recalculates bill)
}
```

| Element | Details |
|---|---|
| **Root** | `Booking` (`bookingId`, `version`) |
| **Entities** | `Attendee` (`attendeeId`, `displayName`, `dietaryNote?`, `isPrimary`) |
| **Value objects** | `DinnerId`, `HostId`, `GuestId`, `MenuId` (refs) · `SlotCount` · `BookingStatus` · `Bill` · `BillLine` (`code`, `description`, `quantity`, `unitAmount`, `rate?`, `amount`) · `PriceBasis` (`pricePerSlot`, `pricingVersion`, `platformFeeRate`, `taxRate`) · `PaymentMode` (`PAY_ON_ARRIVAL`) · `BookingMode` (snapshot) · `DinnerTiming` (`startAt`, `timeZone`) · `CancellationPolicy` (snapshot) · `ApprovalDeadline` · `Decision` (`decidedAt`, `decidedBy`, `reason?`) · `CancellationInfo` (`cancelledAt`, `cancelledBy`, `reason?`, `late`) · `GuestNote` |
| **Local replica** | `DinnerOffer` — `dinnerId`, `hostId`, `menuId`, `status`, `pricePerSlot`, `pricingVersion`, min/max slots, `availableSlots`, `bookingMode`, `cancellationPolicy`, `startAt`, `bookingClosesAt` |
| **Domain services** | `PricingService` (quote + bill), `BookingEligibilityPolicy`, `BillFactory` |

### `Bill` value object

| Field | Meaning |
|---|---|
| `billId` | Identifier of the immutable bill snapshot. |
| `currency` | ISO-4217; one currency per dinner, shared by every line. |
| `priceBasis` | `pricePerSlot`, `pricingVersion`, `platformFeeRate`, `taxRate` — the rates used, snapshotted from platform configuration. |
| `lines[]` | `SEAT`, `PLATFORM_FEE`, `TAX`, `TOTAL` (the `TOTAL` line is commonly represented by the top-level `total` field; see JSON below). |
| `subtotal`, `platformFee`, `tax`, `total` | `Money` values in minor units. |
| `paymentMode` | Always `PAY_ON_ARRIVAL` — no payment capture. |
| `calculatedAt` | When the bill was produced. |

**Pricing algorithm (`PricingService.calculate(offer, slots, config)`)**

```text
subtotal    = offer.pricePerSlot × slots
platformFee = round_half_up(subtotal × config.platformFeeRate)
tax         = round_half_up(subtotal × config.taxRate)
total       = subtotal + platformFee + tax
```

All amounts are in **minor units**; rounding is `HALF_UP` per line. The same service creates both the Quote and the Bill, so the preview always equals the bill unless `pricingVersion` or configuration changed (→ `PRICE_CHANGED`).

### `DinnerOffer` (read-only replica)

Fed by Dinner events (P04). It is used for `GetBookingQuote` and for booking-time validation. It may be stale; the Dinner aggregate re-validates status and `pricingVersion` in `reserveSeats`, so stale data can never cause an oversell or a wrong price.

---

## 3. Invariants

- **I-BKG-1:** `slots` within the offer's `min..max` at request time and ≥ 1.
- **I-BKG-2:** `attendees.size ≤ slots`; exactly one primary attendee (the guest) when attendees are provided.
- **I-BKG-3:** `Bill` is immutable; `total = subtotal + platformFee + tax`; all lines share one currency.
- **I-BKG-4:** Status transitions follow the state machine; terminal states are immutable.
- **I-BKG-5:** `guestId ≠ hostId`.
- **I-BKG-6:** At most one active booking (`REQUESTED`, `PENDING_HOST_APPROVAL`, `CONFIRMED`) per (`guestId`, `dinnerId`) — unique partial index + `BookingEligibilityPolicy`.
- **I-BKG-7:** Cancellation only before `dinnerTiming.startAt`.
- **I-BKG-8:** `late = now > startAt − freeCancellationHoursBeforeStart`, evaluated from the **snapshotted** policy.
- **I-BKG-9:** Only the dinner's host can approve/reject/record no-show; only the guest can cancel as guest.

---

## 4. Lifecycle state machine

```mermaid
stateDiagram-v2
  [*] --> REQUESTED: BookingRequested
  REQUESTED --> CONFIRMED: SeatsReserved + INSTANT
  REQUESTED --> PENDING_HOST_APPROVAL: SeatsReserved + REQUIRES_APPROVAL
  REQUESTED --> REJECTED: SeatsReservationRejected
  PENDING_HOST_APPROVAL --> CONFIRMED: BookingConfirmed (host)
  PENDING_HOST_APPROVAL --> REJECTED: BookingRejected (host)
  PENDING_HOST_APPROVAL --> EXPIRED: approval timeout
  PENDING_HOST_APPROVAL --> CANCELLED_BY_GUEST: guest cancels
  CONFIRMED --> CANCELLED_BY_GUEST: guest cancels
  CONFIRMED --> CANCELLED_BY_HOST: dinner cancelled
  CONFIRMED --> NO_SHOW: NoShowRecorded
  CONFIRMED --> COMPLETED: DinnerCompleted
  COMPLETED --> [*]
  NO_SHOW --> [*]
  REJECTED --> [*]
  EXPIRED --> [*]
  CANCELLED_BY_GUEST --> [*]
  CANCELLED_BY_HOST --> [*]
```

Terminal states (`COMPLETED`, `NO_SHOW`, `REJECTED`, `EXPIRED`, `CANCELLED_BY_GUEST`, `CANCELLED_BY_HOST`) are immutable.

---

## 5. Commands → events

| Command | Event(s) |
|---|---|
| `RequestBooking` | `BookingRequested` |
| `ConfirmBooking` (policy, INSTANT) | `BookingConfirmed` |
| `AwaitHostApproval` (policy, REQUIRES_APPROVAL) | `BookingAwaitingApproval` |
| `ApproveBooking` (host) | `BookingConfirmed` |
| `RejectBooking` (host / policy) | `BookingRejected` |
| `ExpireBooking` (timer) | `BookingExpired` |
| `CancelBookingByGuest` | `BookingCancelledByGuest` |
| `CancelBookingByHost` (policy, from `DinnerCancelled`) | `BookingCancelledByHost` |
| `ReduceBookingSlots` (Could) | `BookingSlotsReduced` (bill recalculated) |
| `RecordNoShow` (host) | `NoShowRecorded` |
| `CompleteBooking` (policy, from `DinnerCompleted`) | `BookingCompleted` |

`BookingCompleted` carries `bookingId`, `dinnerId`, `hostId`, `guestId`, `menuId` and triggers `OpenReviewOpportunity` (P14). Rejection/expiry/cancellation trigger `ReleaseSeats` (P09).

---

## 6. User stories served

| Story | Use case / query | Acceptance notes |
|---|---|---|
| US-BKG-01 · See the bill before registering | `GetBookingQuote` | Lines `SEAT`, `PLATFORM_FEE`, `TAX`, `TOTAL`; availability + validity (15 min default) + `pricingVersion`; slot range checked; **stateless** quote. |
| US-BKG-02 · Book slots | `RequestBooking` | Re-price and reject `PRICE_CHANGED`; atomic seat reservation in Dinner; `INSTANT` → `CONFIRMED`, `REQUIRES_APPROVAL` → `PENDING_HOST_APPROVAL`; not own dinner; one active booking per guest/dinner; idempotent key; immutable bill with `PAY_ON_ARRIVAL`. |
| US-BKG-03 · List my bookings | `ListMyBookings` | Query over `BookingListView`. |
| US-BKG-04 · View booking & bill | `GetBooking` | Exact address and host contact notes visible only when `CONFIRMED`. |
| US-BKG-05 · Cancel booking | `CancelBookingByGuest` | Allowed in pending/confirmed before start; `lateCancellation = true` past cutoff (bill line `LATE_CANCELLATION_NOTE`, offline settlement); seats released. |
| US-BKG-06 · Reduce slots | `ReduceBookingSlots` | Could-have; recalculates the bill. |
| US-BKG-07 · Auto-expire pending | `ExpireBooking` | Timer at approval deadline; releases held seats. |
| US-BKG-08 · Expected revenue | `GetHostEarningsOverview` | Informational totals for confirmed bookings; no payouts. |

---

## 7. Ports / repository

| Port | Methods |
|---|---|
| `BookingRepository` | `nextId()`, `findById`, `findActiveByGuestAndDinner`, `findActiveByDinner(dinnerId)`, `findPendingExpiringBefore(instant)`, `save` |
| `DinnerOfferQuery` (read model) | `get(dinnerId)` — local replica for quote and validation |
| `PricingService` / `PlatformConfigProvider` | Deterministic pricing with snapshotted rates |
| `BookingEligibilityPolicy` | Domain policy for I-BKG-1/5/6 |

Persistence: `booking`, `booking_attendee`, `bill_line`, `dinner_offer`; unique partial index on `(guest_id, dinner_id)` for active states; index on `(status, approval_deadline)`.

---

## 8. JSON document

```json
{
  "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
  "version": 2,
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "status": "CONFIRMED",
  "slots": 3,
  "attendees": [
    {
      "attendeeId": "9d5a2f80-5555-4f5d-b004-00000000a001",
      "displayName": "Ravi Kumar",
      "dietaryNote": "No peanuts",
      "isPrimary": true
    },
    {
      "attendeeId": "9d5a2f80-5555-4f5d-b004-00000000a002",
      "displayName": "Meera Kumar",
      "dietaryNote": "Vegetarian",
      "isPrimary": false
    }
  ],
  "guestNote": "We are celebrating an anniversary.",
  "dinnerTiming": {
    "startAt": "2027-01-10T14:30:00Z",
    "timeZone": "Asia/Kolkata"
  },
  "cancellationPolicy": {
    "type": "MODERATE",
    "freeCancellationHoursBeforeStart": 48
  },
  "bookingMode": "INSTANT",
  "approvalDeadline": null,
  "bill": {
    "billId": "9d5a2f80-5555-4f5d-b004-00000000b001",
    "currency": "INR",
    "priceBasis": {
      "pricePerSlot": { "amount": 120000, "currency": "INR" },
      "pricingVersion": 2,
      "platformFeeRate": 0.10,
      "taxRate": 0.05
    },
    "lines": [
      {
        "code": "SEAT",
        "description": "Dinner seats x 3",
        "quantity": 3,
        "unitAmount": { "amount": 120000, "currency": "INR" },
        "rate": null,
        "amount": { "amount": 360000, "currency": "INR" }
      },
      {
        "code": "PLATFORM_FEE",
        "description": "Platform fee (10%)",
        "quantity": 1,
        "unitAmount": null,
        "rate": 0.10,
        "amount": { "amount": 36000, "currency": "INR" }
      },
      {
        "code": "TAX",
        "description": "Tax (5%)",
        "quantity": 1,
        "unitAmount": null,
        "rate": 0.05,
        "amount": { "amount": 18000, "currency": "INR" }
      }
    ],
    "subtotal": { "amount": 360000, "currency": "INR" },
    "platformFee": { "amount": 36000, "currency": "INR" },
    "tax": { "amount": 18000, "currency": "INR" },
    "total": { "amount": 414000, "currency": "INR" },
    "paymentMode": "PAY_ON_ARRIVAL",
    "calculatedAt": "2026-12-20T10:15:00Z"
  },
  "decision": {
    "decidedAt": "2026-12-20T10:15:02Z",
    "decidedBy": "SYSTEM",
    "reason": null
  },
  "cancellation": null,
  "createdAt": "2026-12-20T10:15:00Z",
  "updatedAt": "2026-12-20T10:15:02Z"
}
```

---

## 9. Database tables

The root row owns the attendees and the immutable `Bill`; the bill in turn owns its lines. `Version` is the optimistic-lock token. The `DinnerOffer` used for quoting is a **read-model replica fed by Dinner events** and has no table here — it lives in the Booking read side, not in this aggregate.

### `Bookings`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `BookingId`, never database-generated |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `DinnerId` | `uuid` | Required; identity-only reference (local `DinnerId`) |
| `HostId` | `uuid` | Required; identity-only reference |
| `GuestId` | `uuid` | Required; identity-only reference |
| `MenuId` | `uuid` | Required; identity-only reference |
| `Status` | `varchar(40)` | `BookingStatus.Name` (all 9 values) |
| `Slots` | `integer` | Required; `SlotCount` |
| `GuestNote` | `text` | Nullable |
| `DinnerTimingStartAt` | `timestamptz` | Required; snapshotted start time |
| `DinnerTimingTimeZone` | `varchar(64)` | Required; IANA time zone |
| `CancellationPolicyType` | `varchar(20)` | `FLEXIBLE` / `MODERATE` / `STRICT` snapshot |
| `FreeCancellationHoursBeforeStart` | `integer` | Required; snapshotted policy value (I-BKG-8) |
| `BookingMode` | `varchar(30)` | `INSTANT` / `REQUIRES_APPROVAL` snapshot |
| `ApprovalDeadline` | `timestamptz` | Nullable |
| `DecisionAt` | `timestamptz` | Nullable; `Decision` |
| `DecisionBy` | `varchar(20)` | Nullable; `SYSTEM` / `HOST` / `GUEST` |
| `DecisionReason` | `text` | Nullable |
| `CancelledAt` | `timestamptz` | Nullable; `CancellationInfo` |
| `CancelledBy` | `varchar(20)` | Nullable |
| `CancellationReason` | `text` | Nullable |
| `CancellationLate` | `boolean` | Required; evaluated from the snapshotted policy |
| `CreatedAt` | `timestamptz` | Required |
| `UpdatedAt` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`.
- Partial UNIQUE index on (`GuestId`, `DinnerId`) **where** `Status IN ('REQUESTED','PENDING_HOST_APPROVAL','CONFIRMED')` — enforces I-BKG-6 alongside `BookingEligibilityPolicy`.
- Index on (`DinnerId`, `Status`) for host views and on `GuestId` for guest views.

### `BookingAttendees`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `AttendeeId` |
| `BookingId` | `uuid` | Required FK → `Bookings.Id`, `ON DELETE CASCADE` |
| `DisplayName` | `varchar(200)` | Required |
| `DietaryNote` | `text` | Nullable |
| `IsPrimary` | `boolean` | Required; exactly one primary attendee (I-BKG-2) |

**Indexes / constraints**
- PK on `Id`; index on `BookingId`.

### `BookingBills`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `BillId` |
| `BookingId` | `uuid` | Required FK → `Bookings.Id`, `ON DELETE CASCADE`; one bill per booking |
| `Currency` | `varchar(3)` | ISO-4217; shared by every line (I-BKG-3) |
| `PricePerSlotAmount` | `bigint` | Minor units; `PriceBasis.PricePerSlot` |
| `PricingVersion` | `integer` | Required; used to reject stale quotes |
| `PlatformFeeRate` | `numeric(6,5)` | e.g. `0.10000` |
| `TaxRate` | `numeric(6,5)` | e.g. `0.05000` |
| `Subtotal` | `bigint` | Minor units |
| `PlatformFee` | `bigint` | Minor units |
| `Tax` | `bigint` | Minor units |
| `Total` | `bigint` | Minor units; must equal `Subtotal + PlatformFee + Tax` |
| `PaymentMode` | `varchar(20)` | Always `PAY_ON_ARRIVAL` |
| `CalculatedAt` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; UNIQUE on `BookingId` (one immutable bill per booking).
- The `Money` currency is stored once on the bill; `Amount` columns are integer minor units. `Total` consistency is an invariant of `BillFactory`, not a database CHECK.

### `BookingBillLines`

| Column | Type | Constraints / notes |
|---|---|---|
| `BillId` | `uuid` | PK part 1; FK → `BookingBills.Id`, `ON DELETE CASCADE` |
| `Code` | `varchar(20)` | PK part 2; `BillLineCode` — `SEAT`, `PLATFORM_FEE`, `TAX`, `TOTAL` |
| `Description` | `varchar(500)` | Required |
| `Quantity` | `integer` | Required; `NULL` conceptually means "not applicable" and is stored as `1` |
| `UnitAmount` | `bigint` | Nullable; minor units, for `SEAT` lines |
| `Rate` | `numeric(6,5)` | Nullable; for fee/tax lines |
| `Amount` | `bigint` | Required; minor units |

**Indexes / constraints**
- Composite PK on (`BillId`, `Code`).

---

## 10. Design notes

- **Why there is no Bill aggregate:** the bill has no independent lifecycle or invariants beyond arithmetic; it is a value object created once and stored with the booking. Adding payments later introduces a `Payment` context reacting to booking events — `Bill` itself needs no change.
- **Snapshots protect history:** `dinnerTiming`, `cancellationPolicy` and `bookingMode` are copied at request time so later changes to the dinner cannot retroactively alter a booking's cancellation rules or price.
- **Eventual seat consistency:** a `CONFIRMED` booking means the Dinner emitted `SeatsReserved`; the Dinner remains the authority for capacity. Holds for `REQUIRES_APPROVAL` are bounded by `approvalDeadline` (H12).
- **Late cancellation** is a flag (`cancellation.late = true`) plus a `LATE_CANCELLATION_NOTE` bill line; there is no fee collection because payments are out of scope (H5).
