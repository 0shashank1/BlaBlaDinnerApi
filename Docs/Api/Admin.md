# Admin endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These endpoints come from `blabladinner-domain-model.md` §11 and the admin behaviours of `UserAccount` (§6.3) and `Review` (§6.9). No controller, Contracts DTO, or handler exists; calling these routes against the running API returns `404`. Routes are shown with the design sketch's `/api/v1` prefix.

Admin is a role, not a separate bounded context: `Role` includes `GUEST`, `HOST`, `ADMIN` (I-IAM-2 keeps `GUEST` for normal users). Live code has **no role-based authorization**, so these endpoints must not be considered protected until policies exist. The design model places moderation in the **Hardening** phase (§12.2).

Error codes come from `Errors.IdentityAndAccess` and `Errors.Review` in `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs`. Validation → **400** with `errors`; conflict → **409** with `errorCodes`; not found → **404**; unexpected → **500**.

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
| Unknown user | — | 404 | ProblemDetails with `title` |
| Already suspended | no dedicated code in `Errors.IdentityAndAccess` | 409 (or idempotent 200) | See note |
| Caller is not admin | no code; authorization policy | 403 | Middleware/policy |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-IAM-3: a suspended account cannot authenticate or start sessions. An in-flight login returns `IAM.Suspended` (409) — see [Authentication](./Authentication.md#post-authlogin).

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
| Unknown user | — | 404 | ProblemDetails with `title` |
| Account already active | no dedicated code | 409 (or idempotent 200) | See note |
| Caller is not admin | authorization policy | 403 | Middleware/policy |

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
| Unknown review | — | 404 | ProblemDetails with `title` |
| Already hidden | no dedicated code in `Errors.Review` | 409 (or idempotent 200) | See note |
| Caller is not admin | authorization policy | 403 | Middleware/policy |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-REV-9: hidden reviews are excluded from ratings. The `RatingSummary` subtracts the score via `reviews.rating-summary-updated.v1`; clients should expect the summary to lag briefly.
- Hidden reviews cannot be edited (`Review.NotEditable`, 409) but can be restored by an admin.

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
| Unknown review | — | 404 | ProblemDetails with `title` |
| Review already published | no dedicated code | 409 (or idempotent 200) | See note |
| Caller is not admin | authorization policy | 403 | Middleware/policy |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- The design model does not define dedicated error codes for already-applied admin transitions. Since `UserAccount.Suspend`, `Reinstate`, and `Review.Hide`/`Restore` are naturally idempotent, 200 with unchanged state is the simplest mapping; add explicit codes if strict transition guards are desired.
- See [Reviews & ratings](./ReviewsAndRatings.md#post-apiv1reviewsidreport) for the user-side report flow that feeds moderation.
