# Commands, Events & Messaging Contracts

> Source: `blabladinner-domain-model.md` §8.1–§8.4.
> Full event catalogue and reactive policies are in [Event Storming](./EventStorming.md).

---

## 1. Command contracts

Commands are imperative, addressed to exactly one aggregate, and carry actor identity. Mutating HTTP endpoints also require an `Idempotency-Key` header.

### `DraftDinner`

```json
{
  "commandId": "0193b000-0000-7000-8000-000000000101",
  "type": "DraftDinner",
  "issuedAt": "2026-12-17T18:00:00Z",
  "actor": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001", "role": "HOST" },
  "payload": {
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
}
```

### `RequestBooking` (sent with HTTP header `Idempotency-Key`)

```json
{
  "commandId": "0193b000-0000-7000-8000-000000000102",
  "type": "RequestBooking",
  "issuedAt": "2026-12-20T10:15:00Z",
  "actor": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
  "payload": {
    "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
    "slots": 3,
    "quotedPricingVersion": 2,
    "attendees": [
      { "displayName": "Ravi Kumar", "dietaryNote": "No peanuts", "isPrimary": true },
      { "displayName": "Meera Kumar", "dietaryNote": "Vegetarian", "isPrimary": false }
    ],
    "guestNote": "We are celebrating an anniversary."
  }
}
```

### `SubmitReview`

```json
{
  "commandId": "0193b000-0000-7000-8000-000000000103",
  "type": "SubmitReview",
  "issuedAt": "2027-01-11T08:00:00Z",
  "actor": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
  "payload": {
    "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
    "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
    "overall": 5,
    "criteria": [
      { "criterion": "HOSPITALITY", "score": 5 },
      { "criterion": "COMMUNICATION", "score": 5 },
      { "criterion": "CLEANLINESS", "score": 4 }
    ],
    "title": "A warm evening",
    "body": "Asha made us feel at home from the first minute. Wonderful conversation and incredible biryani."
  }
}
```

---

## 2. Domain / integration event envelope

Every event shares this envelope. CloudEvents-compatible mapping: `eventType → type`, `producer → source`, `eventId → id`, `occurredAt → time`.

```json
{
  "eventId": "0193b111-0000-7000-8000-000000000201",
  "eventType": "dinner.published.v1",
  "eventVersion": 1,
  "occurredAt": "2026-12-18T09:00:00Z",
  "producer": "dinner-context",
  "aggregate": {
    "type": "Dinner",
    "id": "8c4f1e70-4444-4e4c-a003-000000000001",
    "version": 6
  },
  "correlationId": "0193b111-0000-7000-8000-0000000000c1",
  "causationId": "0193b000-0000-7000-8000-000000000104",
  "actor": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001", "role": "HOST" },
  "payload": {
    "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
    "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
    "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
    "title": "Sunday Deccan Feast in Banjara Hills",
    "startAt": "2027-01-10T14:30:00Z",
    "endAt": "2027-01-10T17:30:00Z",
    "timeZone": "Asia/Kolkata",
    "bookingClosesAt": "2027-01-09T14:30:00Z",
    "publicArea": {
      "locality": "Banjara Hills",
      "approximatePoint": { "latitude": 17.413, "longitude": 78.448 },
      "radiusMeters": 500
    },
    "capacity": { "totalSlots": 8, "minSlotsPerBooking": 1, "maxSlotsPerBooking": 4 },
    "availableSlots": 8,
    "pricePerSlot": { "amount": 120000, "currency": "INR" },
    "pricingVersion": 2,
    "bookingMode": "INSTANT",
    "cancellationPolicy": { "type": "MODERATE", "freeCancellationHoursBeforeStart": 48 },
    "dietaryTags": ["VEGETARIAN", "NON_VEGETARIAN", "HALAL", "GLUTEN_FREE"],
    "cuisineTags": ["HYDERABADI"]
  }
}
```

### `dinner.seats-reserved.v1`

```json
{
  "eventId": "0193b111-0000-7000-8000-000000000202",
  "eventType": "dinner.seats-reserved.v1",
  "eventVersion": 1,
  "occurredAt": "2026-12-20T10:15:01Z",
  "producer": "dinner-context",
  "aggregate": { "type": "Dinner", "id": "8c4f1e70-4444-4e4c-a003-000000000001", "version": 8 },
  "correlationId": "0193b111-0000-7000-8000-0000000000c2",
  "causationId": "0193b111-0000-7000-8000-000000000203",
  "actor": { "userId": "SYSTEM", "role": "SYSTEM" },
  "payload": {
    "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
    "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
    "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
    "slots": 3,
    "availableSlots": 5,
    "pricingVersion": 2,
    "bookingMode": "INSTANT"
  }
}
```

### `booking.completed.v1`

```json
{
  "eventId": "0193b111-0000-7000-8000-000000000204",
  "eventType": "booking.completed.v1",
  "eventVersion": 1,
  "occurredAt": "2027-01-10T20:30:00Z",
  "producer": "booking-context",
  "aggregate": { "type": "Booking", "id": "9d5a2f80-5555-4f5d-b004-000000000001", "version": 3 },
  "correlationId": "0193b111-0000-7000-8000-0000000000c3",
  "causationId": "0193b111-0000-7000-8000-000000000205",
  "actor": { "userId": "SYSTEM", "role": "SYSTEM" },
  "payload": {
    "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
    "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
    "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
    "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
    "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
    "completedAt": "2027-01-10T20:30:00Z"
  }
}
```

### `reviews.rating-summary-updated.v1`

```json
{
  "eventId": "0193b111-0000-7000-8000-000000000206",
  "eventType": "reviews.rating-summary-updated.v1",
  "eventVersion": 1,
  "occurredAt": "2027-01-11T08:00:02Z",
  "producer": "reviews-context",
  "aggregate": { "type": "RatingSummary", "id": "HOST#7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001", "version": 13 },
  "correlationId": "0193b111-0000-7000-8000-0000000000c4",
  "causationId": "0193b111-0000-7000-8000-000000000207",
  "actor": { "userId": "SYSTEM", "role": "SYSTEM" },
  "payload": {
    "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
    "count": 13,
    "average": 4.69
  }
}
```

### Event contract rules

1. Names: `<context>.<past-tense-event>.v<major>`; additive changes keep the version, breaking changes publish a new version in parallel.
2. Payload contains **only what consumers need** (no leaking of internal structure); the exact venue address is **never** published to Discovery.
3. Delivery: **transactional outbox** → relay → bus; consumers dedupe by `eventId` using an **inbox** table (at-least-once + idempotent handlers).
4. Ordering: guaranteed per aggregate (`aggregate.id`, `aggregate.version`); consumers ignore stale versions.

---

## 3. Query contracts

### Bill preview (quote) — `POST /api/v1/dinners/{dinnerId}/quotes`

Request:

```json
{ "slots": 3 }
```

Response `200`:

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
      { "code": "TAX", "description": "Tax (5%)", "quantity": 1, "unitAmount": null, "rate": 0.05, "amount": { "amount": 18000, "currency": "INR" } }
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

The quote is **stateless**: it is re-computed at booking time from the `DinnerOffer` replica and the current platform configuration. `validUntil` is informational only.

### Nearby search — `GET /api/v1/discovery/dinners`

Query: `lat=17.4239&lng=78.4738&radiusKm=10&from=2027-01-01&to=2027-01-31&slots=3&maxPrice=200000&dietary=HALAL&minRating=4&sort=distance&limit=20`

Response `200`:

```json
{
  "query": {
    "point": { "latitude": 17.4239, "longitude": 78.4738 },
    "radiusKm": 10,
    "requiredSlots": 3,
    "sort": "distance"
  },
  "results": [
    {
      "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
      "title": "Sunday Deccan Feast in Banjara Hills",
      "distanceMeters": 2350,
      "publicArea": {
        "locality": "Banjara Hills",
        "approximatePoint": { "latitude": 17.413, "longitude": 78.448 },
        "radiusMeters": 500
      },
      "startAt": "2027-01-10T14:30:00Z",
      "timeZone": "Asia/Kolkata",
      "pricePerSlot": { "amount": 120000, "currency": "INR" },
      "availableSlots": 5,
      "bookingMode": "INSTANT",
      "cuisineTags": ["HYDERABADI"],
      "dietaryTags": ["VEGETARIAN", "NON_VEGETARIAN", "HALAL", "GLUTEN_FREE"],
      "host": { "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001", "displayName": "Asha Rao", "rating": { "average": 4.69, "count": 13 }, "verified": true },
      "dinnerRating": { "average": 4.8, "count": 9 },
      "menuRating": { "average": 4.7, "count": 9 }
    }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

---

## 4. Error format

Errors follow RFC 7807 `application/problem+json`:

```json
{
  "type": "https://api.blabladinner.example/problems/price-changed",
  "title": "Price changed",
  "status": 409,
  "code": "PRICE_CHANGED",
  "detail": "The price for this dinner changed after your quote. Please request a new quote.",
  "traceId": "0193b222-0000-7000-8000-0000000000f1"
}
```

| Code | HTTP | Meaning |
|---|---|---|
| `VALIDATION_FAILED` | 422 | Field-level validation errors |
| `NOT_AUTHENTICATED` / `FORBIDDEN` | 401 / 403 | Missing token / role or ownership violation |
| `EMAIL_ALREADY_REGISTERED` | 409 | I-IAM-1 |
| `ACCOUNT_LOCKED` / `ACCOUNT_SUSPENDED` | 423 / 403 | I-IAM-3/4 |
| `MENU_NOT_ACTIVATABLE` | 422 | I-MNU-5 |
| `DINNER_NOT_PUBLISHABLE` | 422 | I-DIN-5 |
| `SOLD_OUT` | 409 | I-DIN-1 |
| `BOOKING_CLOSED` / `DINNER_NOT_AVAILABLE` | 409 | I-DIN-3 |
| `SLOTS_OUT_OF_RANGE` | 422 | I-DIN-4 / I-BKG-1 |
| `PRICE_CHANGED` | 409 | I-DIN-9 |
| `ALREADY_BOOKED` | 409 | I-BKG-6 |
| `CANNOT_BOOK_OWN_DINNER` | 422 | I-BKG-5 |
| `REVIEW_WINDOW_CLOSED` / `REVIEW_ALREADY_SUBMITTED` | 409 | I-REV-2 / I-REV-4 |
| `VERSION_CONFLICT` | 409 | Optimistic locking (retry) |
