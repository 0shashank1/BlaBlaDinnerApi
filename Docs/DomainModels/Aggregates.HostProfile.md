# HostProfile Aggregate

| | |
|---|---|
| **Bounded context** | Profiles — *Supporting* subdomain |
| **Aggregate root** | `HostProfile` (`hostId` = `userId`, UUID v7) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.4, §7.3 |

---

## 1. Purpose

`HostProfile` is the **public identity and reputation** of a host: what guests read when deciding whether to book. It is created by the `HostRoleGranted` event from IAM, holds self-described information (bio, languages, cuisines, home base), and carries a denormalised `ratingSnapshot` refreshed from the Reviews context. It has **no child entities**.

> One `HostProfile` per user; `hostId` and `userId` are the same UUID v7. A user who is both Guest and Host has one of each profile.

---

## 2. Structure

```csharp
class HostProfile                       // aggregate root
{
    HostId            HostId;            // = UserId
    DisplayName       DisplayName;       // 2..50 chars
    Bio               Bio;               // <= 1000 chars
    PhotoUrl?         PhotoUrl;
    LanguageCode[]    Languages;
    CuisineTag[]      CuisineSpecialties;
    HomeBase          HomeBase;          // city, region, countryCode
    Verification      Verification;      // status, verifiedAt?, verifiedBy?
    RatingSnapshot    RatingSnapshot;    // average, count (read-only to own commands)
    ProfileStatus     Status;            // ACTIVE
    int               Version;

    static HostProfile Create(userId, displayName);
    void Update(displayName, bio, languages, cuisines, homeBase, actorId);
    void Verify(adminId);                // raises HostVerified
    void RevokeVerification(adminId);
    void ApplyRatingSnapshot(average, count);  // only from RatingSummaryUpdated
}
```

| Element | Details |
|---|---|
| **Root** | `HostProfile` (`hostId` = `userId`) |
| **Value objects** | `DisplayName` (2–50), `Bio` (≤ 1000), `LanguageCode[]`, `CuisineTag[]`, `HomeBase`, `VerificationStatus` {`UNVERIFIED`,`VERIFIED`,`REVOKED`}, `RatingSnapshot` (`average`, `count`), `ProfileStatus` |
| **Entities** | none |

### Value object rules

| Value object | Rule |
|---|---|
| `DisplayName` | 2–50 characters; the only identity field shown publicly. |
| `Bio` | Optional free text, at most 1000 characters. |
| `LanguageCode` | Controlled language codes (e.g. `en`, `te`, `hi`). |
| `CuisineTag` | Controlled cuisine vocabulary (e.g. `HYDERABADI`, `SOUTH_INDIAN`). |
| `HomeBase` | `city`, `region`, `countryCode`; locality-level, not the exact venue address. |
| `VerificationStatus` | `UNVERIFIED` on creation; only an Admin may set `VERIFIED` / `REVOKED`. |
| `RatingSnapshot` | `{ average, count }`, denormalised; updated **only** from `RatingSummaryUpdated` (P16); read-only to the profile's own commands. |

---

## 3. Invariants

- **I-PRF-H1:** Exactly one `HostProfile` per user; id equals `userId`.
- **I-PRF-H2:** Verification status may only be changed by an Admin (`VerifyHost`), never by the host.
- **I-PRF-H3:** `ratingSnapshot` may only be updated from the `RatingSummaryUpdated` integration event; it is never computed inside this aggregate.
- **I-PRF-H4:** Only the owning user may update their own profile fields.
- **I-PRF-H5:** `average` is a rounded 2-decimal value derived from a `RatingSummary`; the profile never stores individual reviews.

---

## 4. Commands → events

| Command | Event(s) |
|---|---|
| `CreateHostProfile` (policy P02, from `HostRoleGranted`) | `HostProfileCreated` |
| `UpdateHostProfile` | `HostProfileUpdated` |
| `VerifyHost` (Admin) | `HostVerified` |
| `RevokeHostVerification` (Admin) | `HostVerificationRevoked` |
| `RefreshProfileRating` (policy P16, from `RatingSummaryUpdated`) | *(no new domain event — denormalised snapshot update)* |

`HostPublicProfileView` in Discovery is projected from profile events plus rating events and serves `GetHostPublicProfile`.

---

## 5. User stories served

| Story | Notes |
|---|---|
| US-PRF-02 · Manage host profile | Host describes self, languages and cuisine specialties so guests trust them. |
| US-PRF-03 · View public host profile | Guests see bio, rating summary, past dinners and recent reviews (reviews are read from the Reviews context, not stored here). |
| US-ADM-03 · Verify host | Admin grants a manual verification badge (`VERIFIED`). |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `HostProfileRepository` | `findById(hostId)`, `save(profile, expectedVersion)` |

Read side: `HostPublicProfileView` (Profiles/Discovery projection) → `GetHostPublicProfile`.

---

## 7. JSON document

```json
{
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "version": 3,
  "displayName": "Asha Rao",
  "bio": "Home cook from Hyderabad. I love hosting Deccan-style feasts for curious travellers and neighbours.",
  "photoUrl": "https://cdn.example.com/avatars/asha-rao.jpg",
  "languages": ["en", "te", "hi"],
  "cuisineSpecialties": ["HYDERABADI", "SOUTH_INDIAN"],
  "homeBase": { "city": "Hyderabad", "region": "Telangana", "countryCode": "IN" },
  "verification": {
    "status": "VERIFIED",
    "verifiedAt": "2026-12-05T10:00:00Z",
    "verifiedBy": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b0ad"
  },
  "ratingSnapshot": { "average": 4.69, "count": 13 },
  "status": "ACTIVE",
  "createdAt": "2026-12-01T09:05:00Z",
  "updatedAt": "2026-12-16T08:10:00Z"
}
```

---

## 8. Database tables

A single root row holds the profile. The small string collections (`Languages`, `CuisineSpecialties`) are stored as Postgres text arrays, and the rating snapshot is a local replica refreshed by `RatingSummaryUpdated` (P16) — never written by this context. `hostId` **is** `userId`, so a UNIQUE constraint on `UserId` guarantees one host profile per account.

### `HostProfiles`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `HostId.Value` = `userId` |
| `UserId` | `uuid` | Required, UNIQUE; identity-only link to `UserAccount` (the same value as `Id`) |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `DisplayName` | `varchar(50)` | Required; `DisplayName.Value` (2–50 chars) |
| `Bio` | `varchar(1000)` | Required; `Bio.Value` |
| `PhotoUrl` | `varchar(2048)` | Nullable; `PhotoUrl.Value` |
| `HomeBaseCity` | `varchar(200)` | Required; `HomeBase.City` |
| `HomeBaseRegion` | `varchar(200)` | Nullable; `HomeBase.Region` |
| `HomeBaseCountryCode` | `varchar(2)` | Required; ISO-3166 alpha-2 |
| `VerificationStatus` | `varchar(20)` | `VerificationStatus.Name` — `UNVERIFIED` / `VERIFIED` / `REVOKED` |
| `VerifiedAtUtc` | `timestamptz` | Nullable; `Verification.VerifiedAtUtc` |
| `VerifiedBy` | `uuid` | Nullable; admin `userId` who verified |
| `RatingAverage` | `numeric(3,2)` | Local `RatingSnapshot.Average` replica, e.g. `4.69` |
| `RatingCount` | `integer` | Local `RatingSnapshot.Count` replica |
| `Status` | `varchar(20)` | `ProfileStatus.Name` — `ACTIVE` |
| `Languages` | `text[]` | `LanguageCode.Value` values, e.g. `en`, `te`, `hi` |
| `CuisineSpecialties` | `text[]` | `CuisineTag.Value` values, e.g. `HYDERABADI` |
| `CreatedAtUtc` | `timestamptz` | Required |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; UNIQUE on `UserId` (one host profile per account).
- Index on `Status` for administration queries.
- Reliability counters and rating statistics are **replicas**; the authoritative values live in Profiles' event handlers and `RatingSummary` respectively.

---

## 9. Design notes

- Created **reactively**: IAM raises `HostRoleGranted` and policy P02 issues `CreateHostProfile`; there is no separate "create host profile" user action.
- The rating snapshot is an intentional **denormalisation**: it avoids a synchronous call to the Reviews context on every profile read, and is safe to rebuild because `RatingSummaryUpdated` carries the authoritative values.
- Public DTOs expose only display name, bio, photo, verification and rating — never the account e-mail (see [Architecture §6](./Architecture.md#6-security-and-privacy)).
