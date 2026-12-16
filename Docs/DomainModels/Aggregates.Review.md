# Review Aggregate

| | |
|---|---|
| **Bounded context** | Reviews & Ratings — *Supporting* subdomain |
| **Aggregate root** | `Review` (`reviewId`, `bookingId`, `version`) |
| **Child entity** | `ReviewReply` (`replyId`) — at most one |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.9, §7.7 |

---

## 1. Purpose

`Review` is a free-text opinion plus a 1–5 rating written by a participant about a **Subject** (`DINNER`, `HOST`, `MENU`, `GUEST`). It guards content rules (score range, per-subject criteria, text length), author/subject ownership, one reply, editing window and moderation state. Aggregated statistics are maintained separately in `RatingSummary`.

> This document replaces the older, single-purpose "Menu Review" and "Guest Rating" documents: in the redesigned model both are the same `Review` aggregate with a different `SubjectRef.type`.

---

## 2. Structure

```csharp
class Review                            // aggregate root
{
    ReviewId        ReviewId;
    BookingId       BookingId;
    DinnerId        DinnerId;
    ReviewerRef     Author;              // userId + role
    SubjectRef      Subject;             // type + id
    Rating          Rating;              // overall + criteria[]
    ReviewText      Text;                // title?, body <= 2000
    ReviewStatus    Status;              // PUBLISHED | HIDDEN
    ReviewReply?    Reply;               // at most one child entity
    ReviewReport[]  Reports;
    Instant         SubmittedAt;
    Instant         EditableUntil;       // submittedAt + 48 h
    int             Version;

    static Review Submit(opportunitySlot, author, subject, overall, criteria, title, body, now);
    void Edit(overall, criteria, title, body, authorId, now);   // raises ReviewEdited
    void Reply(authorId, body, now);                            // raises ReviewReplied
    void Report(reporterId, reason, now);                       // raises ReviewReported
    void Hide(moderatorId);                                     // raises ReviewHidden
    void Restore(moderatorId);                                  // raises ReviewRestored
}

class ReviewReply                        // local entity, 0..1
{
    ReplyId ReplyId;
    UserId  AuthorId;
    string  Body;
    Instant RepliedAt;
}
```

| Element | Details |
|---|---|
| **Root** | `Review` (`reviewId`, `bookingId`, `version`) |
| **Entities** | `ReviewReply` (`replyId`, `authorId`, `body`, `repliedAt`) — at most one |
| **Value objects** | `ReviewerRef`, `SubjectRef` (`type` {`DINNER`,`HOST`,`MENU`,`GUEST`}, `id`), `RatingScore`, `CriterionScore` (`criterion`, `score`), `ReviewText` (`title?`, `body ≤ 2000`), `ReviewStatus` {`PUBLISHED`,`HIDDEN`}, `ReviewReport` (`reporterId`, `reason`, `reportedAt`) |

### Criteria per subject (optional)

| Subject | Allowed criteria |
|---|---|
| `DINNER` | `FOOD`, `AMBIENCE`, `VALUE` |
| `HOST` | `HOSPITALITY`, `COMMUNICATION`, `CLEANLINESS` |
| `MENU` | `TASTE`, `VARIETY`, `ACCURACY` |
| `GUEST` | `RESPECT`, `PUNCTUALITY`, `COMMUNICATION` |

### Reply ownership

| Subject | Allowed reply author |
|---|---|
| `DINNER`, `HOST`, `MENU` | The host who owns the subject |
| `GUEST` | The guest who was reviewed |

---

## 3. Invariants

- **I-REV-4:** Exactly one review per (`bookingId`, `subject.type`) — enforced by a unique index.
- **I-REV-5:** Overall score is an integer 1–5; criteria must be valid for the subject type.
- **I-REV-6:** Author ≠ subject owner (prevents self-review / rating abuse, H8).
- **I-REV-7:** At most one reply, and only by the subject owner.
- **I-REV-8:** Edits by the author only, within 48 h of submission, and only while `PUBLISHED`.
- **I-REV-9:** `HIDDEN` reviews are excluded from rating calculations.

Additional guards: the reviewer must hold an unconsumed, unexpired `ReviewSlot` in `ReviewOpportunity` (I-REV-2 there); comment body ≤ 2000 chars; reviews are published immediately (`PUBLISHED`) in the MVP.

---

## 4. Lifecycle & events

**Review state:** `PUBLISHED → HIDDEN → PUBLISHED` (moderation).

| Command | Event(s) |
|---|---|
| `SubmitReview` (guest or host) | `ReviewSubmitted` |
| `EditReview` | `ReviewEdited` |
| `ReplyToReview` | `ReviewReplied` |
| `ReportReview` | `ReviewReported` |
| `HideReview` (Admin) | `ReviewHidden` |
| `RestoreReview` (Admin) | `ReviewRestored` |

Every content/moderating event triggers `RecalculateRating` (P15) on `RatingSummary`; `RatingSummaryUpdated` then refreshes `DinnerSearchView` and the profile rating snapshots (P16).

### Event payloads (key fields)

| Event | Payload |
|---|---|
| `ReviewSubmitted` | `reviewId`, `subject`, `score`, `authorId` |
| `ReviewEdited` / `ReviewReplied` / `ReviewReported` | `reviewId` |
| `ReviewHidden` / `ReviewRestored` | `reviewId`, `moderatorId` |

---

## 5. User stories served

| Story | Use case | Acceptance notes |
|---|---|---|
| US-REV-01 · Rate dinner, host and menu | `SubmitReview` | Guest with `COMPLETED` booking; score 1–5, comment ≤ 2000, optional criteria; one per (booking, subject); 14-day window; published immediately. |
| US-REV-02 · Rate guest as host | `SubmitReview` | Host reviews an attending guest; not for `NO_SHOW` or cancelled bookings. |
| US-REV-03 · Reply to a review | `ReplyToReview` | One public reply by the subject owner. |
| US-REV-04 · View ratings and reviews | `GetRatingSummary`, `ListReviews` | Average, count, distribution and paginated reviews per subject. |
| US-REV-05 · Edit own review | `EditReview` | Within 48 h, author only, while `PUBLISHED`. |
| US-REV-06 · Report review | `ReportReview` | User report for moderation. |
| US-ADM-02 · Moderate reviews | `HideReview`, `RestoreReview` | Hidden reviews excluded from lists and rating recalculation. |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `ReviewRepository` | `findById`, `existsByBookingAndSubject`, `save` |

Read side: `ReviewListView` (from review events) serves `ListReviews` / `GetRatingSummary` query details.

---

## 7. JSON document

```json
{
  "reviewId": "ab6c3a90-6666-4a6e-8005-000000000001",
  "version": 2,
  "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "author": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
  "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
  "rating": {
    "overall": 5,
    "criteria": [
      { "criterion": "HOSPITALITY", "score": 5 },
      { "criterion": "COMMUNICATION", "score": 5 },
      { "criterion": "CLEANLINESS", "score": 4 }
    ]
  },
  "text": {
    "title": "A warm evening",
    "body": "Asha made us feel at home from the first minute. Wonderful conversation and incredible biryani."
  },
  "status": "PUBLISHED",
  "reply": {
    "replyId": "ab6c3a90-6666-4a6e-8005-00000000a001",
    "authorId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
    "body": "Thank you Ravi and Meera, it was a pleasure hosting you!",
    "repliedAt": "2027-01-11T10:00:00Z"
  },
  "reports": [],
  "submittedAt": "2027-01-11T08:00:00Z",
  "editableUntil": "2027-01-13T08:00:00Z",
  "updatedAt": "2027-01-11T10:00:00Z"
}
```

---

## 8. Database tables

The root row holds the overall score and text; criteria, the single reply and reports are owned children. `Version` is the concurrency token. `ReviewSubmitted`, `ReviewEdited`, `ReviewHidden` and `ReviewRestored` are propagated asynchronously to `RatingSummary` — no rating statistics are stored here.

### `Reviews`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `ReviewId` |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `BookingId` | `uuid` | Required; identity-only reference to the source booking |
| `DinnerId` | `uuid` | Required; identity-only reference |
| `AuthorUserId` | `uuid` | Required; `ReviewerRef.UserId` (I-REV-6: ≠ `SubjectOwnerId`) |
| `AuthorRole` | `varchar(20)` | `GUEST` / `HOST` local copy of IAM role |
| `SubjectType` | `varchar(20)` | `DINNER` / `HOST` / `MENU` / `GUEST` |
| `SubjectId` | `uuid` | Required; identity-only reference |
| `SubjectOwnerId` | `uuid` | Required; only this user may reply (I-REV-7) |
| `OverallScore` | `integer` | Required; `RatingScore` 1–5 (I-REV-5) |
| `Title` | `varchar(120)` | Nullable; trimmed |
| `Body` | `varchar(2000)` | Required; trimmed |
| `Status` | `varchar(20)` | `ReviewStatus.Name` — `PUBLISHED` / `HIDDEN` |
| `SubmittedAtUtc` | `timestamptz` | Required |
| `EditableUntilUtc` | `timestamptz` | Required; `submittedAt + 48 hours` (I-REV-8) |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`.
- UNIQUE on (`BookingId`, `SubjectType`) — enforces I-REV-4 (one review per booking and subject type).
- Index on (`SubjectType`, `SubjectId`, `Status`) for review lists; index on `SubmittedAtUtc`.

### `ReviewCriteria`

| Column | Type | Constraints / notes |
|---|---|---|
| `ReviewId` | `uuid` | PK part 1; FK → `Reviews.Id`, `ON DELETE CASCADE` |
| `Criterion` | `varchar(20)` | PK part 2; e.g. `FOOD`, `HOSPITALITY`, `TASTE`, `RESPECT` |
| `Score` | `integer` | Required; 1–5 |

**Indexes / constraints**
- Composite PK on (`ReviewId`, `Criterion`). The allowed criterion set per subject type (I-REV-5) is a domain rule in `Criterion.AllowedFor`, not a database CHECK.

### `ReviewReplies`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `ReplyId` |
| `ReviewId` | `uuid` | Required FK → `Reviews.Id`, `ON DELETE CASCADE` |
| `AuthorId` | `uuid` | Required; must equal the review's `SubjectOwnerId` (I-REV-7) |
| `Body` | `varchar(2000)` | Required |
| `RepliedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`; UNIQUE on `ReviewId` — at most one reply per review (I-REV-7).

### `ReviewReports`

| Column | Type | Constraints / notes |
|---|---|---|
| `ReviewId` | `uuid` | PK part 1; FK → `Reviews.Id`, `ON DELETE CASCADE` |
| `ReporterId` | `uuid` | PK part 2; required |
| `ReportedAtUtc` | `timestamptz` | PK part 3; required |
| `Reason` | `varchar(1000)` | Required |

**Indexes / constraints**
- Composite PK on (`ReviewId`, `ReporterId`, `ReportedAtUtc`). Reports feed moderation only and never change the rating.

---

## 9. Design notes

- **One aggregate for all four subject types:** a `DINNER`, `HOST`, `MENU` or `GUEST` review differs only in `SubjectRef.type` and its allowed criteria — not in lifecycle or storage. This replaces the old, separate "MenuReview" and "GuestRating" models.
- **Ratings are eventually consistent:** the `Review` does not update a rating summary synchronously; it emits an event consumed by `RatingSummary` and then projected into search/profile views.
- **Menu ratings** aggregate by `menuId` across dinners, not by menu version (H9).
- **Moderation** flags `HIDDEN`; the rating summary must `remove(score)` on hide and `add(score)` on restore (P15).
