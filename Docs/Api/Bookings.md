# Booking & billing endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These endpoints come from `blabladinner-domain-model.md` §11 / §6.8 / §8.3 and `Docs/DomainModels/Architecture.md` §10. The booking domain (`Src/BlaBlaDinner.Domain/Booking/`) has aggregates and guards, but no HTTP controller, Contracts DTO, or Application handler exists. Calling these routes against the running API returns `404`. Routes are shown with the design sketch's `/api/v1` prefix.

Domain context:

- `Booking` root with `Attendee` entities; snapshots of dinner timing, pricing, cancellation policy, and booking mode.
- Local replica `DinnerOffer` is fed by Dinner events; the saga reserves seats in the Dinner aggregate before confirming.
- `PricingService.calculate` produces both the quote and the immutable `Bill`:

```text
subtotal    = offer.pricePerSlot × slots
platformFee = round_half_up(subtotal × platformFeeRate)
tax         = round_half_up(subtotal × taxRate)
total       = subtotal + platformFee + tax
```

- Bill lines: `SEAT`, `PLATFORM_FEE`, `TAX`, `TOTAL`; all amounts are integer minor units in one currency.
- `BookingStatus` (`Src/BlaBlaDinner.Domain/Booking/BookingAggregate/Enums/BookingStatus.cs`): `REQUESTED`, `PENDING_HOST_APPROVAL`, `CONFIRMED`, `REJECTED`, `EXPIRED`, `CANCELLED_BY_GUEST`, `CANCELLED_BY_HOST`, `NO_SHOW`, `COMPLETED`. Active = first three; terminal = the rest.
- Error codes come from `Errors.Booking` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`. As with every endpoint in this catalogue, validation errors become **400** with `errors`, conflicts **409** with `errorCodes`.

<a id="post-apiv1dinnersidquotes"></a>

## `POST /api/v1/dinners/{id}/quotes`

`GetBookingQuote` (query contract in §8.3). Role: `guest` in the sketch; a public variant is conceivable because it exposes only the bill preview.

### Request

```json
{ "slots": 3 }
```

### Response: 200 OK

```json
{
  "quoteId": "9d5a2f80-5555-4f5d-b004-00000000c001",
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "slots": 3,
  "availability": { "availableSlots": 5, "bookable": true, "reason": null },
  "pricingVersion": 2,
  "bill": {
    "currency": "INR",
    "lines": [
      { "code": "SEAT", "description": "Dinner seats x 3", "quantity": 3, "unitAmount": { "amount": 120000, "currency": "INR" }, "rate": null, "amount": { "amount": 360000, "currency": "INR" } },
      { "code": "PLATFORM_FEE", "description": "Platform fee (10%)", "quantity": 1, "unitAmount": null, "rate": 0.10, "amount": { "amount": 36000, "currency": "INR" } },
      { "code": "TAX", "description": "Tax (5%)", "quantity": 1, "unitAmount": null, "rate": 0.05, "amount": { "amount": 18000, "currency": "INR" } },
      { "code": "TOTAL", "description": "Total", "quantity": 1, "unitAmount": null, "rate": null, "amount": { "amount": 414000, "currency": "INR" } }
    ],
    "subtotal": { "amount": 360000, "currency": "INR" },
    "platformFee": { "amount": 36000, "currency": "INR" },
    "tax": { "amount": 18000, "currency": "INR" },
    "total": { "amount": 414000, "currency": "INR" },
    "paymentMode": "PAY_ON_ARRIVAL"
  },
  "cancellationPolicy": { "type": "MODERATE", "freeCancellationHoursBeforeStart": 48 },
  "issuedAt": "2026-12-20T10:10:00Z",
  "validUntil": "2026-12-20T10:25:00Z"
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| `slots` outside offer min..max | `Booking.SlotOutOfRange` | 400 | `errors` key |
| Dinner not published | `Booking.DinnerNotBookable` | 409 | `errorCodes` |
| Booking closed | `Booking.BookingClosed` | 409 | `errorCodes` |
| Not enough slots | `Booking.SoldOut` | 409 | `errorCodes` |
| Unknown dinner | — | 404 | ProblemDetails with `title` |

Quotes are short-lived (`validUntil`) and carry `pricingVersion`; passing a stale quote to `POST /bookings` yields `PRICE_CHANGED` (see below).

<a id="post-apiv1bookings"></a>

## `POST /api/v1/bookings`

`RequestBooking` → `BookingRequested`; the saga then reserves seats and confirms or awaits host approval. Role: `guest`.

### Request

`Idempotency-Key` header **required** by the design model.

```json
{
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "slots": 3,
  "quotedPricingVersion": 2,
  "attendees": [
    { "displayName": "Ravi Kumar", "dietaryNote": "No peanuts", "isPrimary": true },
    { "displayName": "Meera Kumar", "dietaryNote": "Vegetarian", "isPrimary": false }
  ],
  "guestNote": "We are celebrating an anniversary."
}
```

| Field | Notes |
|---|---|
| `dinnerId` | The dinner being booked |
| `slots` | Must satisfy offer min..max (I-BKG-1) |
| `quotedPricingVersion` | From the quote; mismatch → price changed |
| `attendees` | ≤ `slots`, exactly one primary when provided (I-BKG-2) |
| `guestNote` | Optional note for the host |

### Response: 200 OK

```json
{
  "id": "9d5a2f80-5555-4f5d-b004-000000000001",
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "status": "REQUESTED",
  "version": 1,
  "slots": 3,
  "attendees": [{ "displayName": "Ravi Kumar", "isPrimary": true }],
  "bill": { "currency": "INR", "total": { "amount": 414000, "currency": "INR" } },
  "bookingMode": "INSTANT"
}
```

With `INSTANT`, the saga immediately moves the booking to `PENDING_HOST_APPROVAL` or `CONFIRMED`; with `REQUIRES_APPROVAL` it awaits the host until `approvalDeadline`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Missing/invalid fields | `Booking.Required` / `Booking.Invalid` | 400 | `errors` key |
| `slots` outside range | `Booking.SlotOutOfRange` | 400 | `errors` |
| > 1 attendee per slot / no primary | `Booking.AttendeesExceedSlots` / `Booking.PrimaryAttendeeRequired` | 400 | `errors` |
| Host booking own dinner | `Booking.OwnDinner` | 409 | `errorCodes` |
| Dinner not published / booking closed / sold out | `Booking.DinnerNotBookable` / `Booking.BookingClosed` / `Booking.SoldOut` | 409 | `errorCodes` |
| Stale quote price (I-DIN-9) | `PRICE_CHANGED` (design code; no `Errors.Booking` member yet) | 409 | `errorCodes` |
| Second active booking for (guest, dinner) | `ALREADY_BOOKED` (design code) | 409 | `errorCodes` |
| Unknown booking mode/policy type | `Booking.UnknownBookingMode` / `Booking.UnknownCancellationPolicyType` | 400 | `errors` |
| Invalid time zone in dinner snapshot | `Booking.DinnerTimingInvalid` | 400 | `errors` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

> `PRICE_CHANGED` and `ALREADY_BOOKED` appear in the design error catalogue (§8.4) but have no member in `Errors.Booking` yet. They must be added before implementation.

<a id="get-apiv1mebookings"></a>

## `GET /api/v1/me/bookings`

`ListMyBookings`. Role: `guest`; all bookings where the caller is the guest.

### Query parameters (proposed)

`status`, `from`, `to`, `limit`, `cursor`.

### Response: 200 OK

```json
{
  "items": [
    {
      "id": "9d5a2f80-...",
      "dinnerId": "8c4f1e70-...",
      "status": "CONFIRMED",
      "startAt": "2027-01-10T14:30:00Z",
      "timeZone": "Asia/Kolkata",
      "slots": 3,
      "total": { "amount": 414000, "currency": "INR" }
    }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

<a id="get-apiv1bookingsid"></a>

## `GET /api/v1/bookings/{id}`

`GetBooking`. Role: `guest` (owner) or `host` (owner of the dinner). Other callers → `403`.

### Response: 200 OK

Full booking detail: `id`, `dinnerId`, `hostId`, `guestId`, `status`, `version`, `slots`, `attendees[]`, `bill` (all lines), `bookingMode`, `dinnerTiming`, `cancellationPolicy`, `approvalDeadline?`, `decision?`, `cancellationInfo?`, `guestNote?`.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown booking | — | 404 | ProblemDetails with `title` |
| Caller neither guest nor host | no dedicated code | 403 | Middleware/policy |

<a id="post-apiv1bookingsidcancel"></a>

## `POST /api/v1/bookings/{id}/cancel`

`CancelBookingByGuest` → `BookingCancelledByGuest`. Role: guest who owns the booking.

### Request

```json
{ "reason": "Plans changed." }
```

The handler evaluates `late` from the **snapshotted** policy: `late = now > startAt − freeCancellationHoursBeforeStart` (I-BKG-8); cancellation must be before `startAt` (I-BKG-7).

### Response: 200 OK

```json
{
  "id": "9d5a2f80-...",
  "status": "CANCELLED_BY_GUEST",
  "cancellation": {
    "cancelledAt": "2027-01-08T09:00:00Z",
    "cancelledBy": "7f3c1a52-...",
    "reason": "Plans changed.",
    "late": false
  }
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Guest is not the owner | `Booking.NotGuest` | 409 | `errorCodes` |
| Terminal state | `Booking.Terminal` / `Booking.NotCancellable` | 409 | `errorCodes` |
| After dinner start | `Booking.Started` | 409 | `errorCodes` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="post-apiv1bookingsidapprove"></a>

## `POST /api/v1/bookings/{id}/approve`

`ApproveBooking` → `BookingConfirmed`. Role: host of the dinner.

### Request

```json
{ "reason": "Looking forward to meeting you." }
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Caller is not the dinner's host | `Booking.NotHost` | 409 | `errorCodes` |
| Not awaiting approval | `Booking.NotPending` | 409 | `errorCodes` |
| Not confirmable | `Booking.NotConfirmable` | 409 | `errorCodes` |
| Terminal booking | `Booking.Terminal` | 409 | `errorCodes` |

<a id="post-apiv1bookingsidreject"></a>

## `POST /api/v1/bookings/{id}/reject`

`RejectBooking` → `BookingRejected`. Role: host of the dinner.

### Request

```json
{ "reason": "That evening is already fully booked." }
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Caller is not the host | `Booking.NotHost` | 409 | `errorCodes` |
| Not in `REQUESTED`/`PENDING_HOST_APPROVAL` | `Booking.NotRejectable` | 409 | `errorCodes` |
| Terminal booking | `Booking.Terminal` | 409 | `errorCodes` |

<a id="post-apiv1bookingsidno-show"></a>

## `POST /api/v1/bookings/{id}/no-show`

`RecordNoShow` → `NoShowRecorded`. Role: host of the dinner. No body.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Caller is not the host | `Booking.NotHost` | 409 | `errorCodes` |
| Booking not confirmed | `Booking.NotConfirmed` | 409 | `errorCodes` |
| Terminal booking | `Booking.Terminal` | 409 | `errorCodes` |

### Notes

- `Booking.ExpireBooking` (timer), `ConfirmBooking`/`AwaitHostApproval` (policy), `CancelBookingByHost` (policy when the dinner is cancelled), and `CompleteBooking` (policy) have **no HTTP endpoints** — they are driven by events/timers, not clients.
- `Booking.DeadlineNotReached` is a guard for host approval before the deadline? No — it guards the timer path; it is listed here for completeness and would map to 409 if surfaced by a host action.
- There is no payment endpoint: `paymentMode` is always `PAY_ON_ARRIVAL`; cancellation fees are only flagged as `late` and settled offline (design §13 H5).
- See [Dinners](./Dinners.md#get-apiv1dinnersidbookings) for the host's dinner-scoped booking list and [Reviews & ratings](./ReviewsAndRatings.md) for post-completion feedback.
