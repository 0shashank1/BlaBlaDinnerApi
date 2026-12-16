# RatingSummary Aggregate

| | |
|---|---|
| **Bounded context** | Reviews & Ratings — *Supporting* subdomain |
| **Aggregate root** | `RatingSummary` (`summaryId` = `subjectType#subjectId`) |
| **Child entities** | none |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.9, §7.7 |

---

## 1. Purpose

`RatingSummary` holds aggregated rating statistics for one **Subject** (`DINNER`, `HOST`, `MENU`, `GUEST`): count, sum, distribution and derived average. It is updated eventually from `Review` events (P15) and its own `RatingSummaryUpdated` event fans out to Discovery (`DinnerSearchView`) and Profiles (`HostProfile` / `GuestProfile` `ratingSnapshot`) via P16. It can be **rebuilt from reviews at any time**.

---

## 2. Structure

```csharp
class RatingSummary                     // aggregate root
{
    string       SummaryId;              // "HOST#<uuid>"
    SubjectRef   Subject;                // type + id
    int          Count;
    int          Sum;
    Distribution Distribution;           // 1..5 buckets
    int          Version;

    decimal Average => Round(Sum / Count, 2);   // derived, not persisted

    void Add(int score);                  // new published review
    void Remove(int score);               // review hidden/deleted
    void Replace(int oldScore, int newScore);  // review edited
}
```

| Field | Meaning |
|---|---|
| `summaryId` | Composite identity `subjectType#subjectId`, e.g. `HOST#7f3c…b001`. |
| `subject` | `SubjectRef` = `{ type, id }` with `type ∈ {DINNER, HOST, MENU, GUEST}`. |
| `count` | Number of published reviews contributing to the summary. |
| `sum` | Sum of all contributing overall scores. |
| `distribution` | Buckets for scores 1–5; `distribution[score]` = number of reviews with that score. |
| `average` | Derived: `round(sum / count, 2)` — **not** persisted. |
| `version` | Optimistic-lock counter. |

---

## 3. Invariants

- **I-REV-10:** `count = Σ distribution`; `sum = Σ (score × distribution[score])`.
- **I-REV-11:** Updates are **idempotent** per (`reviewId`, `reviewVersion`) via an inbox table — at-least-once delivery must not double-count.
- Only **published** reviews contribute; hiding a review removes its score, restoring adds it back, editing replaces the old score with the new one.
- `average` is always derived from `count` and `sum`, never stored independently.

---

## 4. Operations & events

| Trigger (from `Review`) | Operation | Event |
|---|---|---|
| `ReviewSubmitted` | `add(score)` | `RatingSummaryUpdated` |
| `ReviewEdited` (score changed) | `replace(oldScore, newScore)` | `RatingSummaryUpdated` |
| `ReviewHidden` | `remove(score)` | `RatingSummaryUpdated` |
| `ReviewRestored` | `add(score)` | `RatingSummaryUpdated` |

`ReviewReplied` and `ReviewReported` do **not** change the rating, so they do not trigger recalculation.

### `reviews.rating-summary-updated.v1`

Key payload: `subject` (`type`, `id`), `count`, `average`. Consumers: `DinnerSearchView` (`dinnerRating`, `hostRating`, `menuRating` filters/sort) and `HostProfile` / `GuestProfile` rating snapshots. See [Messaging Contracts §2](./MessagingContracts.md#2-domain--integration-event-envelope) for a full envelope example.

---

## 5. User stories served

| Story | Notes |
|---|---|
| US-REV-04 · View ratings and reviews | `GetRatingSummary` returns average, count and star distribution for any subject. |
| US-DSC-01 / US-DSC-02 · Search and filter | Search results show and filter by dinner/host/menu rating (P16). |
| US-PRF-03 · View public host profile | Host profile shows a denormalised rating snapshot (P16). |
| US-ADM-02 · Moderate reviews | Hiding/restoring recalculates the summary (P15). |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `RatingSummaryRepository` | `findBySubject(subject)`, `save(summary, expectedVersion)` |

Persistence: `rating_summary` with primary key `(subject_type, subject_id)`; inbox tracking keyed by (`reviewId`, `reviewVersion`).

---

## 7. JSON document

```json
{
  "summaryId": "HOST#7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "version": 13,
  "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
  "count": 13,
  "sum": 61,
  "average": 4.69,
  "distribution": { "1": 0, "2": 0, "3": 1, "4": 2, "5": 10 },
  "updatedAt": "2027-01-11T08:00:02Z"
}
```

Check: `distribution` sums to `0+0+1+2+10 = 13 = count`; `sum = 3×1 + 4×2 + 5×10 = 3 + 8 + 50 = 61`; `average = round(61/13, 2) = 4.69` (I-REV-10).

---

## 8. Database tables

One row per subject plus an **inbox** that makes event application idempotent. `Count`, `Sum` and `Average` are derived from the five distribution buckets and are deliberately **not persisted** (I-REV-10), so they can never drift from the buckets.

### `RatingSummaries`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `varchar(80)` | PK; `SummaryId` = `subjectType#subjectId`, e.g. `HOST#7f3c…b001` |
| `SubjectType` | `varchar(20)` | `DINNER` / `HOST` / `MENU` / `GUEST`; the part before `#` |
| `SubjectId` | `uuid` | Identity-only reference; the part after `#` |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `Bucket1` | `integer` | Number of 1-star reviews; ≥ 0 |
| `Bucket2` | `integer` | Number of 2-star reviews; ≥ 0 |
| `Bucket3` | `integer` | Number of 3-star reviews; ≥ 0 |
| `Bucket4` | `integer` | Number of 4-star reviews; ≥ 0 |
| `Bucket5` | `integer` | Number of 5-star reviews; ≥ 0 |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; UNIQUE on (`SubjectType`, `SubjectId`).
- Derived (not stored): `Count = Σ buckets`, `Sum = Σ (score × bucket)`, `Average = round(Sum / Count, 2)`.

### `RatingSummaryInbox`

| Column | Type | Constraints / notes |
|---|---|---|
| `SummaryId` | `varchar(80)` | PK part 1; FK → `RatingSummaries.Id`, `ON DELETE CASCADE` |
| `ReviewId` | `uuid` | PK part 2; source `Review` id |
| `ReviewVersion` | `integer` | PK part 3; aggregate version of the source event |
| `ProcessedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- Composite PK on (`SummaryId`, `ReviewId`, `ReviewVersion`) — at-least-once delivery of `ReviewSubmitted` / `ReviewEdited` / `ReviewHidden` / `ReviewRestored` can never double-count (I-REV-11).
- The inbox survives rehydration, so a summary can be rebuilt by replaying published reviews without losing deduplication state.

---

## 9. Design notes

- **Eventually consistent by design:** `Review` is the source of truth; the summary is a derived projection with its own aggregate so high-frequency rating reads never lock review rows.
- **Rebuildability:** because all transitions are simple `add` / `remove` / `replace`, the summary can be rebuilt by replaying published reviews — useful for recovery and for tests.
- **Same shape for every subject:** one `RatingSummary` per (`subjectType`, `subjectId`), whether it is a dinner, host, menu or guest; menu ratings aggregate by `menuId` across dinners (H9).
