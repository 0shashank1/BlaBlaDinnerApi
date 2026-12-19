# Reviews & ratings endpoints (designed)

> **Status: IMPLEMENTED (MVP-3).** All endpoints below are live under `/api/v1` via `ReviewsController` and `RatingsController`, with Application handlers and Contracts DTOs. `GET /ratings/...` and `GET /reviews` are public; listing hidden reviews requires an `ADMIN` bearer token. Rating summaries are applied in the same unit of work for the MVP (no outbox/inbox pipeline yet) using idempotent domain methods, so swapping in an async consumer later does not change domain code. Routes are shown with the design sketch's `/api/v1` prefix.

Domain context:

- `ReviewOpportunity` (id = `bookingId`) holds `ReviewSlot`s opened by `BookingCompleted`. Guest slots: `DINNER`, `HOST`, `MENU`; host slot (attended bookings only): `GUEST`. Window = completion + 14 days (I-REV-3).
- `Review` (id, bookingId, version) holds at most one `ReviewReply`, a `ReviewStatus` (`PUBLISHED`/`HIDDEN`), and criteria scores.
- `RatingSummary` (id = `subjectType#subjectId`) keeps `count`, `sum`, and a 1..5 distribution; `average = round(sum / count, 2)`. It is eventually consistent with `Review`.
- Error codes come from `Errors.Review` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`. Validation → **400** with `errors`; conflict → **409** with `errorCodes`; not found → **404**.

### Subject types and allowed criteria

| Subject | Allowed criteria |
|---|---|
| `DINNER` | `FOOD`, `AMBIENCE`, `VALUE` |
| `HOST` | `HOSPITALITY`, `COMMUNICATION`, `CLEANLINESS` |
| `MENU` | `TASTE`, `VARIETY`, `ACCURACY` |
| `GUEST` | `RESPECT`, `PUNCTUALITY`, `COMMUNICATION` |

Overall and criterion scores are integers 1–5; `body` ≤ 2000 chars.

<a id="get-apiv1mereview-opportunities"></a>

## `GET /api/v1/me/review-opportunities`

`ListMyReviewOpportunities`. Role: `user` (authenticated); returns the caller's open/expired/completed slots.

### Response: 200 OK

```json
{
  "items": [
    {
      "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
      "reviewWindow": {
        "opensAt": "2027-01-10T20:30:00Z",
        "closesAt": "2027-01-24T20:30:00Z"
      },
      "slots": [
        {
          "slotId": "0193b000-0000-7000-8000-000000000301",
          "reviewer": { "userId": "7f3c1a52-...", "role": "GUEST" },
          "subject": { "type": "HOST", "id": "7f3c1a52-..." },
          "status": "OPEN",
          "reviewId": null
        }
      ]
    }
  ]
}
```

Open slots are consumed by `POST /reviews`; expired slots cannot be used (I-REV-2).

<a id="post-apiv1reviews"></a>

## `POST /api/v1/reviews`

`SubmitReview` → `ReviewSubmitted`, then `reviews.rating-summary-updated.v1`. Role: `user` (the slot's designated reviewer).

### Request

`Idempotency-Key` header recommended.

```json
{
  "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
  "slotId": "0193b000-0000-7000-8000-000000000301",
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
```

`slotId` is not in the command example in §8.1 but is needed to enforce I-REV-2; an alternative is to derive the slot from `(bookingId, subject.type, caller)`.

### Response: 200 OK

```json
{
  "id": "0193b000-0000-7000-8000-000000000401",
  "bookingId": "9d5a2f80-...",
  "subject": { "type": "HOST", "id": "7f3c1a52-..." },
  "overall": 5,
  "criteria": [{ "criterion": "HOSPITALITY", "score": 5 }],
  "title": "A warm evening",
  "body": "Asha made us feel at home...",
  "status": "PUBLISHED",
  "version": 1
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Missing/invalid score, body, or subject | `Review.Required` / `Review.Invalid` | 400 | `errors` key |
| Unknown subject type or criteria not allowed for subject | `Review.UnknownSubjectType` / `Review.Invalid` | 400 | `errors` |
| Duplicate criterion in body | `Review.DuplicateCriterion` | 400 | `errors` |
| Author is the subject owner (I-REV-6) | `Review.SelfNotAllowed` | 409 | `errorCodes` |
| Slot not found for the opportunity | `Review.SlotNotFound` | 404 | `errorCodes` |
| Slot already used / window passed / wrong reviewer | `Review.SlotUnavailable` / `Review.WindowClosed` / `Review.ReviewerMismatch` | 409 | `errorCodes` |
| Second review for `(bookingId, subject.type)` (I-REV-4) | design code `REVIEW_ALREADY_SUBMITTED` | 409 | `errorCodes` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="put-apiv1reviewsid"></a>

## `PUT /api/v1/reviews/{id}`

Edits a published review, raising `ReviewEdited`. Role: original author.

### Request

```json
{
  "overall": 4,
  "criteria": [{ "criterion": "HOSPITALITY", "score": 4 }],
  "title": "A good evening",
  "body": "Warm hosting, excellent food."
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Caller is not the author | `Review.NotOwned` | 409 | `errorCodes` |
| Review hidden | `Review.NotEditable` | 409 | `errorCodes` |
| More than 48 h after submission | `Review.EditWindowClosed` | 409 | `errorCodes` |
| Invalid scores/criteria | `Review.Invalid` / `Review.DuplicateCriterion` | 400 | `errors` |
| Unknown review | — | 404 | ProblemDetails with `title` |

`RatingSummary` updates are idempotent per `(reviewId, reviewVersion)` (I-REV-11), so an edit replaces the old score rather than adding a second one.

<a id="post-apiv1reviewsidreply"></a>

## `POST /api/v1/reviews/{id}/reply`

Adds the single reply allowed by I-REV-7, raising `ReviewReplied`. Role: subject owner (host for `DINNER`/`HOST`/`MENU`, guest for `GUEST`).

### Request

```json
{ "body": "Thank you for coming — it was a pleasure!" }
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Caller is not the subject owner | `Review.ReplyForbidden` | 409 | `errorCodes` |
| A reply already exists | `Review.ReplyExists` | 409 | `errorCodes` |
| Review hidden | `Review.NotEditable` | 409 | `errorCodes` |
| Unknown review | — | 404 | ProblemDetails with `title` |

<a id="post-apiv1reviewsidreport"></a>

## `POST /api/v1/reviews/{id}/report`

Flags a review for moderation, raising `ReviewReported`. Role: any authenticated user.

### Request

```json
{ "reason": "Contains personal information." }
```

### Response: 200 OK

```json
{ "reviewId": "0193b000-...", "reported": true }
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown review | — | 404 | ProblemDetails with `title` |
| Invalid/blank reason | `Review.Required` / `Review.Invalid` | 400 | `errors` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

Reports do not change the review's `PUBLISHED` state; only Admin hide/restore does (see [Admin](./Admin.md#post-apiv1adminreviewshide)).

<a id="get-apiv1ratingssubjecttypesubjectid"></a>

## `GET /api/v1/ratings/{subjectType}/{subjectId}`

`GetRatingSummary`. Public.

### Path parameters

| Parameter | Values |
|---|---|
| `subjectType` | `DINNER`, `HOST`, `MENU`, `GUEST` (case-sensitive in the design model) |
| `subjectId` | GUID string |

### Response: 200 OK

```json
{
  "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
  "count": 13,
  "average": 4.69,
  "distribution": { "1": 0, "2": 0, "3": 1, "4": 3, "5": 9 }
}
```

`HIDDEN` reviews are excluded (I-REV-9). `count = Σ distribution` and `sum = Σ(score × distribution[score])` (I-REV-10).

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown subject type | `Review.UnknownSubjectType` | 400 | `errors` key |
| Malformed GUID | model binding | 400 | `errors` key |
| No summary yet | — | 200 | `count: 0`, `average: 0`, zero distribution |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

<a id="get-apiv1reviewssubjecttypesubjectid"></a>

## `GET /api/v1/reviews?subjectType=&subjectId=`

`ListReviews`. Public.

### Query parameters

| Parameter | Notes |
|---|---|
| `subjectType` | Required; `DINNER`, `HOST`, `MENU`, `GUEST` |
| `subjectId` | Required GUID |
| `status` | Optional `PUBLISHED` (default) or `HIDDEN` (admin) |
| `limit`, `cursor` | Proposed keyset pagination |

### Response: 200 OK

```json
{
  "items": [
    {
      "id": "0193b000-...",
      "subject": { "type": "HOST", "id": "7f3c1a52-..." },
      "overall": 5,
      "criteria": [{ "criterion": "HOSPITALITY", "score": 5 }],
      "title": "A warm evening",
      "body": "Asha made us feel at home...",
      "status": "PUBLISHED",
      "reply": { "body": "Thank you for coming!", "repliedAt": "2027-01-11T10:00:00Z" },
      "createdAt": "2027-01-11T08:00:00Z"
    }
  ],
  "page": { "nextCursor": null, "limit": 20 }
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Missing `subjectType`/`subjectId` | model binding / `Review.Required` | 400 | `errors` key |
| Unknown subject type | `Review.UnknownSubjectType` | 400 | `errors` key |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- Reviews are published immediately in the MVP; double-blind reveal (`PENDING_REVEAL`) is a future option (design §13 H4).
- Ratings are eventually consistent: the `ReviewSubmitted`/`ReviewEdited` events update `RatingSummary` through the outbox/inbox pipeline, so a just-submitted review may not affect the summary immediately.
- `Review.DistributionUnderflow` is a `RatingSummary` guard used when removing a score; it is not reachable from any of the endpoints above.
