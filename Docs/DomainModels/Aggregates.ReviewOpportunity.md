# ReviewOpportunity Aggregate

| | |
|---|---|
| **Bounded context** | Reviews & Ratings — *Supporting* subdomain |
| **Aggregate root** | `ReviewOpportunity` (`opportunityId`, keyed by `bookingId`) |
| **Child entity** | `ReviewSlot` (`slotId`) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.9, §7.7 |

---

## 1. Purpose

`ReviewOpportunity` records **who is allowed to review what, and until when**, after a completed booking. It is created from `BookingCompleted` (P14) and grants exactly four review rights: the guest may review `DINNER`, `HOST` and `MENU`; the host may review `GUEST` (only when the booking was attended, i.e. `COMPLETED`, not `NO_SHOW`).

Separating this from `Review` keeps two rule sets small: this aggregate guards **eligibility and deadlines**; `Review` guards **content and moderation**.

---

## 2. Structure

```csharp
class ReviewOpportunity                // aggregate root, id = bookingId
{
    OpportunityId   OpportunityId;      // = bookingId
    BookingId       BookingId;
    DinnerId        DinnerId;
    HostId          HostId;
    GuestId         GuestId;
    MenuId          MenuId;
    ReviewWindow    Window;             // opensAt, closesAt
    ReviewSlot[]    Slots;              // 1..4 child entities
    int             Version;

    static ReviewOpportunity Open(bookingCompletedEvent, duration, now);
    ReviewId ConsumeSlot(slotId, reviewerId, reviewId, now);  // raises ReviewSubmitted from Review aggregate
    void ExpireSlots(now);              // raises ReviewOpportunitySlotExpired per open slot
}

class ReviewSlot                        // local entity
{
    SlotId      SlotId;
    ReviewerRef Reviewer;               // userId + role
    SubjectRef  Subject;                // type + id
    SlotStatus  Status;                 // OPEN | COMPLETED | EXPIRED
    ReviewId?   ReviewId;
}
```

| Element | Details |
|---|---|
| **Root** | `ReviewOpportunity` (id = `bookingId`) |
| **Entities** | `ReviewSlot` (`slotId`, `reviewer: {userId, role}`, `subject: {type, id}`, `status` {`OPEN`,`COMPLETED`,`EXPIRED`}, `reviewId?`) |
| **Value objects** | `ReviewWindow` (`opensAt`, `closesAt`), `ReviewerRef`, `SubjectRef` |

### Slots created from a completed booking

| Reviewer | Subject | Condition |
|---|---|---|
| Guest | `DINNER` | Always for a `COMPLETED` booking |
| Guest | `HOST` | Always for a `COMPLETED` booking |
| Guest | `MENU` | Always for a `COMPLETED` booking |
| Host | `GUEST` | Only if the booking was attended (`COMPLETED`, not `NO_SHOW`) |

### Review window

`opensAt = completion time`; `closesAt = opensAt + 14 days` (configurable via platform configuration). A timer (P17) expires open slots at `closesAt`.

---

## 3. Invariants

- **I-REV-1:** Slots are created only from a completed booking.
- **I-REV-2:** A slot can be consumed **once**, only while `now ≤ closesAt`, and only by the slot's designated reviewer.
- **I-REV-3:** Window = completion + 14 days (config).
- **I-REV-4 (opportunity):** Each (`bookingId`, `subject.type`) combination appears at most once across the slots.

---

## 4. Lifecycle & events

**Slot state:** `OPEN → COMPLETED | EXPIRED`.

| Command / trigger | Event(s) |
|---|---|
| `OpenReviewOpportunity` (policy P14, from `BookingCompleted`) | `ReviewOpportunityOpened` |
| `SubmitReview` → consumes one slot | *(the `Review` aggregate raises `ReviewSubmitted`)* |
| `ExpireReviewSlots` (timer P17) | `ReviewOpportunitySlotExpired` |

### Event payloads

| Event | Payload |
|---|---|
| `ReviewOpportunityOpened` | `bookingId`, `slots`, `closesAt` |
| `ReviewOpportunitySlotExpired` | `opportunityId`, `slotId` |

`ReviewableInteractionsView` projects this aggregate for `ListMyReviewOpportunities` (US-REV-07).

---

## 5. User stories served

| Story | Notes |
|---|---|
| US-REV-01 · Rate dinner, host and menu as guest | Guest consumes the `DINNER`/`HOST`/`MENU` slots during the window. |
| US-REV-02 · Rate guest as host | Host consumes the `GUEST` slot; not allowed for `NO_SHOW` or cancelled bookings. |
| US-REV-07 · Review opportunities list | `ListMyReviewOpportunities` shows what is still reviewable and the deadline. |

---

## 6. Ports / repository

| Port | Methods |
|---|---|
| `ReviewOpportunityRepository` | `findByBookingId`, `findOpenClosingBefore(instant)`, `save` |

---

## 7. JSON document

```json
{
  "opportunityId": "9d5a2f80-5555-4f5d-b004-000000000001",
  "bookingId": "9d5a2f80-5555-4f5d-b004-000000000001",
  "version": 2,
  "dinnerId": "8c4f1e70-4444-4e4c-a003-000000000001",
  "hostId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "guestId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002",
  "menuId": "5b7e2d90-3333-4d3b-9f02-000000000001",
  "window": {
    "opensAt": "2027-01-10T20:30:00Z",
    "closesAt": "2027-01-24T20:30:00Z"
  },
  "slots": [
    {
      "slotId": "ab6c3a90-7777-4a7f-9006-00000000c001",
      "reviewer": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
      "subject": { "type": "DINNER", "id": "8c4f1e70-4444-4e4c-a003-000000000001" },
      "status": "OPEN",
      "reviewId": null
    },
    {
      "slotId": "ab6c3a90-7777-4a7f-9006-00000000c002",
      "reviewer": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
      "subject": { "type": "HOST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001" },
      "status": "COMPLETED",
      "reviewId": "ab6c3a90-6666-4a6e-8005-000000000001"
    },
    {
      "slotId": "ab6c3a90-7777-4a7f-9006-00000000c003",
      "reviewer": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "role": "GUEST" },
      "subject": { "type": "MENU", "id": "5b7e2d90-3333-4d3b-9f02-000000000001" },
      "status": "OPEN",
      "reviewId": null
    },
    {
      "slotId": "ab6c3a90-7777-4a7f-9006-00000000c004",
      "reviewer": { "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001", "role": "HOST" },
      "subject": { "type": "GUEST", "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002" },
      "status": "OPEN",
      "reviewId": null
    }
  ],
  "createdAt": "2027-01-10T20:30:00Z",
  "updatedAt": "2027-01-11T08:00:00Z"
}
```

---

## 8. Design notes

- **Idempotent consumption:** a slot becomes `COMPLETED` once; duplicate `SubmitReview` commands are rejected with `REVIEW_ALREADY_SUBMITTED` (I-REV-2 / I-REV-4 of `Review`).
- **No-show exclusion:** `NO_SHOW` and cancelled bookings never open a host→guest slot, protecting the guest from retaliatory ratings (US-REV-02).
- **Double-blind reviews** are a future option (H4); the current model publishes immediately and `ReviewStatus` could gain `PENDING_REVEAL` later without changing this aggregate's slot rules.
