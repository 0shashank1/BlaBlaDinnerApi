# Discovery endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These read-side endpoints come from `blabladinner-domain-model.md` §11 / §6.7 / §8.3 and `Docs/DomainModels/Architecture.md` §10. There is no controller or handler for them; calling these routes against the running API returns `404`. Routes are shown with the design sketch's `/api/v1` prefix.

Discovery has **no aggregates**. It owns `DinnerSearchView` projections built from Dinner/Domain events and is eventually consistent with the Dinner, Booking, and Reviews contexts. The exact venue address and precise guest location are never published here — only `publicArea` with an approximate point and radius.

<a id="get-apiv1discoverydinners"></a>

## `GET /api/v1/discovery/dinners`

`SearchDinners`. Public; no token required in the design model.

### Query parameters

| Parameter | Type | Notes |
|---|---|---|
| `lat`, `lng` | number | Search point (WGS-84); `lat` ∈ [-90,90], `lng` ∈ [-180,180] |
| `radiusKm` | number | Maximum distance from the point |
| `from`, `to` | ISO-8601 date | Start-date window |
| `slots` | integer | Required party size; results must have `availableSlots ≥ slots` |
| `maxPrice` | integer | Minor units, inclusive |
| `dietary` | string or CSV | `VEGETARIAN`, `NON_VEGETARIAN`, `HALAL`, `GLUTEN_FREE`, … |
| `minRating` | number | Minimum (dinner/host) rating |
| `sort` | string | `distance` (default) or `startAt`; default ordering `distance ASC, startAt ASC` |
| `limit` | integer | Page size; keyset pagination via `cursor` |

Example: `/api/v1/discovery/dinners?lat=17.4239&lng=78.4738&radiusKm=10&from=2027-01-01&to=2027-01-31&slots=3&maxPrice=200000&dietary=HALAL&minRating=4&sort=distance&limit=20`

### Query handler algorithm

1. Bounding-box pre-filter → `ST_DWithin(publicPoint, :point, :radiusMeters)`.
2. Filter `status = PUBLISHED`, `startAt > now`, `bookingClosesAt > now`, `availableSlots ≥ slots`, date range, price, tags, rating.
3. Compute `distanceMeters`, sort, and return a keyset page.

### Response: 200 OK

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
