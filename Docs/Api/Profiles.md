# Profile endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These endpoints are specified in `blabladinner-domain-model.md` §11 / `Docs/DomainModels/Architecture.md` §10 and modelled by the `HostProfile` and `GuestProfile` aggregates (§6.4), but no controller, Contracts DTO, or handler exists. Calling these routes against the running API returns `404`.

Domain context:

- `HostProfile` id = `hostId` = `userId`; `GuestProfile` id = `guestId` = `userId` (one profile per user).
- Error codes come from `Errors.Profile` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`: `Profile.Required`, `Profile.Invalid`, `Profile.NotOwner`, `Profile.UnknownReliabilityEvent`.
- The rating snapshot on a profile is denormalised and read-only to profile commands; it changes only via `RatingSummaryUpdated` events.

<a id="get-apiv1meguest-profile"></a>

## `GET /api/v1/me/guest-profile`

Returns the caller's guest profile.

### Authorization

- Role: `guest`; the id comes from the token's `sub` claim.

### Request

No body/query parameters.

### Response: 200 OK

```json
{
  "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "displayName": "Ada Rao",
  "bio": "Always up for a long dinner and a good story.",
  "dietaryPreferences": ["VEGETARIAN"],
  "allergies": ["PEANUTS"],
  "homeBase": {
    "locality": "Banjara Hills",
    "city": "Hyderabad",
    "region": "Telangana",
    "countryCode": "IN"
  },
  "reliabilityStats": {
    "completedBookings": 12,
    "lateCancellations": 1,
    "noShows": 0
  },
  "rating": { "average": 4.8, "count": 9 }
}
```

| Field | Source |
|---|---|
| `displayName` | `DisplayName` VO (2–50 chars) |
| `bio` | `Bio` VO (≤ 1000 chars) |
| `dietaryPreferences` / `allergies` | `DietaryTag[]` / `Allergy[]` |
| `reliabilityStats` | Updated only by reliability events, idempotent per `bookingId` |
| `rating` | Denormalised `RatingSnapshot`; eventually consistent |

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| No profile for the caller | no dedicated code in `Errors.Profile` | 404 | ProblemDetails with `title` |
| Invalid token | — | 401 | Authorization middleware |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1meguest-profile"></a>

## `PUT /api/v1/me/guest-profile`

Replaces the caller's guest profile. Maps to the guest-profile update use case, which raises `GuestProfileUpdated`.

### Authorization

- Role: `guest`; must be the profile owner.

### Request

```json
{
  "displayName": "Ada Rao",
  "bio": "Always up for a long dinner and a good story.",
  "dietaryPreferences": ["VEGETARIAN"],
  "allergies": ["PEANUTS"],
  "homeBase": {
    "locality": "Banjara Hills",
    "city": "Hyderabad",
    "region": "Telangana",
    "countryCode": "IN"
  }
}
```

`reliabilityStats` and `rating` are **not** writable; they are maintained by events.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Blank `displayName`, invalid `countryCode`, etc. | `Profile.Required` / `Profile.Invalid` | 400 | `errors` key |
| Caller is not the owner | `Profile.NotOwner` | 409 | `errorCodes: ["Profile.NotOwner"]` |
| Unknown reliability event (not sent by this endpoint) | `Profile.UnknownReliabilityEvent` | 400 | `errors` key |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- `displayName` must be 2–50 characters; `bio` at most 1000; `countryCode` is ISO-3166-1 alpha-2.
- The update is a full replacement (`PUT`); omitted fields should not be interpreted as partial updates.

<a id="get-apiv1mehost-profile"></a>

## `GET /api/v1/me/host-profile`

Returns the caller's host profile.

### Authorization

- Role: `host`; id comes from the token's `sub` claim.

### Response: 200 OK

```json
{
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "displayName": "Asha Rao",
  "bio": "I cook Hyderabadi food for friends every Sunday.",
  "languages": ["en-IN", "te-IN"],
  "cuisines": ["HYDERABADI"],
  "homeBase": {
    "locality": "Banjara Hills",
    "city": "Hyderabad",
    "region": "Telangana",
    "countryCode": "IN"
  },
  "verificationStatus": "UNVERIFIED",
  "rating": { "average": 4.69, "count": 13 }
}
```

`verificationStatus` is `UNVERIFIED`, `VERIFIED`, or `REVOKED` and is changed only by Admin commands.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| No profile for the caller | no dedicated code in `Errors.Profile` | 404 | ProblemDetails with `title` |
| Invalid token | — | 401 | Authorization middleware |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1mehost-profile"></a>

## `PUT /api/v1/me/host-profile`

Replaces the caller's host profile. Raises `HostProfileUpdated`.

### Authorization

- Role: `host`; must be the profile owner.

### Request

```json
{
  "displayName": "Asha Rao",
  "bio": "I cook Hyderabadi food for friends every Sunday.",
  "languages": ["en-IN", "te-IN"],
  "cuisines": ["HYDERABADI"],
  "homeBase": {
    "locality": "Banjara Hills",
    "city": "Hyderabad",
    "region": "Telangana",
    "countryCode": "IN"
  }
}
```

`verificationStatus` and `rating` are not writable. The first `PUT` would naturally create the profile (id = `userId`).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid display name / bio / language / cuisine | `Profile.Required` / `Profile.Invalid` | 400 | `errors` key |
| Caller is not the owner | `Profile.NotOwner` | 409 | `errorCodes: ["Profile.NotOwner"]` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="get-apiv1hostshostid"></a>

## `GET /api/v1/hosts/{hostId}`

Public host profile used by guests before booking. Maps to `GetHostPublicProfile`.

### Authorization

- Public. No token required in the design model.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `hostId` | GUID string | Identifies the host profile (same value as the user id) |

### Response: 200 OK

Same shape as the host profile above, excluding any private contact details. The `rating` snapshot is safe to expose; the design model explicitly forbids publishing an exact dinner venue address to Discovery, not the host's general locality.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown host | no dedicated code in `Errors.Profile` | 404 | ProblemDetails with `title` |
| Malformed GUID | model binding / `Profile.Invalid` | 400 | `errors` key |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- This is a read model of `HostProfile`; it is eventually consistent with the host's ratings.
- With the current live API, a GET to this route returns `404` because only `POST /api/v1/hosts/{hostId}/menus` is implemented.
