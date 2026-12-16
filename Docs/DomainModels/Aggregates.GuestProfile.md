# GuestProfile Aggregate

| | |
|---|---|
| **Bounded context** | Profiles — *Supporting* subdomain |
| **Aggregate root** | `GuestProfile` (`guestId` = `userId`, UUID v7) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.4, §7.3 |

---

## 1. Purpose

`GuestProfile` is the **public identity, food preferences and reliability** of a guest. It is created by policy P01 when `UserRegistered` is raised. Hosts read a guest's reliability (completed bookings, late cancellations, no-shows) to decide whether to approve a booking request; dietary preferences and allergies are passed to hosts on a confirmed booking so they can prepare safely.

> One `GuestProfile` per user; `guestId` and `userId` are the same UUID v7. A user who is both Guest and Host has one of each profile.

---

## 2. Structure

```csharp
class GuestProfile                      // aggregate root
{
    GuestId         GuestId;             // = UserId
    DisplayName     DisplayName;
    Bio?            Bio;
    PhotoUrl?       PhotoUrl;
    HomeBase        HomeBase;
    DietaryTag[]    DietaryPreferences;
    Allergy[]       Allergies;
    ReliabilityStats Reliability;       // counters owned by this aggregate
    RatingSnapshot  RatingSnapshot;      // average, count
    ProfileStatus   Status;              // ACTIVE
    int             Version;

    static GuestProfile Create(userId, displayName);
    void Update(...);                   // raises GuestProfileUpdated
    void ApplyReliabilityEvent(event);  // raises GuestReliabilityUpdated (idempotent per bookingId)
    void ApplyRatingSnapshot(average, count);  // only from RatingSummaryUpdated
}

class ReliabilityStats                  // value object
{
    int CompletedBookings;
    int LateCancellations;
    int NoShows;
}
```

| Element | Details |
|---|---|
| **Root** | `GuestProfile` (`guestId` = `userId`) |
| **Value objects** | `DisplayName`, `Bio`, `PhotoUrl?`, `DietaryPreference[]` (`DietaryTag`), `Allergy[]`, `HomeBase`, `ReliabilityStats` (`completedBookings`, `lateCancellations`, `noShows`), `RatingSnapshot`, `ProfileStatus` |
| **Entities** | none |

### Value object rules

| Value object | Rule |
|---|---|
| `DietaryPreference[]` | Values from the controlled `DietaryTag` vocabulary (see [Shared Kernel](./SharedKernel.md#3-enumerations)). |
| `Allergy[]` | Values from the controlled `Allergen` vocabulary; shown to the host once a booking is `CONFIRMED` (H11). |
| `HomeBase` | Locality-level `city`/`region`/`countryCode`, not an exact address. |
| `ReliabilityStats` | Non-negative counters; changed **only** through reliability events, never by direct user edit. |
| `RatingSnapshot` | `{ average, count }`, denormalised from `RatingSummaryUpdated` (P16). |

---

## 3. Invariants

- **I-PRF-G1:** Exactly one `GuestProfile` per user; id equals `userId`.
- **I-PRF-G2:** Counters in `ReliabilityStats` never become negative.
- **I-PRF-G3:** Reliability updates are **idempotent per `bookingId`** — replaying `BookingCompleted`, `BookingCancelledByGuest(late=true)` or `NoShowRecorded` for the same booking must not double-count.
- **I-PRF-G4:** Only the owning user may update profile fields.
- **I-PRF-G5:** `ratingSnapshot` is updated only from `RatingSummaryUpdated`; it is not computed locally.

---

## 4. Commands → events

| Command / trigger | Event(s) |
|---|---|
| `CreateGuestProfile` (policy P01, from `UserRegistered`) | `GuestProfileCreated` |
| `UpdateGuestProfile` | `GuestProfileUpdated` |
| `UpdateGuestReliability` (policy P18, from booking events) | `GuestReliabilityUpdated` |
| `RefreshProfileRating` (policy P16, from `RatingSummaryUpdated`) | *(denormalised snapshot update only)* |

### Reliability triggers (P18)

| Source event | Counter change |
|---|---|
| `BookingCompleted` | `completedBookings + 1` |
| `BookingCancelledByGuest` with `late = true` | `lateCancellations + 1` |
| `NoShowRecorded` | `noShows + 1` |

---

## 5. User stories served

| Story | Notes |
|---|---|
| US-PRF-01 · Manage guest profile | Guest sets bio, home city, dietary preferences and allergies so hosts can prepare. |
| US-PRF-04 · Guest reliability | Host sees completed bookings, late cancellations and no-shows to approve wisely. |
| US-REV-01 / US-REV-02 | Guest rating summaries are denormalised here for display; reviews themselves stay in the Reviews context. |
| US-DSC-04 · View dinner detail | Host's public profile summary is shown; guest allergies are disclosed to the host only on a confirmed booking. |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `GuestProfileRepository` | `findById(guestId)`, `save(profile, expectedVersion)` |

Read side: `HostPublicProfileView` / host-facing reliability view; ratings are refreshed by P16.

---

## 7. JSON document

```json
{
  "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "version": 5,
  "displayName": "Ravi Kumar",
  "bio": "Software engineer who enjoys discovering local food.",
  "photoUrl": null,
  "homeBase": { "city": "Hyderabad", "region": "Telangana", "countryCode": "IN" },
  "dietaryPreferences": ["NON_VEGETARIAN", "HALAL"],
  "allergies": ["PEANUTS"],
  "reliability": {
    "completedBookings": 6,
    "lateCancellations": 0,
    "noShows": 0
  },
  "ratingSnapshot": { "average": 4.9, "count": 5 },
  "status": "ACTIVE",
  "createdAt": "2026-12-02T11:00:00Z",
  "updatedAt": "2026-12-16T09:00:00Z"
}
```

---

## 8. Database tables

The root row holds identity, preferences and the rating replica. Reliability counters are updated idempotently from Booking events, so a separate inbox records which `bookingId` has already been applied. `guestId` **is** `userId`, enforced by a UNIQUE constraint.

### `GuestProfiles`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `GuestId.Value` = `userId` |
| `UserId` | `uuid` | Required, UNIQUE; identity-only link to `UserAccount` (same value as `Id`) |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `DisplayName` | `varchar(50)` | Required; `DisplayName.Value` |
| `Bio` | `varchar(1000)` | Required; `Bio.Value` |
| `PhotoUrl` | `varchar(2048)` | Nullable |
| `HomeBaseCity` | `varchar(200)` | Required; `HomeBase.City` |
| `HomeBaseRegion` | `varchar(200)` | Nullable |
| `HomeBaseCountryCode` | `varchar(2)` | Required; ISO-3166 alpha-2 |
| `CompletedBookings` | `integer` | `ReliabilityStats`, ≥ 0 |
| `LateCancellations` | `integer` | `ReliabilityStats`, ≥ 0 |
| `NoShows` | `integer` | `ReliabilityStats`, ≥ 0 |
| `RatingAverage` | `numeric(3,2)` | Local `RatingSnapshot.Average` replica |
| `RatingCount` | `integer` | Local `RatingSnapshot.Count` replica |
| `Status` | `varchar(20)` | `ProfileStatus.Name` — `ACTIVE` |
| `DietaryPreferences` | `text[]` | `DietaryTag.Name` values |
| `Allergies` | `text[]` | `Allergen.Name` values |
| `CreatedAtUtc` | `timestamptz` | Required |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; UNIQUE on `UserId`.
- Index on `Status` for administration queries.

### `GuestProfileReliabilityInbox`

| Column | Type | Constraints / notes |
|---|---|---|
| `GuestId` | `uuid` | PK part 1; FK → `GuestProfiles.Id`, `ON DELETE CASCADE` |
| `BookingId` | `uuid` | PK part 2; source `BookingCompleted` / `BookingCancelledByGuest` / `NoShowRecorded` |
| `ProcessedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- Composite PK on (`GuestId`, `BookingId`) — the same booking can never increment `CompletedBookings`, `LateCancellations` or `NoShows` twice, even under at-least-once event delivery.
- This table backs `ProcessedReliabilityBookingIds`; it is a technical inbox, not part of the domain document.

---

## 9. Design notes

- The aggregate is deliberately small: it holds **counters and preferences**, not bookings or reviews. Those remain owned by Booking and Reviews and are referenced by events.
- Idempotency (I-PRF-G3) is essential because domain events are delivered **at-least-once**; the inbox/processed-booking table is part of the reliability update mechanism.
- Unlike `HostProfile`, there is no verification workflow here; trust is expressed through reliability counters and guest ratings.
