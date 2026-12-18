# Authentication endpoints

Controller: `Src/BlaBlaDinner.Api/Controllers/AuthenticationController.cs`
Contracts: `Src/BlaBlaDinner.Contracts/Authentication/`

All routes are under `/api/v1/auth` (URL-segment API version `1.0`). Unversioned paths such as `/auth/login` return `404`.

| Route | Auth | Purpose |
|---|---|---|
| `POST /api/v1/auth/register` | anonymous | create account + guest profile, start a session, issue token pair |
| `POST /api/v1/auth/login` | anonymous | authenticate, start a session, issue token pair |
| `POST /api/v1/auth/refresh` | bearer token | rotate the refresh token and issue a new token pair |
| `POST /api/v1/auth/logout` | bearer token | revoke one session or all sessions |

`register` and `login` carry `[AllowAnonymous]`. `refresh` and `logout` inherit `[Authorize]` from `ApiController`: the user id comes from the JWT `sub` claim, never from the request body.

## Shared response: `AuthenticationResponse`

Mapped from `AuthenticationResult` by `AuthenticationMappingConfig`.

| Field | Type | Notes |
|---|---|---|
| `id` | `Guid` (JSON string) | user id (UUID v7) |
| `email` | `string` | normalized (trimmed/lower-cased) |
| `roles` | `string[]` | role names; registration yields `["GUEST"]` |
| `token` | `string` | short-lived HS256 JWT; send as `Authorization: Bearer <token>` |
| `refreshToken` | `string` | opaque, signed, self-describing refresh token |
| `expiresAt` | UTC `DateTime` | access-token expiry (15 minutes by default) |
| `refreshTokenExpiresAt` | UTC `DateTime` | refresh-token/session expiry (7 days) |

```json
{
  "id": "019b4c2e-...",
  "email": "ada@example.com",
  "roles": ["GUEST"],
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "eyJ2IjoxLCJ1aWQiOi...",
  "expiresAt": "2026-12-18T12:15:00Z",
  "refreshTokenExpiresAt": "2026-12-25T12:00:00Z"
}
```

The JWT carries `sub`, `email`, `jti` (the session id), and role claims. Only the SHA-256 hash of the refresh token is stored on `UserAccount.Sessions`; the token itself embeds a signed session id so reuse can be linked back to the session family.

---

<a id="post-apiv1authregister"></a>

## `POST /api/v1/auth/register`

Creates an `ACTIVE` `UserAccount` with role `GUEST`, a `GuestProfile` whose display name is `firstName + " " + lastName`, a seven-day session, and a signed token pair.

### Request

| Field | Type | Required | Validation |
|---|---|---|---|
| `firstName` | `string` | yes | `NotEmpty`, max 24 chars |
| `lastName` | `string` | yes | `NotEmpty`, max 24 chars |
| `email` | `string` | yes | `NotEmpty`, email format, then `EmailAddress.Create` |
| `password` | `string` | yes | at least 8 chars, must contain a letter and a digit |
| `device` | `string?` | no | max 200 chars; defaults to `registration` |

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "password": "password1",
  "device": "web"
}
```

### Responses

| Status | Meaning |
|---|---|
| 200 | Account, profile, and session created; token pair returned |
| 400 | Validation failure |
| 409 | Email already registered (`IAM.DuplicateEmail`) |
| 500 | Unhandled exception |

---

<a id="post-apiv1authlogin"></a>

## `POST /api/v1/auth/login`

Verifies credentials through `IPasswordHasher`, records failures/lockout via `UserAccount.Authenticate`, starts a new session, and returns a token pair.

### Request

| Field | Type | Required |
|---|---|---|
| `email` | `string` | yes |
| `password` | `string` | yes |
| `device` | `string?` | no; defaults to `login` |

### Responses

| Status | Meaning |
|---|---|
| 200 | Authenticated; token pair returned |
| 400 | Validation failure or invalid credentials |
| 409 | Account suspended or locked |
| 500 | Unhandled exception |

Unknown accounts and wrong passwords both return `Auth.InvalidCredentials` (400) to avoid account enumeration. A wrong password still increments the failure counter and can lock the account for 15 minutes after 5 failures.

---

<a id="post-apiv1authrefresh"></a>

## `POST /api/v1/auth/refresh`

Requires `Authorization: Bearer <token>` and a refresh token in the body. The access token provides the user id; the refresh token embeds the session id. Tokens rotate on every successful refresh.

### Request

```json
{ "refreshToken": "<token from register/login/refresh>" }
```

### Responses

| Status | Meaning |
|---|---|
| 200 | New `AuthenticationResponse` with rotated tokens |
| 400 | Missing refresh token |
| 401 | Missing/invalid access token or invalid/expired refresh token |
| 404 | Session not found on the account |
| 409 | Session revoked or expired; the whole session family is revoked |
| 500 | Unhandled exception |

A reused rotated token still validates cryptographically, but its session is already revoked; the handler revokes every open session on that account before returning `IAM.SessionNotActive` (409).

---

<a id="post-apiv1authlogout"></a>

## `POST /api/v1/auth/logout`

Requires `Authorization: Bearer <token>` and a refresh token in the body.

### Request

```json
{
  "refreshToken": "<token of the session to revoke>",
  "all": false
}
```

`all: true` revokes every session on the account. The access token is not invalidated by logout; clients must discard it locally.

### Response

```json
{ "revoked": true }
```

`revoked` is `false` when the requested session was already revoked and no new revocation occurred.

### Responses

| Status | Meaning |
|---|---|
| 200 | `LogoutResponse` |
| 400 | Missing refresh token |
| 401 | Missing/invalid access token or invalid/expired refresh token |
| 404 | Session not found on the account |
| 500 | Unhandled exception |

See [Error handling](./ErrorHandling.md) for ProblemDetails behavior.
