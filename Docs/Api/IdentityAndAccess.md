# Identity & access endpoints (designed)

> **Status: DESIGNED — NOT IMPLEMENTED.** These operations are specified in `blabladinner-domain-model.md` §11 / `Docs/DomainModels/Architecture.md` §10 and backed by the `UserAccount` aggregate (`blabladinner-domain-model.md` §6.3), but there is no controller, Contracts DTO, or Application handler for them. Calling these routes against the running API returns `404`.

Domain context:

- `Src/BlaBlaDinner.Domain/UserAggregate/UserAccount.cs` implements `authenticate`, `startSession`, `rotateSession`, `revokeSession`, `revokeAllSessions`, `grantHostRole`, `suspend`, and `reinstate`.
- Error codes come from `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs` (`Errors.IdentityAndAccess`).
- Live `POST /auth/register` and `POST /auth/login` are documented in [Authentication](./Authentication.md). The live login response has **no refresh token, session id, or expiry**, so the two endpoints below require a new response contract before they can be wired.

<a id="post-apiv1authrefresh"></a>

## `POST /api/v1/auth/refresh`

Rotates a refresh token and issues a new access/refresh token pair. Maps to `RefreshSession`.

### Authorization

- Role: `user`. Requires a valid access token **and** a refresh token in the body.
- The `jti`/session id in the current token should be resolved to a `Session` on the `UserAccount`.

### Request

`Idempotency-Key` header recommended (mutating design endpoint).

```json
{
  "refreshToken": "<opaque token issued with the access token>"
}
```

| Field | Type | Required | Notes |
|---|---|---|---|
| `refreshToken` | `string` | yes | Stored only as a hash (`Session.refreshTokenHash`) |

### Response: 200 OK

```json
{
  "id": "019b4c2e-...",
  "email": "ada@example.com",
  "roles": ["GUEST", "HOST"],
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "<new opaque token>",
  "expiresAt": "2026-12-17T11:00:00Z"
}
```

`refreshToken` and `expiresAt` are **new fields**; the current `AuthenticationResponse` does not contain them.

### Errors

| Condition | Code | Status | Response location |
|---|---|---|---|
| Missing/empty `refreshToken` | `IAM.Required` | 400 | `errors` key `IAM.Required` |
| Session not found on the account | `IAM.SessionNotFound` | 404 | `errorCodes: ["IAM.SessionNotFound"]` |
| Session expired/revoked, or token reused | `IAM.SessionNotActive` | 409 | `errorCodes: ["IAM.SessionNotActive"]` |
| Account suspended | `IAM.Suspended` | 409 | `errorCodes: ["IAM.Suspended"]` |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-IAM-5 caps active sessions at 10; the oldest is revoked first.
- I-IAM-6: a rotated token cannot be reused; reuse revokes the session family. A rotated-but-reused token must therefore be treated as `IAM.SessionNotActive` while also revoking sibling sessions.
- Status choices above follow the **actual** factory mapping (Conflict → 409, Validation → 400, NotFound → 404), not the design sketch's 423/422 values.

<a id="post-apiv1authlogout"></a>

## `POST /api/v1/auth/logout`

Revokes a session. Maps to `RevokeSession`.

### Authorization

- Role: `user`; the session must belong to the authenticated account.

### Request

```json
{
  "refreshToken": "<refresh token of the session to revoke>"
}
```

Alternatively the session may be taken from the access token's `jti`; the design model does not fix this choice. An optional `{ "all": true }` flag would map to `revokeAllSessions` but is not in the API sketch.

### Response: 200 OK

```json
{ "revoked": true }
```

### Errors

| Condition | Code | Status | Response location |
|---|---|---|---|
| Session not found on the account | `IAM.SessionNotFound` | 404 | `errorCodes: ["IAM.SessionNotFound"]` |
| Session already revoked | no dedicated code | 200 (idempotent) or 409 | See note below |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- `UserAccount.RevokeSession` is idempotent for an already-revoked session: it produces no `SessionRevoked` event. A 200 with `revoked: false` is the natural mapping; there is no `IAM.SessionNotActive` for this operation (that code exists for rotation).
- The access token is not invalidated by logout; clients must discard it locally.

<a id="post-apiv1meroleshost"></a>

## `POST /api/v1/me/roles/host`

Grants the `HOST` role to the authenticated `GUEST`. Maps to `GrantHostRole`, which raises `HostRoleGranted`. The user id comes from the token, not the body.

### Authorization

- Role: `guest` (authenticated user whose roles do not yet include `HOST`).

### Request

No body. `Idempotency-Key` header recommended.

### Response: 200 OK

```json
{
  "id": "019b4c2e-...",
  "email": "ada@example.com",
  "roles": ["GUEST", "HOST"],
  "token": "<token with updated role claims>"
}
```

### Errors

| Condition | Code | Status | Response location |
|---|---|---|---|
| Account missing / token has no `sub` | `IAM.Required` or middleware 401 | 400 / 401 | `errors` or middleware |
| Account suspended | `IAM.Suspended` | 409 | `errorCodes: ["IAM.Suspended"]` |
| Role already granted | no dedicated code | 200 (idempotent) | `UserAccount.GrantHostRole` does not duplicate the role |
| Unhandled exception | — | 500 | ProblemDetails from `/error` |

### Notes

- I-IAM-2: `roles` is non-empty and normal users keep `GUEST` after upgrading.
- A new token is needed because JWT role claims are immutable once issued.
- Host profile creation is a separate concern; the design model defines `HostProfile` with id = `userId` but does not expose an explicit create endpoint. The first `PUT /api/v1/me/host-profile` would naturally create it.
