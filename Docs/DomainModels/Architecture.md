# Architecture & Cross-Cutting Design

> Source: `blabladinner-domain-model.md` §6.7, §6.11, §9, §10 and §11.
> Aggregate internals are documented in the individual [aggregate documents](./Overview.md#4-aggregate-catalogue).

---

## 1. Clean Architecture

### 1.1 Layers and the dependency rule

Source-code dependencies point **inward only**. Inner layers know nothing about outer layers (no framework, DB, HTTP or messaging types in Domain/Application).

```mermaid
flowchart TB
  subgraph FW["4 · Frameworks and Drivers"]
    WEB["HTTP framework"]
    DB["PostgreSQL + PostGIS"]
    BUS["Outbox relay / Event bus"]
    SCH["Scheduler"]
  end
  subgraph IA["3 · Interface Adapters"]
    CTRL["Controllers, request/response DTOs, mappers"]
    REPOI["Repository and query implementations"]
    EVC["Event consumers and publishers"]
  end
  subgraph APP["2 · Application (Use Cases)"]
    UC["Command and Query handlers"]
    PORT["Ports: repositories, Clock, IdGenerator, TokenService, PasswordHasher, EventPublisher, UnitOfWork"]
  end
  subgraph DOM["1 · Domain"]
    AGG["Aggregates, Entities, Value Objects"]
    DSV["Domain services and policies"]
    DEV["Domain events"]
  end

  WEB --> CTRL
  SCH --> EVC
  CTRL --> UC
  EVC --> UC
  UC --> AGG
  UC --> DSV
  UC --> PORT
  REPOI -. implements .-> PORT
  DB --> REPOI
  BUS --> EVC
  AGG --> DEV
```

### 1.2 Layer responsibilities

| Layer | Contains | May depend on | Must NOT contain |
|---|---|---|---|
| **Domain** | Aggregates, entities, value objects, domain events, domain services/policies, specifications | Shared kernel only | I/O, ORM annotations, framework code, DTOs, use-case handlers, API/contracts types |
| **Application** | Use-case handlers (commands/queries), application services, DTOs where needed, **ports** (repository/query/service interfaces), transaction + authorization + idempotency behaviours | Domain | SQL, HTTP framework concerns, EF Core, concrete infrastructure implementations |
| **Interface adapters / API** | REST controllers, request/response mapping, presenters, request validation at boundary, auth wiring, error mapping | Application, Contracts, Domain (for mapping/domain errors) | Business rules, persistence implementations |
| **Contracts** | API request/response DTOs and boundary models | None (or minimal serialization-only dependencies) | Business rules, handlers, persistence, framework behavior |
| **Infrastructure / frameworks & drivers** | Web framework setup, ORM/DB driver, repository/query implementations, auth/token/password implementations, message broker, scheduler, DI composition | Application, Domain | Business rules, controllers/use-case logic, Contracts-owned API models as source of truth |

**Rule of thumb:** API/Application/Contracts logic stays in their own projects. Domain and Infrastructure must not absorb API/Application/Contracts responsibilities. Infrastructure implements Application ports and technical details only.

### 1.3 Module layout (target modular monolith)

```
blabladinner/
├── src/
│   ├── shared-kernel/                  # Money, GeoPoint, Address, Rate, ids, AggregateRoot, DomainEvent, Result, Clock
│   ├── platform/                       # outbox, inbox, event-bus, scheduler, logging, tracing, problem+json
│   ├── modules/
│   │   ├── identity/
│   │   │   ├── domain/                 # UserAccount, Session, EmailAddress, events, domain policies
│   │   │   ├── application/            # commands/ queries/ handlers/ ports/ dto/
│   │   │   ├── infrastructure/         # persistence/, security/ (Argon2id, JWT), messaging/ (implements application ports)
│   │   │   └── presentation/           # http/ controllers, schemas, mappers
│   │   ├── profiles/                   # HostProfile, GuestProfile
│   │   ├── menu/                       # Menu, MenuSection, MenuItem, MenuSnapshotFactory
│   │   ├── dinner/                     # Dinner, SeatAllocation, Venue, Pricing, policies
│   │   ├── discovery/                  # read models only: projections/, queries/, geo index adapter
│   │   ├── booking/                    # Booking, Attendee, Bill, PricingService, DinnerOffer replica
│   │   └── reviews/                    # ReviewOpportunity, Review, RatingSummary
│   └── bootstrap/                      # composition root: DI wiring, config, module registration
├── db/migrations/                      # one schema per module
├── contracts/
│   ├── events/                         # JSON Schemas of integration events (versioned)
│   └── openapi.yaml
└── tests/
    ├── architecture/                   # dependency-rule tests
    └── e2e/
```

Each module's `domain/` has **zero imports** from `application/`, `infrastructure/`, `presentation/`, or from other modules (except `shared-kernel`). Cross-module communication goes through published events or an application-layer facade (e.g. `MenuQueryFacade.getSnapshot(menuId, hostId)`).

### 1.3.1 Current .NET solution mapping

The current repository uses a .NET project layout that maps to the same boundaries:

| Current project | Responsibility |
|---|---|
| `Src/BlaBlaDinner.Api` | Presentation/API layer (controllers, HTTP mapping, error handling, auth endpoint exposure) |
| `Src/BlaBlaDinner.Application` | Use cases and application ports (MediatR handlers, validators, interfaces such as repositories/services) |
| `Src/BlaBlaDinner.Domain` | Domain model and domain rules only |
| `Src/BlaBlaDinner.Infrastructure` | Technical implementations of Application ports (EF Core, JWT, password hashing, time, persistence) |
| `Src/BlaBlaDinner.Contracts` | API request/response contracts |

This means repository/query/service ports are defined in `Application` (or module application layer in the target layout), implemented in `Infrastructure`, and consumed by handlers/controllers through those abstractions. Domain does not define infrastructure-facing ports.

### 1.4 Ports and adapters

| Port (application layer) | Adapter (infrastructure) |
|---|---|
| `*Repository` | SQL repositories (ORM or hand-written), optimistic locking |
| `DinnerSearchQuery` | PostGIS (`ST_DWithin`, GiST index) or Elasticsearch `geo_distance` |
| `EventPublisher` / `OutboxWriter` | Outbox table writer + relay |
| `UnitOfWork` | DB transaction wrapper |
| `Clock`, `IdGenerator` (UUID v7) | System clock, UUID lib (fakes in tests) |
| `PasswordHasher` | Argon2id |
| `TokenService` | JWT (access) + opaque rotating refresh tokens |
| `MenuSnapshotProvider` (used by Dinner module) | Calls `MenuQueryFacade` (ACL) |
| `PlatformConfigProvider` | Config table / env (fee rate, tax rate, quote TTL, review window) |
| `Geocoder` (optional) | Not required; client sends coordinates. Replaceable adapter if address lookup is added later |

### 1.5 Repository/query ports (application layer)

Repository and query interfaces are **application ports** (use-case-facing). They are implemented in Infrastructure and may use Domain types in signatures where appropriate, but the contracts are owned by Application.

| Port | Typical methods |
|---|---|
| `UserAccountRepository` | `NextId()`, `FindById(...)`, `FindByEmail(...)`, `Save(account, expectedVersion)`, `ExistsByEmail(...)` |
| `HostProfileRepository` / `GuestProfileRepository` | `FindById(...)`, `Save(...)` |
| `MenuRepository` | `NextId()`, `FindById(...)`, `FindByHost(hostId, status?)`, `Save(menu, expectedVersion)` |
| `DinnerRepository` | `NextId()`, `FindById(...)`, `Save(dinner, expectedVersion)`, `FindPublishedEndingBefore(instant)` (timers) |
| `BookingRepository` | `NextId()`, `FindById(...)`, `FindActiveByGuestAndDinner(...)`, `FindActiveByDinner(...)`, `FindPendingExpiringBefore(...)`, `Save(...)` |
| `ReviewOpportunityRepository` | `FindByBookingId(...)`, `FindOpenClosingBefore(...)`, `Save(...)` |
| `ReviewRepository` | `FindById(...)`, `ExistsByBookingAndSubject(...)`, `Save(...)` |
| `RatingSummaryRepository` | `FindBySubject(...)`, `Save(...)` |

Query-side interfaces such as `DinnerSearchQuery`, `BookingListQuery`, `ReviewListQuery` also live in the **application layer** and bypass aggregates.

**Current code note:** some repository interfaces currently exist in `Domain` (e.g. menu/booking/review/profile ports) while others exist in `Application` (e.g. `IUserRepository`, `IMenuRepository`). This is a known inconsistency to clean up; new/updated code should place use-case ports in `Application`, keep Domain free of persistence ports, and keep Infrastructure as implementation-only.

### 1.6 Use-case anatomy (command handler pipeline)

Every command passes through the same pipeline of **behaviours** (decorators): `Logging → Authorization → Validation → Idempotency → Transaction → Handler`.

```text
handle RequestBooking(cmd, actor):
    require actor.hasRole(GUEST) and cmd.actorId == actor.userId             # authorization
    offer   = dinnerOfferReadModel.get(cmd.dinnerId)                         # local replica (Booking context)
    BookingEligibilityPolicy.check(offer, actor.userId, cmd.slots)           # domain policy
    if offer.pricingVersion != cmd.quotedPricingVersion: fail PRICE_CHANGED
    bill    = PricingService.calculate(offer, cmd.slots, platformConfig.current())
    booking = Booking.request(ids.next(), offer, actor.userId, cmd.slots,
                              cmd.attendees, cmd.guestNote, bill, clock.now())   # aggregate factory
    unitOfWork.run:
        bookingRepository.save(booking)                                      # unique partial index guards duplicates
        outbox.append(booking.pullDomainEvents())                            # BookingRequested
    return BookingAccepted(booking.id, booking.status)
```

```text
on BookingRequested(e):                                   # event consumer in the Dinner module
    retry up to 3 times on VersionConflict:
        dinner = dinnerRepository.findById(e.dinnerId)
        dinner.reserveSeats(e.bookingId, e.guestId, e.slots, e.pricingVersion, clock.now())
                                                          # raises SeatsReserved or SeatsReservationRejected(reason)
        unitOfWork.run:
            dinnerRepository.save(dinner, expectedVersion = dinner.version)
            outbox.append(dinner.pullDomainEvents())
```

**Query side** (`GetBookingQuote`, `SearchDinners`, `GetDinnerDetails`, `ListMyBookings`, …) uses query handlers that read projections directly — no aggregate hydration — returning DTOs.

### 1.7 Dependency inversion examples

```text
application/  IDinnerRepository (port)          ◀── implemented by ── infrastructure/persistence/SqlDinnerRepository
application/  Clock, IdGenerator (ports)        ◀── implemented by ── infrastructure/system/SystemClock, UuidV7Generator
application/  DinnerSearchQuery (port)          ◀── implemented by ── infrastructure/search/PostgisDinnerSearchQuery
```

---

## 2. Discovery context (read side only)

**No aggregates.** It owns projections built from events (see [Event Storming §7](./EventStorming.md#7-read-models-cqrs-query-side)).

### `DinnerSearchView` (document / table)

| Field | Notes |
|---|---|
| `dinnerId`, `hostId`, `menuId` | identifiers |
| `title`, `coverPhotoUrl?`, `cuisineTags`, `dietaryTags` | filters |
| `startAt`, `endAt`, `timeZone` | date filter, sort |
| `publicArea`, `publicPoint` (`geography(Point,4326)`) | **geo index** (GiST in PostGIS, or `geo_point` in Elasticsearch) |
| `pricePerSlot` | price filter / sort |
| `totalSlots`, `availableSlots` | party-size filter |
| `bookingMode`, `status` | visibility filter |
| `dinnerRating {average,count}`, `hostRating {average,count}`, `menuRating {average,count}` | rating filter / sort |

**Query handler algorithm (`SearchDinners`)**

1. Bounding box pre-filter → `ST_DWithin(publicPoint, :point, :radiusMeters)`.
2. Filters: `status = PUBLISHED`, `startAt > now`, `bookingClosesAt > now`, `availableSlots ≥ :slots`, date range, price, tags, rating.
3. Compute `distanceMeters`; sort (default `distance ASC, startAt ASC`); keyset pagination.

---

## 3. Concurrency and consistency

| Concern | Decision |
|---|---|
| Overbooking | `Dinner` enforces I-DIN-1; save uses `UPDATE … WHERE id = :id AND version = :expected`; on conflict reload + retry (max 3). |
| Duplicate commands | `Idempotency-Key` header stored with response for 24 h; `bookingId` idempotency inside `reserveSeats`. |
| Duplicate events | Inbox table keyed by `(consumer, eventId)`. |
| Cross-aggregate flow | Process manager (saga) driven by events; compensations are idempotent commands. |
| Stale local replica (`DinnerOffer`) | Final truth is in `Dinner`; `pricingVersion` + status are re-validated in `reserveSeats`. |

---

## 4. Timers / scheduled policies

| Timer | Trigger | Action |
|---|---|---|
| Approval expiry | `approvalDeadline` reached | `ExpireBooking` → `BookingExpired` → `ReleaseSeats` |
| Dinner auto-complete | `endAt + 3 h` | `CompleteDinner` |
| Review slot expiry | `window.closesAt` | `ExpireReviewSlots` |
| Quote expiry | Not persisted | `validUntil` is informational (the booking re-prices anyway) |

Implement with a scheduler that polls repository queries (`findPendingExpiringBefore(now)`) every minute, or delayed messages if the broker supports them. Commands must be idempotent.

---

## 5. Pricing and billing

- One `PricingService` produces both **Quote** and **Bill** (single source of truth).
- Platform fee rate, tax rate and quote validity are configuration; the **rates used are snapshotted** into `bill.priceBasis`.
- Rounding: `HALF_UP` per line at minor-unit precision; `total = subtotal + platformFee + tax`.
- No payment capture: `paymentMode = PAY_ON_ARRIVAL`. If payments are added later, introduce a `Payment` context that reacts to `BookingConfirmed` / `BookingCancelled*` events; the `Bill` VO needs no change.

---

## 6. Security and privacy

| Rule | Implementation |
|---|---|
| Authentication | JWT access (15 min) + rotating refresh (7 d), Argon2id password hashing |
| Authorization | Role check **and** ownership check in the application layer (e.g. `menu.hostId == actor.userId`); domain methods also take `actorId` and reject foreign access |
| Exact address privacy | Stored in `Dinner.venue.address/location`; **never** projected to Discovery; returned by `GetBooking` / host queries only when `status = CONFIRMED` (or caller is the host) |
| PII | E-mail never exposed publicly; public DTOs contain display name, bio, photo, rating only |
| Abuse | Rate limiting on login, search and booking; account lockout; report + moderation of reviews |
| Audit | Events retained with `actor`, `correlationId` |

### Authorization matrix

| Action | Guest | Host (owner) | Admin |
|---|:--:|:--:|:--:|
| Register / login | ✔ | ✔ | ✔ |
| Create/edit menu | ✖ | ✔ | ✖ |
| Create/publish/cancel dinner | ✖ | ✔ | cancel only |
| Search / view dinner | ✔ | ✔ | ✔ |
| Quote / book | ✔ (not own dinner) | ✖ own | ✖ |
| Approve/reject/no-show | ✖ | ✔ | ✖ |
| Cancel booking | ✔ own | ✖ | ✖ |
| Review | ✔ (participant) | ✔ (participant) | ✖ |
| Reply to review | ✔ (guest reviews) | ✔ (host/dinner/menu reviews) | ✖ |
| Hide/restore review, suspend user | ✖ | ✖ | ✔ |

---

## 7. Geo search design

- Store `publicPoint` as `geography(Point, 4326)`; **GiST** index. Radius search: `ST_DWithin(publicPoint, ST_MakePoint(:lng,:lat)::geography, :meters)`.
- Distance is computed from the searcher's point to the **approximate** point (privacy-preserving); label results with `publicArea.locality`.
- Ranking: default distance → start time; optional blended score (`distance`, `rating`, `availability`) later.
- Place-name search (e.g. "Banjara Hills") is resolved **client-side or by a pluggable `Geocoder` port** to coordinates; the domain only knows `GeoPoint`.

---

## 8. Persistence sketch (PostgreSQL)

| Module schema | Tables (aggregate → rows) | Key constraints / indexes |
|---|---|---|
| `identity` | `user_account`, `session` | unique `lower(email)`; `session(user_id)` |
| `profiles` | `host_profile`, `guest_profile` | PK = user id |
| `menu` | `menu`, `menu_section`, `menu_item` (child tables, loaded together) | unique `(menu_id, lower(name))`, `(section_id, lower(name))` |
| `dinner` | `dinner`, `dinner_seat_allocation` | unique `(dinner_id, booking_id)`; check via aggregate for I-DIN-1; `version` column |
| `discovery` | `dinner_search_view` | GiST on `public_point`; btree on `start_at`, `status` |
| `booking` | `booking`, `booking_attendee`, `bill_line`, `dinner_offer` | unique partial `(guest_id, dinner_id)` where status in (`REQUESTED`,`PENDING_HOST_APPROVAL`,`CONFIRMED`); index `(status, approval_deadline)` |
| `reviews` | `review_opportunity`, `review_slot`, `review`, `review_reply`, `rating_summary` | unique `(booking_id, subject_type)` on `review`; PK `(subject_type, subject_id)` on `rating_summary` |
| `platform` | `outbox`, `inbox`, `idempotency_key`, `platform_config` | outbox index on `(published_at IS NULL, id)` |

Aggregates may alternatively be stored as **JSONB documents** (as in the aggregate documents) with extracted columns for indexing; the repository hides the choice from the domain.

---

## 9. Observability

Structured logs with `correlationId` / `causationId`; metrics (booking success rate, oversell attempts rejected, outbox lag, search latency); distributed tracing across event hops.

---

## 10. API sketch

Base path `/api/v1`. Mutating endpoints accept `Idempotency-Key`. Auth: `Authorization: Bearer <JWT>`.

| Method & Path | Use case | Role |
|---|---|---|
| `POST /auth/register` | `RegisterUser` | public |
| `POST /auth/login` | `LoginUser` | public |
| `POST /auth/refresh` · `POST /auth/logout` | `RefreshSession` · `RevokeSession` | user |
| `POST /me/roles/host` | `GrantHostRole` | guest |
| `GET/PUT /me/guest-profile` · `GET/PUT /me/host-profile` | profile queries/updates | guest / host |
| `GET /hosts/{hostId}` | `GetHostPublicProfile` | public |
| `POST /menus` · `GET /menus` · `GET /menus/{menuId}` | `CreateMenu`, `ListMyMenus`, `GetMenu` | host |
| `POST /menus/{menuId}/sections` | `AddMenuSection` | host |
| `POST /menus/{menuId}/sections/{sectionId}/items` | `AddMenuItem` | host |
| `PUT/DELETE /menus/{menuId}/sections/{sectionId}` · `…/items/{itemId}` | update/remove | host |
| `POST /menus/{menuId}/reorder` · `/activate` · `/archive` · `/clone` | `ReorderMenu`, `ActivateMenu`, `ArchiveMenu`, `CloneMenu` | host |
| `POST /dinners` | `DraftDinner` | host |
| `PUT /dinners/{id}/venue` · `/schedule` · `/capacity-price` · `/policies` | `SetDinner…` | host |
| `POST /dinners/{id}/publish` · `/close-booking` · `/reopen-booking` · `/cancel` · `/complete` | lifecycle | host |
| `GET /host/dinners` · `GET /dinners/{id}/bookings` | host queries | host |
| `GET /discovery/dinners` | `SearchDinners` | public |
| `GET /dinners/{id}` | `GetDinnerDetails` | public |
| `POST /dinners/{id}/quotes` | `GetBookingQuote` | guest |
| `POST /bookings` | `RequestBooking` | guest |
| `GET /me/bookings` · `GET /bookings/{id}` | `ListMyBookings`, `GetBooking` | guest / host |
| `POST /bookings/{id}/cancel` | `CancelBookingByGuest` | guest |
| `POST /bookings/{id}/approve` · `/reject` · `/no-show` | host decisions | host |
| `GET /me/review-opportunities` | `ListMyReviewOpportunities` | user |
| `POST /reviews` | `SubmitReview` | user |
| `PUT /reviews/{id}` · `POST /reviews/{id}/reply` · `POST /reviews/{id}/report` | edit / reply / report | user |
| `GET /ratings/{subjectType}/{subjectId}` · `GET /reviews?subjectType=&subjectId=` | `GetRatingSummary`, `ListReviews` | public |
| `POST /admin/users/{id}/suspend` · `/reinstate` · `POST /admin/reviews/{id}/hide` · `/restore` | admin | admin |
