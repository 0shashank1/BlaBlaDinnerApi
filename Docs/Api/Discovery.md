# Discovery endpoints

> **Status: LIVE.** `GET /api/v1/discovery/dinners` and `GET /api/v1/dinners/{id}` are implemented by `DiscoveryController`, `SearchDinnersQueryHandler`, and the Postgres-backed `DinnerSearchRepository`. This read path queries a flat SQL projection of `Dinners` + `DinnerSeatAllocations` and never loads domain aggregates for search. Exact venue coordinates and street addresses are never published — only `publicArea` with an approximate point and radius.

<a id="get-apiv1discoverydinners"></a>

## `GET /api/v1/discovery/dinners`

`SearchDinners`. Public; no token required. Short `Cache-Control: public, max-age=15` and per-IP fixed-window rate limiting (60 requests/minute) apply.

### Query parameters

| Parameter | Type | Notes |
|---|---|---|
| `lat`, `lng` | number | Search point (WGS-84); must be provided together; `lat` ∈ [-90,90], `lng` ∈ [-180,180] |
| `radiusKm` | number | Maximum distance from the point; default `25`, max `200` |
| `from`, `to` | ISO-8601 date | `ScheduleStartAtUtc` window (UTC) |
| `slots` | integer | Required party size; results must have `availableSlots ≥ slots` |
| `maxPrice` | integer | Minor units, inclusive |
| `dietary` | string or CSV | All specified tags must be present (`VEGETARIAN`, `VEGAN`, `NON_VEGETARIAN`, `HALAL`, `JAIN`, `GLUTEN_FREE`, `DAIRY_FREE`, `NUT_FREE`) |
| `cuisine` | string or CSV | Any specified cuisine tag may match |
| `bookingMode` | string | `INSTANT` or `REQUIRES_APPROVAL` |
| `sort` | string | `soonest` (default), `nearest` (requires `lat`/`lng`), or `price` |
| `limit` | integer | Page size, 1–100 (default 20) |
| `cursor` | string | Opaque keyset cursor returned in `page.nextCursor` |

Example: `/api/v1/discovery/dinners?lat=17.4239&lng=78.4738&radiusKm=10&from=2027-01-01&to=2027-01-31&slots=3&maxPrice=200000&dietary=HALAL&sort=nearest&limit=20`

### Query handler algorithm

1. Validate parameters and decode/verify the cursor (sort must match the cursor's sort).
2. Postgres SQL filters `status IN ('Published', 'BookingClosed')`, `startAt > now`, `bookingClosesAt > now`, availability, date/price/booking-mode/tag predicates.
3. When a point is supplied, bounding-box prefilter + SQL Haversine distance (`distanceMeters <= radiusKm * 1000`).
4. Deterministic keyset ordering (`sort ASC, startAtUtc ASC, dinnerId::text ASC`), `LIMIT limit + 1`, and opaque cursor over the last returned row.

Discovery responses include the approximate public area only; the write-model aggregate is never returned.

### Response: 200 OK

```json
{
  "query": {
    "point": { "latitude": 17.4239, "longitude": 78.4738 },
    "radiusKm": 10,
    "requiredSlots": 3,
    "sort": "nearest"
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
      "host": {
        "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
        "displayName": "Asha Rao",
        "rating": { "average": 4.69, "count": 13 },
        "verified": true
      },
      "dinnerRating": { "average": 4.8, "count": 9 },
      "menuRating": { "average": 4.7, "count": 9 }
    }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid `lat`/`lng`/`radiusKm`/`limit` | domain validation or model binding | 400 | `errors` key |
| Empty result set | — | 200 | `results: []` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="get-apiv1dinnersid"></a>

## `GET /api/v1/dinners/{id}`

`GetDinnerDetails`. Public read model for one published dinner. It may reuse the `DinnerSearchView` projection (with the same public-area-only location rule) or read the Dinner aggregate and strip private fields.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `id` | GUID string | Dinner id |

### Response: 200 OK

```json
{
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "title": "Sunday Deccan Feast in Banjara Hills",
  "description": "A relaxed communal dinner at my family table...",
  "status": "PUBLISHED",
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
  "availableSlots": 5,
  "pricePerSlot": { "amount": 120000, "currency": "INR" },
  "pricingVersion": 2,
  "bookingMode": "INSTANT",
  "cancellationPolicy": { "type": "MODERATE", "freeCancellationHoursBeforeStart": 48 },
  "dietaryTags": ["VEGETARIAN", "HALAL"],
  "cuisineTags": ["HYDERABADI"],
  "host": { "hostId": "7f3c1a52-...", "displayName": "Asha Rao", "rating": { "average": 4.69, "count": 13 } },
  "rating": { "average": 4.8, "count": 9 }
}
```

The exact `address`/`geoPoint` from `Dinner.Venue` must not appear here; that is revealed through the booking flow, not Discovery.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown dinner | no code in `Errors.Dinner` for not-found | 404 | ProblemDetails with `title` |
| Malformed GUID | model binding | 400 | `errors` key |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- `GET /api/v1/dinners/{id}/bookings` is a separate **host-only** endpoint documented in [Dinners](./Dinners.md#get-apiv1dinnersidbookings); this one is public.
- Ratings are eventually consistent with the Reviews context; a newly submitted review may not be reflected immediately.
