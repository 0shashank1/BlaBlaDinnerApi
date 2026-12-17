# Dinner endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These endpoints come from `blabladinner-domain-model.md` §11 / `Docs/DomainModels/Architecture.md` §10 and the `Dinner` aggregate (§6.6). No controller, Contracts DTO, or Application handler exists for them; calling these routes against the running API returns `404`. Routes are shown with the design sketch's `/api/v1` prefix.

Domain rules reused by every endpoint below:

- I-DIN-1: `reservedSlots ≤ totalSlots` at all times.
- I-DIN-2: at most one `RESERVED` allocation per `bookingId` and per `guestId`.
- I-DIN-3: seats may be reserved only while `PUBLISHED`, before `bookingClosesAt`, and when `guestId ≠ hostId`.
- I-DIN-5: publishing requires an ACTIVE menu snapshot, full venue, `startAt ≥ now + 12h`, capacity, and price.
- I-DIN-6: `totalSlots` can never be set below `reservedSlots`.
- I-DIN-7: schedule and venue are frozen while any `RESERVED` allocation exists.
- I-DIN-8: `startAt < endAt` and `bookingClosesAt ≤ startAt`.
- I-DIN-9: `pricingVersion` increments on price change; a stale version causes `PRICE_CHANGED` at booking.
- I-DIN-11: `COMPLETED` and `CANCELLED` are terminal.

Error codes are from `Errors.Dinner` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`. All statuses follow the real factory: validation → **400** with `errors`; conflict → **409** with `errorCodes`; not found → **404**; unexpected → **500**.

<a id="post-apiv1dinners"></a>

## `POST /api/v1/dinners`

`DraftDinner` → `DinnerDrafted`. Creates a draft owned by the authenticated host.

### Authorization

- Role: `host`; owner taken from the token's `sub`.

### Request

```json
{
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "title": "Sunday Deccan Feast in Banjara Hills",
  "description": "A relaxed communal dinner at my family table with a seven-course Hyderabadi menu.",
  "schedule": {
    "startAt": "2027-01-10T14:30:00Z",
    "endAt": "2027-01-10T17:30:00Z",
    "timeZone": "Asia/Kolkata",
    "bookingClosesAt": "2027-01-09T14:30:00Z"
  },
  "capacity": { "totalSlots": 8, "minSlotsPerBooking": 1, "maxSlotsPerBooking": 4 },
  "pricePerSlot": { "amount": 120000, "currency": "INR" },
  "bookingPolicy": { "mode": "INSTANT", "approvalTimeoutHours": 24 },
  "cancellationPolicy": { "type": "MODERATE", "freeCancellationHoursBeforeStart": 48 }
}
```

| Field | Notes |
|---|---|
| `menuId` | Must reference a menu the host owns |
| `schedule.*` | UTC instants plus an IANA `timeZone`; I-DIN-8 applies |
| `capacity.totalSlots` | ≥ 1; min/max within 1..totalSlots |
| `pricePerSlot` | Integer minor units + ISO-4217 currency |
| `bookingPolicy.mode` | `INSTANT` or `REQUIRES_APPROVAL` |
| `cancellationPolicy.type` | `FLEXIBLE`, `MODERATE`, `STRICT` |

### Response: 200 OK

```json
{
  "id": "8c4f1e70-4444-4e4c-a003-000000000001",
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "title": "Sunday Deccan Feast in Banjara Hills",
  "status": "DRAFT",
  "version": 1,
  "startAt": "2027-01-10T14:30:00Z",
  "availableSlots": 8
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Missing/blank fields | `Dinner.Required` | 400 | `errors` |
| Invalid schedule/slot range/currency | `Dinner.Invalid` | 400 | `errors` |
| Unknown mode or policy type | `Booking.UnknownBookingMode` / `Booking.UnknownCancellationPolicyType` | 400 | `errors` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1dinnersidvenue"></a>

## `PUT /api/v1/dinners/{id}/venue`

`SetDinnerVenue` → `DinnerVenueSet`. Role: host owner. Blocked by I-DIN-7 once a seat is reserved.

```json
{
  "address": {
    "line1": "12-3-45 Jawaharlal Nehru Road",
    "line2": "Near lakeside park",
    "locality": "Banjara Hills",
    "city": "Hyderabad",
    "region": "Telangana",
    "postalCode": "500034",
    "countryCode": "IN"
  },
  "geoPoint": { "latitude": 17.413, "longitude": 78.448 },
  "publicArea": {
    "locality": "Banjara Hills",
    "approximatePoint": { "latitude": 17.413, "longitude": 78.448 },
    "radiusMeters": 500
  },
  "accessNotes": "Ring the bell at the blue door."
}
```

The exact `address`/`geoPoint` is private; `publicArea` is what reaches Discovery. `PublicAreaCalculator` derives the fuzzed area.

**Errors:** `Dinner.Required`/`Dinner.Invalid` (400), `Dinner.NotOwner`/`Dinner.Terminal`/`Dinner.NotDraft` (409), unhandled (500).

<a id="put-apiv1dinnersidschedule"></a>

## `PUT /api/v1/dinners/{id}/schedule`

`SetDinnerSchedule` → `DinnerScheduleSet`. Role: host owner; blocked by I-DIN-7.

```json
{
  "startAt": "2027-01-10T14:30:00Z",
  "endAt": "2027-01-10T17:30:00Z",
  "timeZone": "Asia/Kolkata",
  "bookingClosesAt": "2027-01-09T14:30:00Z"
}
```

**Errors:** `Dinner.Invalid` when `startAt >= endAt` or `bookingClosesAt > startAt` (400); `Dinner.Terminal`/`Dinner.NotDraft`/`Dinner.NotOwner` (409); unhandled (500).

<a id="put-apiv1dinnersidcapacity-price"></a>

## `PUT /api/v1/dinners/{id}/capacity-price`

`SetDinnerCapacityAndPrice` → `DinnerCapacityAndPriceSet`. Role: host owner.

```json
{
  "totalSlots": 10,
  "minSlotsPerBooking": 1,
  "maxSlotsPerBooking": 4,
  "pricePerSlot": { "amount": 120000, "currency": "INR" }
}
```

I-DIN-6: `totalSlots` cannot be lowered below `reservedSlots`. I-DIN-9: a price change increments `pricingVersion`, which invalidates outstanding quotes.

**Errors:** `Dinner.Invalid` (400), `Dinner.PriceCurrencyChanged`/`Dinner.Terminal`/`Dinner.NotOwner` (409), unhandled (500).

<a id="put-apiv1dinnersidpolicies"></a>

## `PUT /api/v1/dinners/{id}/policies`

`SetDinnerPolicies` → `DinnerPoliciesSet`. Role: host owner.

```json
{
  "bookingPolicy": { "mode": "REQUIRES_APPROVAL", "approvalTimeoutHours": 24 },
  "cancellationPolicy": { "type": "MODERATE", "freeCancellationHoursBeforeStart": 48 },
  "houseRules": ["No shoes inside", "Bring your own drinks"],
  "dietaryTags": ["VEGETARIAN", "HALAL"],
  "cuisineTags": ["HYDERABADI"]
}
```

**Errors:** `Dinner.Invalid` (400); `Booking.UnknownBookingMode`/`Booking.UnknownCancellationPolicyType` (400); `Dinner.NotOwner`/`Dinner.Terminal` (409); unhandled (500).

<a id="post-apiv1dinnersidpublish"></a>

## `POST /api/v1/dinners/{id}/publish`

`PublishDinner` → `DinnerPublished`. Role: host owner. No body. Makes the dinner visible to Discovery and opens bookings.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Missing venue/schedule/capacity/price or inactive menu snapshot (I-DIN-5) | `Dinner.PublicationIncomplete` | 400 | `errors` |
| Not a draft | `Dinner.NotDraft` | 409 | `errorCodes` |
| Terminal dinner / non-owner | `Dinner.Terminal` / `Dinner.NotOwner` | 409 | `errorCodes` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

> The design sketch calls this `DINNER_NOT_PUBLISHABLE` at 422; the real factory produces 400 for the validation error and 409 for the conflicts above.

<a id="post-apiv1dinnersidclose-booking"></a>

## `POST /api/v1/dinners/{id}/close-booking`

`CloseDinnerBooking` → `DinnerBookingClosed`. Role: host owner. No body.

**Errors:** `Dinner.NotPublished` (409), `Dinner.NotOwner`/`Dinner.Terminal` (409), unhandled (500).

<a id="post-apiv1dinnersidreopen-booking"></a>

## `POST /api/v1/dinners/{id}/reopen-booking`

`ReopenDinnerBooking` → `DinnerBookingReopened`. Role: host owner. No body.

**Errors:** `Dinner.NotClosed` (409), `Dinner.NotOwner`/`Dinner.Terminal` (409), unhandled (500).

<a id="post-apiv1dinnersidcancel"></a>

## `POST /api/v1/dinners/{id}/cancel`

`CancelDinner` → `DinnerCancelled`. Role: host owner. Terminal state; active bookings are cancelled by policy (`BookingCancelledByHost`).

```json
{ "reason": "Heavy rain — we will reschedule." }
```

**Errors:** `Dinner.Terminal` (409), `Dinner.NotOwner` (409), unhandled (500).

<a id="post-apiv1dinnersidcomplete"></a>

## `POST /api/v1/dinners/{id}/complete`

`CompleteDinner` → `DinnerCompleted`. Role: host owner. No body. Opens review opportunities for guest and host.

**Errors:** `Dinner.NotCompletable` (409), `Dinner.Terminal`/`Dinner.NotOwner` (409), unhandled (500).

<a id="get-apiv1hostdinners"></a>

## `GET /api/v1/host/dinners`

Host's own dinner list. Role: `host`.

### Query parameters (proposed)

`status` (`DRAFT`,`PUBLISHED`,`BOOKING_CLOSED`,`COMPLETED`,`CANCELLED`), `from`, `to`, `limit`, `cursor`.

### Response: 200 OK

```json
{
  "items": [
    {
      "id": "8c4f1e70-...",
      "title": "Sunday Deccan Feast in Banjara Hills",
      "status": "PUBLISHED",
      "startAt": "2027-01-10T14:30:00Z",
      "totalSlots": 8,
      "reservedSlots": 3,
      "availableSlots": 5,
      "pricingVersion": 2,
      "version": 6
    }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

<a id="get-apiv1dinnersidbookings"></a>

## `GET /api/v1/dinners/{id}/bookings`

Host query: bookings for one of their dinners. Role: `host`, owner only.

### Response: 200 OK

```json
{
  "items": [
    {
      "id": "9d5a2f80-...",
      "guestId": "7f3c1a52-...",
      "status": "CONFIRMED",
      "slots": 3,
      "total": { "amount": 414000, "currency": "INR" },
      "attendees": [{ "displayName": "Ravi Kumar", "isPrimary": true }]
    }
  ]
}
```

**Errors:** `Dinner.NotOwner` (409), unknown dinner (404), unhandled (500).

### Notes

- Live code contains relevant domain value objects and guards (`Src/BlaBlaDinner.Domain/DinnerAggregate/`), so these endpoints are relatively close to implementation — they still need HTTP contracts and handlers.
- See [Discovery](./Discovery.md) for the public read side of a dinner and [Booking & billing](./Bookings.md) for the reservation flow.
