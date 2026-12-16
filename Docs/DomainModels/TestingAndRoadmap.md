# Testing Strategy, Roadmap & Hot Spots

> Source: `blabladinner-domain-model.md` §12 and §13.

---

## 1. Testing pyramid

| Level | What | Examples |
|---|---|---|
| **Domain unit tests** (fast, no mocks) | Aggregate invariants, state machines, value objects | `Dinner.reserveSeats` never exceeds capacity (also **property-based**); bill math/rounding; `Menu.activate` guard; cancellation `late` flag |
| **Application tests** | Use cases with in-memory fakes of ports | `RequestBooking` → `PRICE_CHANGED`; review window closed |
| **Contract tests** | Event JSON schemas (producer/consumer), OpenAPI | `dinner.published.v1` schema compatibility |
| **Integration tests** | Repositories, outbox/inbox, geo query against real PostgreSQL/PostGIS (containers) | `SearchDinners` within radius ordering |
| **Concurrency test** | 100 parallel `RequestBooking` for a dinner with 8 slots | Exactly 8 slots reserved, no oversell |
| **Architecture tests** | Enforce dependency rule and module boundaries | Domain package has no framework imports |
| **E2E** | Critical journeys | Host publishes → guest quotes → books → dinner completes → both review |

### Invariant test checklist (by aggregate)

| Aggregate | Key tests |
|---|---|
| [UserAccount](./Aggregates.UserAccount.md) | Unique case-insensitive e-mail; lockout after 5 failures; suspended account cannot log in; session cap and refresh-token reuse revokes family |
| [HostProfile](./Aggregates.HostProfile.md) / [GuestProfile](./Aggregates.GuestProfile.md) | One profile per user; verification only by Admin; reliability counters non-negative and idempotent per `bookingId` |
| [Menu](./Aggregates.Menu.md) | Ownership; title/section/item limits; case-insensitive uniqueness; `ACTIVE` guard; contiguous `displayOrder`; `ARCHIVED` immutability; version increments |
| [Dinner](./Aggregates.Dinner.md) | `reservedSlots ≤ totalSlots` under concurrency; one allocation per `bookingId`/`guestId`; publish guard (`≥ 12h`); `PRICE_CHANGED` on version mismatch; frozen schedule/venue once bookings exist; terminal states |
| [Booking](./Aggregates.Booking.md) | Slot range; attendee count and primary attendee; bill immutability and totals; one active booking per (guest, dinner); state machine; `late` flag from snapshotted policy; actor restrictions |
| [ReviewOpportunity](./Aggregates.ReviewOpportunity.md) | Slots only from completed bookings; one consumption per slot, by its reviewer, within the window |
| [Review](./Aggregates.Review.md) | One review per (`bookingId`, `subject.type`); score/criteria validity; author ≠ subject owner; one reply by subject owner; 48 h edit window; hidden reviews excluded from ratings |
| [RatingSummary](./Aggregates.RatingSummary.md) | `count = Σ distribution`, `sum = Σ score × distribution`; idempotent per (`reviewId`, `reviewVersion`); rebuild from reviews |

---

## 2. Delivery roadmap

| Phase | Scope | Contexts |
|---|---|---|
| **MVP-1** | Register/login, roles, profiles, menus, create/publish dinner | IAM, Profiles, Menu, Dinner |
| **MVP-2** | Geo search, dinner details, quote, booking (instant), cancellation | Discovery, Booking |
| **MVP-3** | Approval mode, timers, completion, reviews & ratings | Booking, Reviews |
| **Hardening** | Admin moderation, rate limits, observability, load tests | all |
| **Future** | In-app notifications, e-mail/SMS, payments & payouts, chat, wait-list, recurring dinners, host verification workflow, add-ons per item | new contexts |

---

## 3. Hot spots / open questions

| # | Hot spot | Risk | Proposed default |
|---|---|---|---|
| H1 | Food-safety / licensing rules for home-hosted dining | Legal / compliance | Verify local regulations before launch; add a host acknowledgement step and optional document verification (`HostVerified`). |
| H2 | Schedule/venue change after bookings exist | Guest impact | Disallow; host must cancel and recreate (I-DIN-7). |
| H3 | Host cancels late | Trust | Record a host reliability stat; consider future penalties (not in MVP). |
| H4 | Double-blind reviews (reveal both after both submitted or window closes) | Retaliatory ratings | MVP publishes immediately; make `ReviewStatus` support `PENDING_REVEAL` later. |
| H5 | Cancellation fees with no payment service | Cannot collect | Only flag `late`; settlement offline; revisit with Payments context. |
| H6 | Password recovery without mail | Account lockout | Admin-assisted reset or phone OTP later. |
| H7 | Account without e-mail verification | Fake accounts | Rate limiting, admin tooling, optional verification later. |
| H8 | Same user as host and guest reviewing each other | Rating abuse | Rule: author ≠ subject owner (I-REV-6), plus anomaly detection later. |
| H9 | Menu rating spans many dinners | Meaning of "menu rating" | Aggregate across all dinners using that `menuId` (not per menu version). |
| H10 | Multi-currency / time-zone display | UX correctness | One currency per dinner; client renders in dinner time zone. |
| H11 | Allergen liability | Safety | Mandatory allergen declaration per item; guest allergies shown to host on confirmed bookings. |
| H12 | Seat hold during approval | Blocks inventory | Hold with timeout (default 24 h, capped at 6 h before start). |

---

## 4. Non-functional requirements

| ID | Requirement |
|---|---|
| NFR-01 | Search p95 < 300 ms for radius ≤ 50 km on 1M published dinners (geo-indexed read model). |
| NFR-02 | Seat reservation is strongly consistent (no oversell) under concurrent requests. |
| NFR-03 | All state-changing endpoints support idempotency keys. |
| NFR-04 | Exact venue address and personal data are access-controlled (see [Architecture §6](./Architecture.md#6-security-and-privacy)). |
| NFR-05 | Domain events are delivered **at-least-once**; consumers are idempotent. |
| NFR-06 | Every aggregate change is auditable via its event stream/outbox. |
