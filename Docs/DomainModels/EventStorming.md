# Event Storming

> Source: `blabladinner-domain-model.md` §5.1–§5.8.
> Storming was performed at three levels: **Big Picture** (timeline), **Process Level** (commands, actors, policies, read models) and **Design Level** (aggregates and invariants — see the individual aggregate documents).

---

## 1. Notation

| Sticky | Meaning | Naming rule |
|---|---|---|
| 🟧 **Domain Event** | Something that happened (past tense) | `DinnerPublished` |
| 🟦 **Command** | Intent to change state (imperative) | `PublishDinner` |
| 🟨 **Actor** | Person or role issuing a command | `Host` |
| 🟫 **Aggregate** | Consistency boundary handling the command | `Dinner` |
| 🟪 **Policy** | "Whenever *event* then *command*" reaction | `WhenSeatsReserved…` |
| 🟩 **Read Model** | Data a user needs to decide | `DinnerSearchView` |
| 🟥 **Hot Spot** | Open question / risk | see [Testing & Roadmap](./TestingAndRoadmap.md) |
| 🩷 **External System** | Outside our model | `Geocoder` (optional) |

Reading guide: `🟨 actor → 🟦 command → 🟫 aggregate → 🟧 event(s) → 🟪 policy → …`

---

## 2. Big-picture timeline

```mermaid
flowchart LR
  subgraph A["A. Onboarding"]
    A1["UserRegistered"] --> A2["UserLoggedIn"] --> A3["HostRoleGranted"]
  end
  subgraph B["B. Menu authoring"]
    B1["MenuCreated"] --> B2["MenuSectionAdded"] --> B3["MenuItemAdded"] --> B4["MenuActivated"]
  end
  subgraph C["C. Dinner setup"]
    C1["DinnerDrafted"] --> C2["DinnerVenueSet"] --> C3["DinnerPublished"]
  end
  subgraph D["D. Discover and book"]
    D1["BookingRequested"] --> D2["SeatsReserved"] --> D3["BookingConfirmed"]
  end
  subgraph E["E. Dinner day"]
    E1["DinnerCompleted"] --> E2["BookingCompleted"]
  end
  subgraph F["F. Feedback"]
    F1["ReviewOpportunityOpened"] --> F2["ReviewSubmitted"] --> F3["RatingSummaryUpdated"]
  end
  A --> B --> C --> D --> E --> F

  classDef ev fill:#ffb347,stroke:#c77700,color:#000;
  class A1,A2,A3,B1,B2,B3,B4,C1,C2,C3,D1,D2,D3,E1,E2,F1,F2,F3 ev;
```

---

## 3. Process-level flows

### Flow 1 — Registration and role upgrade

```
🟨 Visitor ─▶ 🟦 RegisterUser ─▶ 🟫 UserAccount ─▶ 🟧 UserRegistered
                                                      └─🟪 WhenUserRegistered ─▶ 🟦 CreateGuestProfile ─▶ 🟫 GuestProfile ─▶ 🟧 GuestProfileCreated

🟨 User ─▶ 🟦 LoginUser ─▶ 🟫 UserAccount ─▶ 🟧 UserLoggedIn | 🟧 LoginFailed ─▶ (5x) 🟧 UserLockedOut

🟨 Guest ─▶ 🟦 GrantHostRole ─▶ 🟫 UserAccount ─▶ 🟧 HostRoleGranted
                                                      └─🟪 WhenHostRoleGranted ─▶ 🟦 CreateHostProfile ─▶ 🟫 HostProfile ─▶ 🟧 HostProfileCreated
```

### Flow 2 — Menu authoring (Menu → Section → Item)

```
🟨 Host ─▶ 🟦 CreateMenu       ─▶ 🟫 Menu ─▶ 🟧 MenuCreated
🟨 Host ─▶ 🟦 AddMenuSection   ─▶ 🟫 Menu ─▶ 🟧 MenuSectionAdded
🟨 Host ─▶ 🟦 AddMenuItem      ─▶ 🟫 Menu ─▶ 🟧 MenuItemAdded
🟨 Host ─▶ 🟦 UpdateMenuItem / RemoveMenuItem / ReorderMenu ─▶ 🟫 Menu ─▶ 🟧 MenuItemUpdated / MenuItemRemoved / MenuReordered
🟨 Host ─▶ 🟦 ActivateMenu     ─▶ 🟫 Menu ─▶ 🟧 MenuActivated        (guard: every section has ≥ 1 item)
🟨 Host ─▶ 🟦 ArchiveMenu      ─▶ 🟫 Menu ─▶ 🟧 MenuArchived
🟩 MyMenusView ◀── projection of all Menu events
```

### Flow 3 — Create and publish a dinner

```
🟨 Host ─▶ 🟦 DraftDinner(menuId) ─▶ 🟫 Dinner ─▶ 🟧 DinnerDrafted
   (application service asks Menu context for MenuSnapshot via ACL; Menu must be ACTIVE and owned by host)
🟨 Host ─▶ 🟦 SetDinnerVenue / SetSchedule / SetCapacityAndPrice / SetPolicies ─▶ 🟫 Dinner ─▶ 🟧 DinnerVenueSet, DinnerScheduleSet, DinnerCapacityAndPriceSet, DinnerPoliciesSet
🟨 Host ─▶ 🟦 PublishDinner ─▶ 🟫 Dinner ─▶ 🟧 DinnerPublished
                                              ├─🟪 WhenDinnerPublished ─▶ 🟦 IndexDinner       ─▶ 🟩 DinnerSearchView
                                              └─🟪 WhenDinnerPublished ─▶ 🟦 UpsertDinnerOffer ─▶ 🟩 DinnerOffer (Booking context replica)
```

### Flow 4 — Search and bill preview (queries, no events)

```
🟨 Guest ─▶ 🟩 DinnerSearchView   (SearchDinners: lat/lng, radius, date, slots, filters, sort)
🟨 Guest ─▶ 🟩 DinnerDetailView   (GetDinnerDetails: menu → sections → items, ratings, reviews)
🟨 Guest ─▶ 🟩 BillPreview        (GetBookingQuote: dinnerId + slots → DinnerOffer + PricingPolicy → Quote)
```

### Flow 5 — Booking (saga / process manager)

```
🟨 Guest ─▶ 🟦 RequestBooking(dinnerId, slots, quotePricingVersion)
           ─▶ 🟫 Booking ─▶ 🟧 BookingRequested   (status REQUESTED, bill snapshot stored)
                              └─🟪 WhenBookingRequested ─▶ 🟦 ReserveSeats(bookingId, guestId, slots, expectedPricingVersion)
                                                          ─▶ 🟫 Dinner ─▶ 🟧 SeatsReserved
                                                                        or 🟧 SeatsReservationRejected(reason)
🟪 WhenSeatsReserved & bookingMode = INSTANT            ─▶ 🟦 ConfirmBooking        ─▶ 🟫 Booking ─▶ 🟧 BookingConfirmed
🟪 WhenSeatsReserved & bookingMode = REQUIRES_APPROVAL  ─▶ 🟦 AwaitHostApproval     ─▶ 🟫 Booking ─▶ 🟧 BookingAwaitingApproval
🟪 WhenSeatsReservationRejected                          ─▶ 🟦 RejectBooking(reason) ─▶ 🟫 Booking ─▶ 🟧 BookingRejected
🟨 Host  ─▶ 🟦 ApproveBooking ─▶ 🟫 Booking ─▶ 🟧 BookingConfirmed
🟨 Host  ─▶ 🟦 RejectBooking  ─▶ 🟫 Booking ─▶ 🟧 BookingRejected
⏱ System ─▶ 🟦 ExpireBooking  ─▶ 🟫 Booking ─▶ 🟧 BookingExpired
🟪 WhenBookingRejected | BookingExpired | BookingCancelledByGuest | BookingCancelledByHost ─▶ 🟦 ReleaseSeats(bookingId) ─▶ 🟫 Dinner ─▶ 🟧 SeatsReleased
🟧 SeatsReserved / SeatsReleased ─▶ 🟪 ─▶ 🟦 UpdateAvailability ─▶ 🟩 DinnerSearchView, DinnerOffer
```

### Flow 6 — Cancellation

```
🟨 Guest ─▶ 🟦 CancelBookingByGuest ─▶ 🟫 Booking ─▶ 🟧 BookingCancelledByGuest(late: true|false) ─▶ 🟪 ReleaseSeats
                                                                                              └─▶ 🟪 (late) UpdateGuestReliability ─▶ 🟫 GuestProfile ─▶ 🟧 GuestReliabilityUpdated
🟨 Host  ─▶ 🟦 CancelDinner         ─▶ 🟫 Dinner  ─▶ 🟧 DinnerCancelled
                                                    ├─🟪 WhenDinnerCancelled ─▶ 🟦 CancelBookingByHost (for each active booking) ─▶ 🟧 BookingCancelledByHost
                                                    └─🟪 WhenDinnerCancelled ─▶ 🟦 RemoveFromIndex ─▶ 🟩 DinnerSearchView
```

### Flow 7 — Dinner day and completion

```
🟨 Host  ─▶ 🟦 RecordNoShow(bookingId) ─▶ 🟫 Booking ─▶ 🟧 NoShowRecorded ─▶ 🟪 UpdateGuestReliability
⏱ System (endAt + 3h) / 🟨 Host ─▶ 🟦 CompleteDinner ─▶ 🟫 Dinner ─▶ 🟧 DinnerCompleted
🟪 WhenDinnerCompleted ─▶ 🟦 CompleteBookings(dinnerId) ─▶ 🟫 Booking (each CONFIRMED) ─▶ 🟧 BookingCompleted
🟪 WhenBookingCompleted ─▶ 🟦 OpenReviewOpportunity ─▶ 🟫 ReviewOpportunity ─▶ 🟧 ReviewOpportunityOpened
```

### Flow 8 — Reviews and ratings

```
🟨 Guest ─▶ 🟦 SubmitReview(subject=DINNER|HOST|MENU) ─▶ 🟫 ReviewOpportunity.consumeSlot ─▶ 🟫 Review ─▶ 🟧 ReviewSubmitted
🟨 Host  ─▶ 🟦 SubmitReview(subject=GUEST)            ─▶ 🟫 ReviewOpportunity.consumeSlot ─▶ 🟫 Review ─▶ 🟧 ReviewSubmitted
🟪 WhenReviewSubmitted | ReviewHidden | ReviewRestored | ReviewEdited ─▶ 🟦 RecalculateRating ─▶ 🟫 RatingSummary ─▶ 🟧 RatingSummaryUpdated
🟪 WhenRatingSummaryUpdated ─▶ 🟦 RefreshSearchRating ─▶ 🟩 DinnerSearchView
                          └─▶ 🟦 RefreshProfileRating ─▶ 🟫 HostProfile / GuestProfile (denormalised)
🟨 Subject owner ─▶ 🟦 ReplyToReview ─▶ 🟫 Review ─▶ 🟧 ReviewReplied
⏱ System (window elapsed) ─▶ 🟦 ExpireReviewSlots ─▶ 🟫 ReviewOpportunity ─▶ 🟧 ReviewOpportunitySlotExpired
```

---

## 4. Booking saga — sequence

```mermaid
sequenceDiagram
  autonumber
  actor G as Guest
  participant API as API (Booking use case)
  participant B as Booking aggregate
  participant Bus as Outbox / Event Bus
  participant D as Dinner aggregate
  actor H as Host

  G->>API: POST /dinners/{id}/quotes (slots=3)
  API-->>G: Quote (bill preview, pricingVersion=2, valid 15 min)
  G->>API: POST /bookings (slots=3, pricingVersion=2, Idempotency-Key)
  API->>B: RequestBooking (recompute bill from DinnerOffer)
  B-->>Bus: BookingRequested
  Bus->>D: ReserveSeats(bookingId, 3, pricingVersion=2)
  alt seats available and price unchanged
    D-->>Bus: SeatsReserved
    alt INSTANT
      Bus->>B: ConfirmBooking
      B-->>Bus: BookingConfirmed
    else REQUIRES_APPROVAL
      Bus->>B: AwaitHostApproval
      B-->>Bus: BookingAwaitingApproval
      H->>API: approve or reject
      API->>B: ApproveBooking or RejectBooking
    end
  else full / closed / price changed
    D-->>Bus: SeatsReservationRejected(reason)
    Bus->>B: RejectBooking(reason)
    B-->>Bus: BookingRejected
  end
  API-->>G: 202 Accepted + bookingId (poll GET /bookings/{id})
```

### Compensation rules

| Failure | Compensation |
|---|---|
| Seats reserved but booking rejected / expired / cancelled | `ReleaseSeats` (idempotent by `bookingId`) |
| `ReserveSeats` rejected | Booking → `REJECTED` with reason (`SOLD_OUT`, `BOOKING_CLOSED`, `PRICE_CHANGED`, `DINNER_NOT_AVAILABLE`) |
| Duplicate `ReserveSeats` message | Dinner ignores it (an allocation for `bookingId` already exists) |

> **Optimisation:** because both aggregates live in the same modular monolith, `RequestBooking` can run the whole saga synchronously for `INSTANT` dinners and return `201 CONFIRMED` / `409 SOLD_OUT` while still using separate transactions + outbox. The contract stays event-based.

---

## 5. Lifecycle state machines

### Dinner

```mermaid
stateDiagram-v2
  [*] --> DRAFT: DinnerDrafted
  DRAFT --> PUBLISHED: DinnerPublished
  DRAFT --> CANCELLED: DinnerCancelled
  PUBLISHED --> BOOKING_CLOSED: DinnerBookingClosed
  BOOKING_CLOSED --> PUBLISHED: DinnerBookingReopened
  PUBLISHED --> CANCELLED: DinnerCancelled
  BOOKING_CLOSED --> CANCELLED: DinnerCancelled
  PUBLISHED --> COMPLETED: DinnerCompleted
  BOOKING_CLOSED --> COMPLETED: DinnerCompleted
  COMPLETED --> [*]
  CANCELLED --> [*]
```

`SOLD_OUT` is **derived** (`availableSlots == 0`), not a stored state, so releasing a seat naturally reopens availability.

### Booking

```mermaid
stateDiagram-v2
  [*] --> REQUESTED: BookingRequested
  REQUESTED --> CONFIRMED: SeatsReserved + INSTANT
  REQUESTED --> PENDING_HOST_APPROVAL: SeatsReserved + REQUIRES_APPROVAL
  REQUESTED --> REJECTED: SeatsReservationRejected
  PENDING_HOST_APPROVAL --> CONFIRMED: BookingConfirmed (host)
  PENDING_HOST_APPROVAL --> REJECTED: BookingRejected (host)
  PENDING_HOST_APPROVAL --> EXPIRED: approval timeout
  PENDING_HOST_APPROVAL --> CANCELLED_BY_GUEST: guest cancels
  CONFIRMED --> CANCELLED_BY_GUEST: guest cancels
  CONFIRMED --> CANCELLED_BY_HOST: dinner cancelled
  CONFIRMED --> NO_SHOW: NoShowRecorded
  CONFIRMED --> COMPLETED: DinnerCompleted
  COMPLETED --> [*]
  NO_SHOW --> [*]
  REJECTED --> [*]
  EXPIRED --> [*]
  CANCELLED_BY_GUEST --> [*]
  CANCELLED_BY_HOST --> [*]
```

### Review and Review Opportunity

- **Review opportunity slot**: `OPEN → COMPLETED | EXPIRED`.
- **Review**: `PUBLISHED → HIDDEN → PUBLISHED` (moderation).

---

## 6. Policies (reactive rules)

| ID | When (event) | Then (command) | Context |
|---|---|---|---|
| P01 | `UserRegistered` | `CreateGuestProfile` | Profiles |
| P02 | `HostRoleGranted` | `CreateHostProfile` | Profiles |
| P03 | `DinnerPublished`, `DinnerDetailsChanged`, `SeatsReserved`, `SeatsReleased`, `DinnerCancelled`, `DinnerCompleted` | `ProjectDinnerSearchView` | Discovery |
| P04 | same Dinner events | `UpsertDinnerOffer` | Booking |
| P05 | `BookingRequested` | `ReserveSeats` | Dinner |
| P06 | `SeatsReserved` & mode `INSTANT` | `ConfirmBooking` | Booking |
| P07 | `SeatsReserved` & mode `REQUIRES_APPROVAL` | `AwaitHostApproval` (+ schedule expiry timer) | Booking |
| P08 | `SeatsReservationRejected` | `RejectBooking` | Booking |
| P09 | `BookingRejected`, `BookingExpired`, `BookingCancelledByGuest`, `BookingCancelledByHost` | `ReleaseSeats` | Dinner |
| P10 | approval deadline reached (timer) | `ExpireBooking` | Booking |
| P11 | `DinnerCancelled` | `CancelBookingByHost` for each active booking | Booking |
| P12 | `DinnerEnded` timer (`endAt + 3h`) | `CompleteDinner` | Dinner |
| P13 | `DinnerCompleted` | `CompleteBookings` | Booking |
| P14 | `BookingCompleted` | `OpenReviewOpportunity` | Reviews |
| P15 | `ReviewSubmitted`, `ReviewEdited`, `ReviewHidden`, `ReviewRestored` | `RecalculateRating` | Reviews |
| P16 | `RatingSummaryUpdated` | `RefreshSearchRating`, `RefreshProfileRating` | Discovery, Profiles |
| P17 | review window elapsed (timer) | `ExpireReviewSlots` | Reviews |
| P18 | `BookingCancelledByGuest(late=true)`, `NoShowRecorded`, `BookingCompleted` | `UpdateGuestReliability` | Profiles |
| P19 | `UserSuspended` | cancel future dinners / bookings of that user | Dinner, Booking |

---

## 7. Read models (CQRS query side)

| Read model | Context | Built from | Used by |
|---|---|---|---|
| `DinnerSearchView` | Discovery | Dinner events + `RatingSummaryUpdated` | `SearchDinners` |
| `DinnerDetailView` | Discovery | Dinner events, Menu snapshot, ratings | `GetDinnerDetails` |
| `DinnerOffer` | Booking | Dinner events | Quote, booking validation |
| `BookingListView` | Booking | Booking events | `ListMyBookings`, `ListDinnerBookings` |
| `MyMenusView` | Menu | Menu events | `ListMyMenus` |
| `HostPublicProfileView` | Profiles | Profile + rating events | `GetHostPublicProfile` |
| `ReviewListView` | Reviews | Review events | `ListReviews` |
| `ReviewableInteractionsView` | Reviews | `ReviewOpportunity` | `ListMyReviewOpportunities` |

Read models are **not aggregates**: they can always be rebuilt from events and never enforce business invariants.

---

## 8. Domain event catalogue

All events are immutable, past tense, versioned (`.v1`), and carry `eventId`, `occurredAt`, `aggregateId`, `aggregateVersion`, `correlationId`, `causationId`, `actor`. See [Messaging Contracts](./MessagingContracts.md) for the envelope and examples.

| Context | Event | Raised by | Key payload | Main consumers |
|---|---|---|---|---|
| IAM | `UserRegistered` | UserAccount | userId, email, roles | Profiles |
| IAM | `UserLoggedIn` | UserAccount | userId, sessionId | Audit |
| IAM | `LoginFailed` / `UserLockedOut` | UserAccount | userId, attempts, lockedUntil | Audit |
| IAM | `HostRoleGranted` | UserAccount | userId | Profiles |
| IAM | `PasswordChanged` | UserAccount | userId | Audit |
| IAM | `SessionRevoked` | UserAccount | userId, sessionId | Audit |
| IAM | `UserSuspended` / `UserReinstated` | UserAccount | userId, reason | Dinner, Booking |
| Profiles | `GuestProfileCreated` / `HostProfileCreated` | Profile | userId, displayName | — |
| Profiles | `GuestProfileUpdated` / `HostProfileUpdated` | Profile | changed fields | Discovery |
| Profiles | `GuestReliabilityUpdated` | GuestProfile | completed, lateCancellations, noShows | — |
| Profiles | `HostVerified` | HostProfile | hostId, verifiedBy | Discovery |
| Menu | `MenuCreated` | Menu | menuId, hostId, title | — |
| Menu | `MenuSectionAdded` / `MenuSectionRenamed` / `MenuSectionRemoved` | Menu | menuId, sectionId | — |
| Menu | `MenuItemAdded` / `MenuItemUpdated` / `MenuItemRemoved` | Menu | menuId, sectionId, itemId | — |
| Menu | `MenuReordered` | Menu | menuId, order | — |
| Menu | `MenuActivated` / `MenuArchived` | Menu | menuId, version | — |
| Dinner | `DinnerDrafted` | Dinner | dinnerId, hostId, menuRef | — |
| Dinner | `DinnerVenueSet`, `DinnerScheduleSet`, `DinnerCapacityAndPriceSet`, `DinnerPoliciesSet` | Dinner | changed VOs | — |
| Dinner | `DinnerPublished` | Dinner | full public projection (venue public area, schedule, price, capacity, menuSnapshot, tags) | Discovery, Booking |
| Dinner | `DinnerDetailsChanged` | Dinner | changed public fields, pricingVersion | Discovery, Booking |
| Dinner | `DinnerBookingClosed` / `DinnerBookingReopened` | Dinner | dinnerId | Discovery, Booking |
| Dinner | `SeatsReserved` | Dinner | dinnerId, bookingId, slots, availableSlots, pricingVersion | Booking, Discovery |
| Dinner | `SeatsReservationRejected` | Dinner | dinnerId, bookingId, reason | Booking |
| Dinner | `SeatsReleased` | Dinner | dinnerId, bookingId, slots, availableSlots | Discovery, Booking |
| Dinner | `DinnerCancelled` | Dinner | dinnerId, reason | Booking, Discovery |
| Dinner | `DinnerCompleted` | Dinner | dinnerId, completedAt | Booking, Discovery |
| Booking | `BookingRequested` | Booking | bookingId, dinnerId, guestId, slots, bill | Dinner |
| Booking | `BookingAwaitingApproval` | Booking | bookingId, approvalDeadline | — |
| Booking | `BookingConfirmed` | Booking | bookingId, confirmedBy | Profiles (stats) |
| Booking | `BookingRejected` | Booking | bookingId, reason | Dinner |
| Booking | `BookingExpired` | Booking | bookingId | Dinner |
| Booking | `BookingCancelledByGuest` | Booking | bookingId, late | Dinner, Profiles |
| Booking | `BookingCancelledByHost` | Booking | bookingId, reason | Dinner |
| Booking | `NoShowRecorded` | Booking | bookingId, guestId | Profiles |
| Booking | `BookingCompleted` | Booking | bookingId, dinnerId, hostId, guestId, menuId | Reviews, Profiles |
| Reviews | `ReviewOpportunityOpened` | ReviewOpportunity | bookingId, slots, closesAt | — |
| Reviews | `ReviewOpportunitySlotExpired` | ReviewOpportunity | opportunityId, slotId | — |
| Reviews | `ReviewSubmitted` | Review | reviewId, subject, score, authorId | Reviews (rating) |
| Reviews | `ReviewEdited` / `ReviewReplied` / `ReviewReported` | Review | reviewId | Reviews |
| Reviews | `ReviewHidden` / `ReviewRestored` | Review | reviewId, moderatorId | Reviews (rating) |
| Reviews | `RatingSummaryUpdated` | RatingSummary | subject, count, average | Discovery, Profiles |
