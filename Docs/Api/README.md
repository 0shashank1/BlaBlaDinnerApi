# BlaBlaDinner — complete HTTP API documentation

This is the full endpoint catalogue for BlaBlaDinner. It covers **every endpoint that exists in code** and **every endpoint that exists in the design model**, with the two classes kept clearly separate.

| Status | Meaning | Source of truth |
|---|---|---|
| **Live** | Implemented and callable on the running API | `Src/BlaBlaDinner.Api/Controllers/` |
| **Designed** | Specified in the domain model but **not implemented**; no controller/handler exists | `blabladinner-domain-model.md` §11, `Docs/DomainModels/Architecture.md` §10 |

Do not call a **Designed** endpoint expecting it to work. A designed route returns `404` today unless it happens to match an implemented route.

## Documentation set

| Document | Contents |
|---|---|
| [Overview](./README.md) | Base URL, auth, conventions, complete endpoint index |
| [Authentication](./Authentication.md) | **Live** `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout` |
| [Menus](./Menus.md) | **Live** `POST /api/v1/hosts/{hostId}/menus`; **designed** menu CRUD/lifecycle endpoints |
| [Identity & access](./IdentityAndAccess.md) | **Live** refresh/logout and host-role grant |
| [Profiles](./Profiles.md) | **Live** guest/host profile read/write and public host profile |
| [Dinners](./Dinners.md) | **Live (MVP-1 + MVP-3)** draft/venue/schedule/capacity/policies/publish/complete and host queries; close/reopen/cancel remain designed |
| [Discovery](./Discovery.md) | **Live (MVP-2)** public search and dinner detail |
| [Booking & billing](./Bookings.md) | **Live (MVP-2 + MVP-3)** quotes, booking, cancellation, host decisions |
| [Reviews & ratings](./ReviewsAndRatings.md) | **Live (MVP-3)** review opportunities, reviews, replies, reports, ratings |
| [Admin](./Admin.md) | **Live** admin-only role grants, host verification/revocation, user suspension/reinstatement, review hide/restore |
| [Error handling](./ErrorHandling.md) | `BlaBlaDinnerProblemDetailsFactory`, status mapping, `errors` vs `errorCodes`, `/error` |
| [OpenAPI (YAML)](./openapi.yaml) | Complete machine-readable OpenAPI 3.0.3 spec for live + designed endpoints |

## Base URL and paths

Launch profiles (`Src/BlaBlaDinner.Api/Properties/launchSettings.json`):

- HTTP: `http://localhost:5117`
- HTTPS: `https://localhost:7070` (HTTP requests are redirected to HTTPS by `UseHttpsRedirection`)

**All routes use URL-segment versioning:** `/api/v{version}` with the only supported version being `1.0`. Live and designed endpoints both use `/api/v1`; the difference is implementation status, not the path convention. Requests without a version (for example `/auth/login`) return `404`. Responses from versioned actions include `api-supported-versions: 1.0` (e.g. a login attempt that reaches the handler).

`Src/BlaBlaDinner.Api/HttpRequests/BlaBlaDinner.Api.http` contains ready-to-run requests for the live endpoints.

### Versioning implementation

- Package: `Asp.Versioning.Mvc` (8.1.0).
- Registration: `services.AddApiVersioning(...)` in `Src/BlaBlaDinner.Api/DependencyInjection.cs` with `UrlSegmentApiVersionReader`, `DefaultApiVersion = 1.0`, `AssumeDefaultVersionWhenUnspecified = false`, and `ReportApiVersions = true`.
- Controllers declare `[ApiVersion("1.0")]` and routes of the form `[Route("api/v{version:apiVersion}/...")]`.
- A new version is added by decorating controllers/actions with another `[ApiVersion(...)]` and supplying version-specific routes or actions; the `/api/v1` path stays stable for existing clients.

## Authentication and authorization

- `ApiController` carries `[Authorize]`. A live business endpoint needs `Authorization: Bearer <token>` unless it opts out with `[AllowAnonymous]`.
- `/api/v1/auth/register`, `/api/v1/auth/login`, and `GET /api/v1/hosts/{hostId}` opt out; refresh, logout, profile writes, `/me` reads, and menu creation require a bearer token. `/error` is internal and unversioned.
- Profile routes enforce roles with `[Authorize(Roles = "GUEST")]` / `[Authorize(Roles = "HOST")]`; the profile id always comes from the token's `sub` claim. The public host profile route is anonymous.
- Dinner authoring, host decisions and dinner completion require `[Authorize(Roles = "HOST")]` and validate dinner ownership from the token's `sub` claim.
- Admin moderation routes require `[Authorize(Roles = "ADMIN")]`; each handler also re-checks the caller's persisted role, so non-admin callers receive **403 `Admin.Forbidden`**.
- Menu creation validates the owner against the token's `sub` claim; the compatibility route's `hostId` must match it.
- JWTs are HS256 with `sub`, `email`, `jti`, and role claims. Issuer, audience, secret, and expiry come from `JwtSettings`.

## Conventions

- **Content type:** `Content-Type: application/json`; responses are JSON.
- **Success:** live endpoints all return **200 OK**, including the create endpoints. No `201`/`Location` headers. Designed endpoints keep the design model's 200/202/204 conventions where specified; these are proposals.
- **Errors:** every API-produced failure uses RFC 9457 Problem Details. Validation failures produce **400** with an `errors` dictionary; non-validation failures produce a status derived from the first error and an `errorCodes` array. See [Error handling](./ErrorHandling.md).
- **IDs:** UUIDs (v7 where generated by the application). Route GUIDs must parse; malformed values become validation errors where a handler exists.
- **Timestamps:** UTC (`DateTime` values in responses).
- **Money:** integer minor units (e.g. `120000` = ₹1,200.00) plus an ISO-4217 `currency`.
- **Request field casing:** JSON is camel-cased; property names are matched case-insensitively.
- **Mutating designed endpoints:** accept an `Idempotency-Key` header per the domain model. Live endpoints ignore it.
- **No Swagger/OpenAPI runtime:** no Swashbuckle/NSwag and no `UseSwagger`. The machine-readable contract is provided as [`openapi.yaml`](./openapi.yaml); these Markdown docs remain the human-readable reference.

## Complete endpoint index

### Implemented

| # | Method | Route | Auth | Success | Documentation |
|---|---|---|---|---|---|
| 1 | `POST` | `/api/v1/auth/register` | anonymous | 200 `AuthenticationResponse` | [Authentication](./Authentication.md#post-apiv1authregister) |
| 2 | `POST` | `/api/v1/auth/login` | anonymous | 200 `AuthenticationResponse` | [Authentication](./Authentication.md#post-apiv1authlogin) |
| 3 | `POST` | `/api/v1/auth/refresh` | bearer token | 200 `AuthenticationResponse` | [Authentication](./Authentication.md#post-apiv1authrefresh) |
| 4 | `POST` | `/api/v1/auth/logout` | bearer token | 200 `LogoutResponse` | [Authentication](./Authentication.md#post-apiv1authlogout) |
| 5 | `POST` | `/api/v1/hosts/{hostId}/menus` | bearer token | 200 `MenuResponse` | [Menus](./Menus.md#post-apiv1hostshostidmenus) |
| 6 | `POST` | `/api/v1/me/roles/host` | bearer token | 200 `AuthenticationResponse` | [Identity & access](./IdentityAndAccess.md#post-apiv1meroleshost) |
| 7 | `GET` | `/api/v1/me/guest-profile` | `GUEST` bearer token | 200 `GuestProfileResponse` | [Profiles](./Profiles.md#get-apiv1meguest-profile) |
| 8 | `PUT` | `/api/v1/me/guest-profile` | `GUEST` bearer token | 200 `GuestProfileResponse` | [Profiles](./Profiles.md#put-apiv1meguest-profile) |
| 9 | `GET` | `/api/v1/me/host-profile` | `HOST` bearer token | 200 `HostProfileResponse` | [Profiles](./Profiles.md#get-apiv1mehost-profile) |
| 10 | `PUT` | `/api/v1/me/host-profile` | `HOST` bearer token | 200 `HostProfileResponse` | [Profiles](./Profiles.md#put-apiv1mehost-profile) |
| 11 | `GET` | `/api/v1/hosts/{hostId}` | anonymous | 200 `HostProfileResponse` | [Profiles](./Profiles.md#get-apiv1hostshostid) |
| — | any | `/error` | internal, hidden | 500 ProblemDetails | [Error handling](./ErrorHandling.md#unhandled-exceptions-error) |

### Designed — not implemented

| # | Method | Designed route | Role | Use case | Documentation |
|---|---|---|---|---|---|
| 7 | `POST` | `/api/v1/menus` | host | `CreateMenu` | [Menus](./Menus.md#post-apiv1menus) |
| 8 | `GET` | `/api/v1/menus` | host | `ListMyMenus` | [Menus](./Menus.md#get-apiv1menus) |
| 9 | `GET` | `/api/v1/menus/{menuId}` | host | `GetMenu` | [Menus](./Menus.md#get-apiv1menusmenuid) |
| 10 | `POST` | `/api/v1/menus/{menuId}/sections` | host | `AddMenuSection` | [Menus](./Menus.md#post-apiv1menusmenuidsections) |
| 11 | `POST` | `/api/v1/menus/{menuId}/sections/{sectionId}/items` | host | `AddMenuItem` | [Menus](./Menus.md#post-apiv1menusmenuidsectionssectioniditems) |
| 12 | `PUT` | `/api/v1/menus/{menuId}/sections/{sectionId}` | host | update section | [Menus](./Menus.md#put-apiv1menusmenuidsectionssectionid) |
| 13 | `DELETE` | `/api/v1/menus/{menuId}/sections/{sectionId}` | host | remove section | [Menus](./Menus.md#delete-apiv1menusmenuidsectionssectionid) |
| 14 | `PUT` | `/api/v1/menus/{menuId}/sections/{sectionId}/items/{itemId}` | host | update item | [Menus](./Menus.md#put-apiv1menusmenuidsectionssectioniditemsitemid) |
| 15 | `DELETE` | `/api/v1/menus/{menuId}/sections/{sectionId}/items/{itemId}` | host | remove item | [Menus](./Menus.md#delete-apiv1menusmenuidsectionssectioniditemsitemid) |
| 16 | `POST` | `/api/v1/menus/{menuId}/reorder` | host | `ReorderMenu` | [Menus](./Menus.md#post-apiv1menusmenuidreorder) |
| 17 | `POST` | `/api/v1/menus/{menuId}/activate` | host | `ActivateMenu` | [Menus](./Menus.md#post-apiv1menusmenuidactivate) |
| 18 | `POST` | `/api/v1/menus/{menuId}/archive` | host | `ArchiveMenu` | [Menus](./Menus.md#post-apiv1menusmenuidarchive) |
| 19 | `POST` | `/api/v1/menus/{menuId}/clone` | host | `CloneMenu` | [Menus](./Menus.md#post-apiv1menusmenuidclone) |
| 20 | `POST` | `/api/v1/dinners` | host | `DraftDinner` | [Dinners](./Dinners.md#post-apiv1dinners) |
| 21 | `PUT` | `/api/v1/dinners/{id}/venue` | host | `SetDinnerVenue` | [Dinners](./Dinners.md#put-apiv1dinnersidvenue) |
| 22 | `PUT` | `/api/v1/dinners/{id}/schedule` | host | `SetDinnerSchedule` | [Dinners](./Dinners.md#put-apiv1dinnersidschedule) |
| 23 | `PUT` | `/api/v1/dinners/{id}/capacity-price` | host | `SetDinnerCapacityAndPrice` | [Dinners](./Dinners.md#put-apiv1dinnersidcapacity-price) |
| 24 | `PUT` | `/api/v1/dinners/{id}/policies` | host | `SetDinnerPolicies` | [Dinners](./Dinners.md#put-apiv1dinnersidpolicies) |
| 25 | `POST` | `/api/v1/dinners/{id}/publish` | host | `PublishDinner` | [Dinners](./Dinners.md#post-apiv1dinnersidpublish) |
| 26 | `POST` | `/api/v1/dinners/{id}/close-booking` | host | `CloseDinnerBooking` | [Dinners](./Dinners.md#post-apiv1dinnersidclose-booking) |
| 27 | `POST` | `/api/v1/dinners/{id}/reopen-booking` | host | `ReopenDinnerBooking` | [Dinners](./Dinners.md#post-apiv1dinnersidreopen-booking) |
| 28 | `POST` | `/api/v1/dinners/{id}/cancel` | host | `CancelDinner` | [Dinners](./Dinners.md#post-apiv1dinnersidcancel) |
| 29 | `POST` | `/api/v1/dinners/{id}/complete` | host | `CompleteDinner` | [Dinners](./Dinners.md#post-apiv1dinnersidcomplete) |
| 30 | `GET` | `/api/v1/host/dinners` | host | host dinner queries | [Dinners](./Dinners.md#get-apiv1hostdinners) |
| 31 | `GET` | `/api/v1/dinners/{id}/bookings` | host | bookings for a dinner | [Dinners](./Dinners.md#get-apiv1dinnersidbookings) |
| 32 | `GET` | `/api/v1/discovery/dinners` | public | `SearchDinners` | [Discovery](./Discovery.md#get-apiv1discoverydinners) |
| 33 | `GET` | `/api/v1/dinners/{id}` | public | `GetDinnerDetails` | [Discovery](./Discovery.md#get-apiv1dinnersid) |
| 34 | `POST` | `/api/v1/dinners/{id}/quotes` | guest | `GetBookingQuote` | [Booking & billing](./Bookings.md#post-apiv1dinnersidquotes) |
| 35 | `POST` | `/api/v1/bookings` | guest | `RequestBooking` | [Booking & billing](./Bookings.md#post-apiv1bookings) |
| 36 | `GET` | `/api/v1/me/bookings` | guest | `ListMyBookings` | [Booking & billing](./Bookings.md#get-apiv1mebookings) |
| 37 | `GET` | `/api/v1/bookings/{id}` | guest/host | `GetBooking` | [Booking & billing](./Bookings.md#get-apiv1bookingsid) |
| 38 | `POST` | `/api/v1/bookings/{id}/cancel` | guest | `CancelBookingByGuest` | [Booking & billing](./Bookings.md#post-apiv1bookingsidcancel) |
| 39 | `POST` | `/api/v1/bookings/{id}/approve` | host | `ApproveBooking` | [Booking & billing](./Bookings.md#post-apiv1bookingsidapprove) |
| 40 | `POST` | `/api/v1/bookings/{id}/reject` | host | `RejectBooking` | [Booking & billing](./Bookings.md#post-apiv1bookingsidreject) |
| 41 | `POST` | `/api/v1/bookings/{id}/no-show` | host | `RecordNoShow` | [Booking & billing](./Bookings.md#post-apiv1bookingsidno-show) |
| 42 | `GET` | `/api/v1/me/review-opportunities` | user | `ListMyReviewOpportunities` | [Reviews & ratings](./ReviewsAndRatings.md#get-apiv1mereview-opportunities) |
| 43 | `POST` | `/api/v1/reviews` | user | `SubmitReview` | [Reviews & ratings](./ReviewsAndRatings.md#post-apiv1reviews) |
| 44 | `PUT` | `/api/v1/reviews/{id}` | user (author) | edit review | [Reviews & ratings](./ReviewsAndRatings.md#put-apiv1reviewsid) |
| 45 | `POST` | `/api/v1/reviews/{id}/reply` | user (subject owner) | `ReviewReplied` | [Reviews & ratings](./ReviewsAndRatings.md#post-apiv1reviewsidreply) |
| 46 | `POST` | `/api/v1/reviews/{id}/report` | user | `ReviewReported` | [Reviews & ratings](./ReviewsAndRatings.md#post-apiv1reviewsidreport) |
| 47 | `GET` | `/api/v1/ratings/{subjectType}/{subjectId}` | public | `GetRatingSummary` | [Reviews & ratings](./ReviewsAndRatings.md#get-apiv1ratingssubjecttypesubjectid) |
| 48 | `GET` | `/api/v1/reviews?subjectType=&subjectId=` | public | `ListReviews` | [Reviews & ratings](./ReviewsAndRatings.md#get-apiv1reviewssubjecttypesubjectid) |
| 49 | `POST` | `/api/v1/admin/users/{id}/suspend` | admin | `SuspendUser` | [Admin](./Admin.md#post-apiv1adminusersidsuspend) |
| 50 | `POST` | `/api/v1/admin/users/{id}/reinstate` | admin | `ReinstateUser` | [Admin](./Admin.md#post-apiv1adminusersidreinstate) |
| 51 | `POST` | `/api/v1/admin/reviews/{id}/hide` | admin | hide review | [Admin](./Admin.md#post-apiv1adminreviewshide) |
| 52 | `POST` | `/api/v1/admin/reviews/{id}/restore` | admin | restore review | [Admin](./Admin.md#post-apiv1adminreviewsrestore) |
| 53 | `POST` | `/api/v1/admin/users/{id}/grant-admin` | admin | `GrantAdminRole` | [Admin](./Admin.md#post-apiv1adminusersidgrantadmin) |
| 54 | `POST` | `/api/v1/admin/hosts/{id}/verify` | admin | verify host | [Admin](./Admin.md#post-apiv1adminhostsidverify) |
| 55 | `POST` | `/api/v1/admin/hosts/{id}/revoke` | admin | revoke host verification | [Admin](./Admin.md#post-apiv1adminhostsidrevoke) |

## Quick start (live endpoints only)

**1. Register.** The account starts with role `GUEST` and status `ACTIVE`.

```bash
curl -i -X POST https://localhost:7070/api/v1/auth/register \
  -H 'Content-Type: application/json' \
  -d '{"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com","password":"correct horse battery staple"}'
```

**2. Log in to obtain a JWT.**

```bash
curl -i -X POST https://localhost:7070/api/v1/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"email":"ada@example.com","password":"correct horse battery staple"}'
```

Copy the `token` and `refreshToken` values from the 200 response.

**3. Rotate the token pair** (optional):

```bash
curl -i -X POST https://localhost:7070/api/v1/auth/refresh \
  -H 'Content-Type: application/json' \
  -H 'Authorization: Bearer <token>' \
  -d '{"refreshToken":"<refreshToken>"}'
```

Use the new `token` and `refreshToken` returned by this call. To end a session, call `POST /api/v1/auth/logout` with the same bodies and add `"all": true` to revoke every session.

**4. Create a menu for a host**, passing the JWT and a GUID `hostId`:

```bash
curl -i -X POST https://localhost:7070/api/v1/hosts/11111111-1111-4111-8111-111111111111/menus \
  -H 'Content-Type: application/json' \
  -H 'Authorization: Bearer <token>' \
  -d '{"name":"Sunday lunch","description":"Home-cooked seasonal dishes","sections":[{"name":"Mains","description":"Served family style","items":[{"name":"Pasta","description":"Tomato and basil"}]}]}'
```

**5. Handle failures by status.**

- `400` with `errors` → field/domain validation; fix the named keys.
- `409` with `errorCodes` → domain conflict (duplicate email, duplicate section name, …).
- `401`/`403` → token missing/invalid for a protected route.
- `500` with `traceId` → unexpected failure; report the trace ID.

## Implementation status / roadmap

Live today: Identity & Access (register/login/refresh/logout/host-role grant), Profiles, and menu creation. The remaining 47 operations are design-level: Dinner, Discovery, Booking & Billing, Reviews & Ratings, and Admin contexts. Delivery phases are in `blabladinner-domain-model.md` §12.2:

- **MVP-1:** roles, profiles, menus, create/publish dinner
- **MVP-2:** geo search, details, quotes, booking, cancellation
- **MVP-3:** approval mode, timers, completion, reviews & ratings
- **Hardening:** admin moderation, rate limits, observability, load tests

Adding an endpoint requires a controller action, a Contracts DTO, an Application command/query, and a mapping registration; use the existing live pages as templates. For every designed endpoint in this catalogue, error behaviour should follow the factory documented in [Error handling](./ErrorHandling.md) — not the legacy `422`/`code` sketch in `blabladinner-domain-model.md` §8.4.
