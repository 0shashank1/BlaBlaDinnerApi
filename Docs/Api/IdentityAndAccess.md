# Identity & access endpoints

> **Status: refresh/logout IMPLEMENTED; host-role grant DESIGNED.** Refresh and logout are live at `POST /auth/refresh` and `POST /auth/logout` (no `/api/v1` prefix) and are documented in full in [Authentication](./Authentication.md). The design-path anchors below are retained for link stability; the domain model uses `/api/v1`, while live routes follow the project's no-prefix convention.

Domain context:

- `Src/BlaBlaDinner.Domain/IdentityAndAccess/UserAccountAggregate/UserAccount.cs` implements `authenticate`, `startSession`, `rotateSession`, `revokeSession`, `revokeAllSessions`, `grantHostRole`, `suspend`, and `reinstate`.
- Error codes come from `Src/BlaBlaDinner.Domain/Common/Errors/Errors.BoundedContexts.cs` (`Errors.IdentityAndAccess`).
- `POST /auth/register` and `POST /auth/login` now issue an access token, a signed opaque refresh token, and both expiries; see [Authentication](./Authentication.md).

<a id="post-apiv1authrefresh"></a>

## `POST /auth/refresh` (`/api/v1/auth/refresh` in the design model)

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

`refreshToken`, `expiresAt`, and `refreshTokenExpiresAt` are part of the live `AuthenticationResponse`.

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

## `POST /auth/logout` (`/api/v1/auth/logout` in the design model)

Revokes a session. Maps to `RevokeSession`.

### Authorization

- Role: `user`; the session must belong to the authenticated account.

### Request

```json
{
  "refreshToken": "<refresh token of the session to revoke>"
}
```

The bearer token supplies the user id and the refresh token embeds the session id. An optional `{ "all": true }` flag maps to `revokeAllSessions`.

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
