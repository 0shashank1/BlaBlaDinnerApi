# Admin endpoints

> **Status: IMPLEMENTED.** All seven admin routes are live under `/api/v1` via `AdminController`, with Application handlers, validators, Contracts DTOs and domain events. They come from `blabladinner-domain-model.md` §11 and the admin behaviours of `UserAccount` (§6.3) and `Review` (§6.9).

Admin is a role, not a separate bounded context: `Role` includes `GUEST`, `HOST`, `ADMIN` (I-IAM-2 keeps `GUEST` for normal users). The controller requires `[Authorize(Roles = "ADMIN")]` and every handler re-checks the caller's persisted role through `AdminGuard`, so the commands stay protected when invoked outside HTTP. A non-admin token receives **403** (`Admin.Forbidden`).

Error codes come from `Errors.Admin`, `Errors.IdentityAndAccess` and `Errors.Review` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`. Validation → **400** with `errors`; conflict → **409** with `errorCodes`; not found → **404**; forbidden → **403**; unexpected → **500**.

<a id="post-apiv1adminusersidsuspend"></a>

## `POST /api/v1/admin/users/{id}/suspend`

`SuspendUser` → `UserSuspended`. Role: `admin`.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `id` | GUID string | User id to suspend |

### Request

```json
{ "reason": "Repeated policy violations." }
```

### Response: 200 OK

```json
{
  "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "status": "SUSPENDED"
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown user | `IAM.UserNotFound` | 404 | ProblemDetails with `title` |
| Already suspended | — (idempotent) | 200 | Unchanged status, no new event |
| Caller is not admin | `Admin.Forbidden` | 403 | `errorCodes` / ProblemDetails |
| Caller suspends self | `Admin.CannotSuspendSelf` | 409 | `errorCodes` |
| Missing or overlong reason | `Admin.Required` / validation | 400 | `errors` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-IAM-3: a suspended account cannot authenticate or start sessions. An in-flight login returns `IAM.Suspended` (409) — see [Authentication](./Authentication.md#post-authlogin).
- `Suspend` revokes every active session inside the `UserAccount` aggregate, so already-issued access and refresh tokens stop working immediately.
- Optimistic concurrency uses the account version; a concurrent moderation change returns **409**.

<a id="post-apiv1adminusersidreinstate"></a>

## `POST /api/v1/admin/users/{id}/reinstate`

Reinstates a suspended account, raising `UserReinstated`. Role: `admin`. No body.

### Response: 200 OK

```json
{
  "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "status": "ACTIVE"
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown user | `IAM.UserNotFound` | 404 | ProblemDetails with `title` |
| Account already active | — (idempotent) | 200 | Unchanged status, no new event |
| Caller is not admin | `Admin.Forbidden` | 403 | `errorCodes` / ProblemDetails |

### Notes

- `Reinstate` clears failed-login security state so the account can sign in again. It does not restore revoked sessions; the user must log in to start a new one.

<a id="post-apiv1adminusersidgrantadmin"></a>

## `POST /api/v1/admin/users/{id}/grant-admin`

Grants `ADMIN` to an existing account, raising `AdminRoleGranted` with the granting actor and an optional audit reason. Role: `admin`. Body is optional; `reason` may be omitted or `null`.

This endpoint is idempotent: granting an existing admin returns **200** with unchanged roles and no new event. Granting to a suspended account returns **409** (`IAM.Suspended`). A caller can grant themselves admin (useful for recovering a single-admin deployment), and the event records that fact.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `id` | GUID string | Existing user id to promote |

### Request

```json
{ "reason": "Joining the moderation rota." }
```

### Response: 200 OK

```json
{
  "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "roles": ["GUEST", "HOST", "ADMIN"]
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown user | `IAM.UserNotFound` | 404 | ProblemDetails with `title` |
| Target suspended | `IAM.Suspended` | 409 | `errorCodes` |
| Caller is not admin | `Admin.Forbidden` | 403 | `errorCodes` / ProblemDetails |
| Overlong reason | validation | 400 | `errors` |

### Bootstrapping the first admin

The API is admin-only, so the first grant cannot use it. Run the one-time bootstrap tool instead (after registering the target user):

```bash
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=blabladinner;Username=postgres;Password=postgres" \
  ./scripts/bootstrap-admin.sh <existing-user-guid>
```

The script requires `CONFIRM_BOOTSTRAP=1` (set by the wrapper) and uses the same audited domain transition (`AdminRoleGranted`) as the API command. It is safe to re-run: an account that already has `ADMIN` is left unchanged. Use the API endpoint for every later grant.

<a id="post-apiv1adminhostsidverify"></a>

## `POST /api/v1/admin/hosts/{id}/verify`

Marks a host profile `VERIFIED`, raising `HostVerified` with the acting admin and an optional audit reason. Role: `admin`. Idempotent: verifying an already-`VERIFIED` host is a no-op (no event, no write).

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `id` | GUID string | Host profile id (= the host's user id) |

### Request

```json
{ "reason": "Documents checked." }
```

### Response: 200 OK

```json
{ "id": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b002", "verificationStatus": "VERIFIED" }
```

### Errors

| Condition | Code | Status |
|---|---|---|
| Unknown host profile | `Profile.NotFound` | 404 |
| Caller is not admin | `Admin.Forbidden` | 403 |
| Overlong reason | validation | 400 |

<a id="post-apiv1adminhostsidrevoke"></a>

## `POST /api/v1/admin/hosts/{id}/revoke`

Revokes a host verification badge, setting status to `REVOKED` and raising `HostVerificationRevoked`. Role: `admin`. Idempotent for both `UNVERIFIED` and `REVOKED` profiles. Re-verification after revocation is allowed.

Request, response, and error shapes match the verify endpoint above (`verificationStatus` is `REVOKED` on success).

<a id="post-apiv1adminreviewshide"></a>

## `POST /api/v1/admin/reviews/{id}/hide`

Hides a review, raising `ReviewHidden`. Role: `admin`.

### Path parameters

| Parameter | Type | Notes |
|---|---|---|
| `id` | GUID string | Review id |

### Request

```json
{ "reason": "Contains personal information." }
```

### Response: 200 OK

```json
{
  "id": "0193b000-0000-7000-8000-000000000401",
  "status": "HIDDEN"
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown review | `Review.NotFound` | 404 | ProblemDetails with `title` |
| Already hidden | — (idempotent) | 200 | Unchanged status, no projection |
| Caller is not admin | `Admin.Forbidden` | 403 | `errorCodes` / ProblemDetails |
| Missing or overlong reason | `Admin.Required` / validation | 400 | `errors` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-REV-9: hidden reviews are excluded from ratings. The `RatingSummary` subtracts the score in the same unit of work using an idempotent per-version key, so the next read of `GET /ratings/...` already reflects the change.
- The reason is trimmed and carried on `ReviewHidden` for the future outbox/audit pipeline.
- Hidden reviews cannot be edited (`Review.NotEditable`, 409) and are excluded from `GET /reviews` unless an admin requests `status=HIDDEN`. They can be restored by an admin.

<a id="post-apiv1adminreviewsrestore"></a>

## `POST /api/v1/admin/reviews/{id}/restore`

Restores a hidden review, raising `ReviewRestored`. Role: `admin`. No body.

### Response: 200 OK

```json
{
  "id": "0193b000-0000-7000-8000-000000000401",
  "status": "PUBLISHED"
}
```

### Errors

| Condition | Code | Status | Location |
|---|---|---|---|
| Unknown review | `Review.NotFound` | 404 | ProblemDetails with `title` |
| Review already published | — (idempotent) | 200 | Unchanged status, no projection |
| Caller is not admin | `Admin.Forbidden` | 403 | `errorCodes` / ProblemDetails |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- `Restore` adds the score back to the derived `RatingSummary` in the same unit of work. If the derived row is missing, it is seeded from the restored review.
- All four transitions are naturally idempotent: a repeat call returns 200 with unchanged state and does not create a second domain event.
- See [Reviews & ratings](./ReviewsAndRatings.md#post-apiv1reviewsidreport) for the user-side report flow that feeds moderation.
