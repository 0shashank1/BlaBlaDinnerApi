# Profile endpoints

> **Status: IMPLEMENTED.** All five profile routes are live with URL-segment API version `1.0`. Guest profiles are created during `POST /api/v1/auth/register`; host profiles are created when `POST /api/v1/me/roles/host` succeeds, so `GET /api/v1/me/host-profile` works immediately after upgrading.

Domain context:

- `HostProfile` id = `hostId` = `userId`; `GuestProfile` id = `guestId` = `userId` (one profile per user).
- Error codes come from `Errors.Profile` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`: `Profile.Required`, `Profile.Invalid`, `Profile.NotFound`, `Profile.NotOwner`, `Profile.UnknownReliabilityEvent`.
- The rating snapshot on a profile is denormalised and read-only to profile commands; it changes only via `RatingSummaryUpdated` events.
- `homeBase` is locality-level only: `city`, optional `region`, and ISO-3166-1 alpha-2 `countryCode`. No exact address is stored.
- `language` values are 2–3 letter codes with an optional 2-letter region, normalised to lowercase (for example, `en-IN` is returned as `en-in`).

<a id="get-apiv1meguest-profile"></a>

## `GET /api/v1/me/guest-profile`

Returns the caller's guest profile. Requires a bearer token containing the `GUEST` role. The id comes from the token's `sub` claim.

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
| `displayName` | `DisplayName` VO (2–50 chars), seeded from first + last name at registration |
| `bio` | `Bio` VO (≤ 1000 chars) |
| `dietaryPreferences` / `allergies` | Controlled vocabularies (`DietaryTag` / `Allergen`) |
| `reliabilityStats` | Updated only by reliability events, idempotent per `bookingId` |
| `rating` | Denormalised `RatingSnapshot`; eventually consistent |

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| No profile for the caller | `Profile.NotFound` | 404 | `errorCodes` / problem details |
| Missing/invalid token or no `GUEST` role | `Auth.InvalidAccessToken` / middleware | 401 / 403 | `errorCodes` / middleware |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1meguest-profile"></a>

## `PUT /api/v1/me/guest-profile`

Creates (if missing) or replaces the caller's guest profile. Maps to `UpsertGuestProfile` and raises `GuestProfileUpdated`.

### Request

```json
{
  "displayName": "Ada Rao",
  "bio": "Always up for a long dinner and a good story.",
  "dietaryPreferences": ["VEGETARIAN"],
  "allergies": ["PEANUTS"],
  "homeBase": {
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
| Blank `displayName`, invalid `countryCode`, unknown dietary/allergy value | `Profile.Required` / `Profile.Invalid` | 400 | `errors` key |
| Caller is not the owner | `Profile.NotOwner` | 409 | `errorCodes: ["Profile.NotOwner"]` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- `displayName` must be 2–50 characters; `bio` at most 1000; `countryCode` is ISO-3166-1 alpha-2.
- This is a full replacement: omitting `bio` clears it, omitting `dietaryPreferences`/`allergies` clears those lists, and omitting `homeBase` resets it to `city: "Unknown"`, `countryCode: "IN"`.

<a id="get-apiv1mehost-profile"></a>

## `GET /api/v1/me/host-profile`

Returns the caller's host profile. Requires a bearer token containing the `HOST` role; the id comes from the token's `sub` claim.

### Response: 200 OK

```json
{
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "displayName": "Asha Rao",
  "bio": "I cook Hyderabadi food for friends every Sunday.",
  "languages": ["en-in", "te-in"],
  "cuisines": ["HYDERABADI"],
  "homeBase": {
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
| No profile for the caller | `Profile.NotFound` | 404 | `errorCodes` / problem details |
| Missing/invalid token or no `HOST` role | `Auth.InvalidAccessToken` / middleware | 401 / 403 | `errorCodes` / middleware |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1mehost-profile"></a>

## `PUT /api/v1/me/host-profile`

Creates (if missing) or replaces the caller's host profile. Maps to `UpsertHostProfile` and raises `HostProfileUpdated`.

### Request

```json
{
  "displayName": "Asha Rao",
  "bio": "I cook Hyderabadi food for friends every Sunday.",
  "languages": ["en-IN", "te-IN"],
  "cuisines": ["HYDERABADI"],
  "homeBase": {
    "city": "Hyderabad",
    "region": "Telangana",
    "countryCode": "IN"
  }
}
```

`verificationStatus` and `rating` are not writable. The first `PUT` creates the profile (id = `userId`) if the host-role grant did not already create it.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Invalid display name / bio / language / cuisine | `Profile.Required` / `Profile.Invalid` | 400 | `errors` key |
| Caller is not the owner | `Profile.NotOwner` | 409 | `errorCodes: ["Profile.NotOwner"]` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="get-apiv1hostshostid"></a>

## `GET /api/v1/hosts/{hostId}`

Public host profile used by guests before booking. Maps to `GetHostPublicProfile`. No token required.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `hostId` | GUID string | Identifies the host profile (same value as the user id) |

### Response: 200 OK

Same shape as the host profile above. The `rating` snapshot is safe to expose; the design model explicitly forbids publishing an exact dinner venue address to Discovery, not the host's general locality.

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown host | `Profile.NotFound` | 404 | `errorCodes` / problem details |
| Malformed GUID | `Profile.Invalid` | 400 | `errors` key |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- This is a read model of `HostProfile`; it is eventually consistent with the host's ratings.
