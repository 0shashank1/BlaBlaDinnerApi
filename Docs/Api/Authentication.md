# Authentication endpoints

Controller: `Src/BlaBlaDinner.Api/Controllers/AuthenticationController.cs`
Contracts: `Src/BlaBlaDinner.Contracts/Authentication/`

Both endpoints are anonymous (`[AllowAnonymous]` overrides the `[Authorize]` inherited from `ApiController`). Both return **200 OK** with the same `AuthenticationResponse` shape. There is no refresh-token endpoint, session id, or token-expiry field in the response.

## Shared response: `AuthenticationResponse`

Mapped from `AuthenticationResult` by `AuthenticationMappingConfig`.

| Field | Type | Source | Notes |
|---|---|---|---|
| `id` | `Guid` (JSON string) | `User.Id.Value` | New UUID v7 |
| `email` | `string` | `User.Email.Value` | Normalized (trimmed/lower-cased) |
| `roles` | `string[]` | each role's `Name` | Registration always yields `["GUEST"]` |
| `token` | `string` | JWT issued by `JwtTokenGenerator` | Send as `Authorization: Bearer <token>` |

```json
{
  "id": "019b4c2e-...",
  "email": "ada@example.com",
  "roles": ["GUEST"],
  "token": "eyJhbGciOiJIUzI1NiIs..."
}
```

---

## `POST /auth/register`

Creates a `UserAccount` with status `ACTIVE` and role `GUEST`, hashes the password with Argon2id, persists the account, then returns a signed JWT.

### Request

`RegisterRequest` (`RegisterRequest.cs:3-8`), JSON body:

| Field | Type | Required | Validation |
|---|---|---|---|
| `firstName` | `string` | yes | `NotEmpty()` (FluentValidation) |
| `lastName` | `string` | yes | `NotEmpty()` (FluentValidation) |
| `email` | `string` | yes | `NotEmpty()`; then domain `EmailAddress.Create` |
| `password` | `string` | yes | `NotEmpty()`; then hashed by `IPasswordHasher` |

No DataAnnotations are present; missing/null JSON values are caught by MVC's implicit-required validation. There is no email-format check beyond the domain value object, and no password-strength or length requirement.

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "password": "correct horse battery staple"
}
```

### Responses

| Status | Meaning | Response shape |
|---|---|---|
| 200 | Account created | `AuthenticationResponse` |
| 400 | Validation failure | `ValidationProblemDetails` with `errors` |
| 409 | Email already registered | ProblemDetails with `errorCodes: ["IAM.DuplicateEmail"]` |
| 500 | Unhandled exception | ProblemDetails from `/error` |

### Errors

| Condition | Code | Status | Where `errors` key |
|---|---|---|---|
| Missing/empty `firstName`, `lastName`, `email`, or `password` | FluentValidation property name | 400 | `FirstName`, `LastName`, `Email`, `Password` |
| Email empty/invalid (domain) | `IAM.Required` / `IAM.Invalid` | 400 | `IAM.Required` / `IAM.Invalid` |
| Email already in use | `IAM.DuplicateEmail` | 409 | n/a — `errorCodes` extension |
| Password hash empty (defensive) | `IAM.Required` | 400 | `IAM.Required` |

Example conflict (409):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Email is already in use.",
  "status": 409,
  "traceId": "00-9c1f...-01",
  "errorCodes": ["IAM.DuplicateEmail"]
}
```

Example validation failure (400):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": ["'Email' must not be empty."]
  },
  "traceId": "00-9c1f...-01"
}
```

### Notes

- Email normalization happens before the duplicate check, so `Ada@Example.com` and `ada@example.com` collide.
- The response JWT carries `sub`, `email`, `jti`, and role claims; configured `JwtSettings` controls issuer, audience, secret, and expiry.
- A 201/`Location` header is not returned.

---

## `POST /auth/login`

Looks up the account, verifies the password hash, records failures/lockout through `UserAccount.Authenticate`, saves changes, and returns a fresh JWT.

### Request

`LoginRequest` (`LoginRequest.cs:3-6`), JSON body:

| Field | Type | Required | Validation |
|---|---|---|---|
| `email` | `string` | yes | `NotEmpty()`; then domain `EmailAddress.Create` |
| `password` | `string` | yes | `NotEmpty()` |

```json
{
  "email": "ada@example.com",
  "password": "correct horse battery staple"
}
```

### Responses

| Status | Meaning | Response shape |
|---|---|---|
| 200 | Authenticated | `AuthenticationResponse` |
| 400 | Validation failure or invalid credentials | `ValidationProblemDetails` with `errors` |
| 409 | Account suspended or locked | ProblemDetails with `errorCodes` |
| 500 | Unhandled exception | ProblemDetails from `/error` |

### Errors

| Condition | Code | Status | Where |
|---|---|---|---|
| Missing/empty `email` or `password` | FluentValidation property name | 400 | `errors` key `Email` / `Password` |
| Malformed email, unknown account, or wrong password | `Auth.InvalidCredentials` | **400** | `errors` key `Auth.InvalidCredentials`, message `Invalid credentials.` |
| Account suspended | `IAM.Suspended` | 409 | `errorCodes: ["IAM.Suspended"]` |
| Account locked after repeated failures | `IAM.AccountLocked` | 409 | `errorCodes: ["IAM.AccountLocked"]` |

> `Auth.InvalidCredentials` is defined as `Error.Validation`, so a bad login returns **400**, not 401. A 401 is only produced by the authorization middleware when a protected route is called without a valid bearer token.

Bad-credentials example (400):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Auth.InvalidCredentials": ["Invalid credentials."]
  },
  "traceId": "00-9c1f...-01"
}
```

### Notes

- A failed password attempt still increments the account's failure counter and can lock it; the response remains the same `Auth.InvalidCredentials` 400 until the lock is reached, after which it becomes `IAM.AccountLocked` 409.
- The returned token has no refresh token, session identifier, or explicit expiry field.
- See [Error handling](./ErrorHandling.md) for the ProblemDetails factory behavior and `traceId`.
