# UserAccount Aggregate

| | |
|---|---|
| **Bounded context** | Identity & Access (IAM) — *Generic* subdomain |
| **Aggregate root** | `UserAccount` (`userId`, UUID v7) |
| **Child entity** | `Session` (`sessionId`) |
| **Optimistic concurrency** | `version` (integer, starts at 1) |
| **Source** | `blabladinner-domain-model.md` §6.3, §7.2 |

---

## 1. Purpose

`UserAccount` is the **authentication and authorization identity** of a person. A single account may hold several roles — `GUEST`, `HOST`, `ADMIN` — so a host is not a second account. It owns credentials, role membership, login security state and refresh sessions. Public identity and reputation live in separate `HostProfile` / `GuestProfile` aggregates in the Profiles context.

---

## 2. Structure

```csharp
class UserAccount                       // aggregate root
{
    UserId        UserId;
    EmailAddress  Email;
    PasswordHash  PasswordHash;
    Role[]        Roles;
    AccountStatus Status;
    LoginSecurity Security;
    Session[]     Sessions;             // entity collection
    int           Version;

    // factory / behaviours
    static UserAccount Register(...);
    void Authenticate(...);             // raises UserLoggedIn | LoginFailed | UserLockedOut
    void GrantHostRole(actorId);        // raises HostRoleGranted
    void ChangePassword(current, next); // raises PasswordChanged
    void StartSession(...);             // raises SessionStarted
    void RotateSession(...);            // raises SessionRotated
    void RevokeSession(...);            // raises SessionRevoked
    void RevokeAllSessions();
    void Suspend(reason);               // raises UserSuspended
    void Reinstate();                   // raises UserReinstated
}

class Session                           // local entity, not an aggregate root
{
    SessionId SessionId;
    string    RefreshTokenHash;
    string    Device;
    Instant   IssuedAt;
    Instant   ExpiresAt;
    Instant?  RevokedAt;
}
```

| Element | Details |
|---|---|
| **Root** | `UserAccount` (`userId`) |
| **Entities** | `Session` (`sessionId`, `refreshTokenHash`, `device`, `issuedAt`, `expiresAt`, `revokedAt?`) |
| **Value objects** | `EmailAddress`, `PasswordHash`, `Role` {`GUEST`,`HOST`,`ADMIN`}, `AccountStatus` {`ACTIVE`,`SUSPENDED`}, `LoginSecurity` (`failedLoginAttempts`, `lockedUntil?`, `passwordChangedAt`) |
| **Behaviours** | `register`, `authenticate`, `grantHostRole`, `changePassword`, `startSession`, `rotateSession`, `revokeSession`, `revokeAllSessions`, `suspend`, `reinstate` |

### Value object rules

| Value object | Rule |
|---|---|
| `EmailAddress` | Case-insensitive unique across the platform (domain service + database index on `lower(email)`); used for login only, never published publicly. |
| `PasswordHash` | Password ≥ 8 chars, at least one letter and one digit; stored with **Argon2id**. No e-mail verification or e-mail password reset (out of scope). |
| `Role` | Non-empty set; normal users always include `GUEST`; `HOST` is added by `GrantHostRole`; `ADMIN` is platform operator. |
| `AccountStatus` | `ACTIVE` or `SUSPENDED`; suspension revokes sessions and triggers cancellation policies in Dinner/Booking. |
| `LoginSecurity` | `failedLoginAttempts` and optional `lockedUntil`; `passwordChangedAt` used for token/session invalidation. |
| `Session` | Refresh token stored as a hash, rotated on use; `expiresAt = issuedAt + 7 d`; access tokens are short-lived (15 min). |

---

## 3. Invariants

- **I-IAM-1:** E-mail is unique, case-insensitive (domain service + unique index).
- **I-IAM-2:** `roles` is non-empty and contains `GUEST` for normal users.
- **I-IAM-3:** A `SUSPENDED` account cannot authenticate or start sessions.
- **I-IAM-4:** After 5 consecutive failures the account is locked for 15 minutes.
- **I-IAM-5:** At most 10 active sessions; the oldest is revoked first.
- **I-IAM-6:** A rotated refresh token cannot be reused; reuse revokes the whole session family.

---

## 4. Commands → events

| Command | Event(s) |
|---|---|
| `RegisterUser` | `UserRegistered` |
| `LoginUser` | `UserLoggedIn` \| `LoginFailed` \| `UserLockedOut` |
| `GrantHostRole` | `HostRoleGranted` |
| `ChangePassword` | `PasswordChanged` |
| `RefreshSession` | `SessionRotated` (refresh token reused → `SessionRevoked` for the family) |
| `RevokeSession` / `RevokeSessionEverywhere` | `SessionRevoked` |
| `SuspendUser` | `UserSuspended` |
| `ReinstateUser` | `UserReinstated` |

### Event payloads (key fields)

| Event | Payload |
|---|---|
| `UserRegistered` | `userId`, `email`, `roles` → consumed by Profiles to create `GuestProfile` (P01) |
| `UserLoggedIn` | `userId`, `sessionId` |
| `LoginFailed` / `UserLockedOut` | `userId`, `attempts`, `lockedUntil` |
| `HostRoleGranted` | `userId` → consumed by Profiles to create `HostProfile` (P02) |
| `PasswordChanged` | `userId` |
| `SessionRevoked` | `userId`, `sessionId` |
| `UserSuspended` / `UserReinstated` | `userId`, `reason` → consumed by Dinner and Booking (P19) |

---

## 5. User stories served

| Story | Use case | Acceptance notes |
|---|---|---|
| US-IDN-01 · Register | `RegisterUser` | Unused e-mail → `ACTIVE` account with `GUEST` role and a Guest profile; duplicate → `409 EMAIL_ALREADY_REGISTERED`; Argon2id hash; no e-mail verification. |
| US-IDN-02 · Login | `LoginUser` | Access token 15 min + refresh token 7 d with roles; 5 failures → lock 15 min; suspended accounts blocked. |
| US-IDN-03 · Refresh and logout | `RefreshSession`, `RevokeSession` | Tokens rotate on use; reuse revokes the session family; logout revokes current session, "logout everywhere" revokes all. |
| US-IDN-04 · Become a host | `GrantHostRole` | Adds `HOST` role, creates `UNVERIFIED` Host profile; one account may be both roles. |
| US-IDN-05 · Change password | `ChangePassword` | Requires current password; revokes all other sessions. |
| US-ADM-01 · Suspend / reinstate | `SuspendUser`, `ReinstateUser` | Suspension revokes sessions and cancels the user's future hosted dinners / guest bookings. |

---

## 6. Ports

| Port | Purpose |
|---|---|
| `UserAccountRepository` | `nextId()`, `findById`, `findByEmail`, `existsByEmail`, `save(account, expectedVersion)` |
| `PasswordHasher` | Argon2id hashing and verification |
| `TokenService` | JWT access tokens + opaque rotating refresh tokens |
| `Clock` | Deterministic time for lockout/session expiry |
| `IdGenerator` | UUID v7 generation |

---

## 7. JSON document

```json
{
  "userId": "7f3c1a52-6d0e-4b8a-9a11-2c5d8e41b001",
  "version": 4,
  "email": "asha.rao@example.com",
  "passwordHash": "$argon2id$v=19$m=65536,t=3,p=4$c29tZXNhbHQ$Zm9vYmFyaGFzaA",
  "roles": ["GUEST", "HOST"],
  "status": "ACTIVE",
  "security": {
    "failedLoginAttempts": 0,
    "lockedUntil": null,
    "passwordChangedAt": "2026-12-01T09:00:00Z"
  },
  "sessions": [
    {
      "sessionId": "0193a1c2-0000-7000-8000-00000000d001",
      "refreshTokenHash": "sha256:9f2b6c1e7a4d8f03b5c61e2a9d7f4b8c0e1a3d5f7b9c2e4a6d8f0b1c3e5a7d9f",
      "device": "Pixel 8 / Android 15",
      "issuedAt": "2026-12-16T08:00:00Z",
      "expiresAt": "2026-12-23T08:00:00Z",
      "revokedAt": null
    }
  ],
  "createdAt": "2026-12-01T09:00:00Z",
  "updatedAt": "2026-12-16T08:00:00Z"
}
```

---

## 8. Database tables

The aggregate maps to one root table plus an owned session table. `Version` is the optimistic-lock token used by `save(account, expectedVersion)`; domain events are appended to the shared outbox by the application layer and are **not** columns of these tables.

### `UserAccounts`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; UUID v7 from `UserId.CreateUnique()`, never database-generated |
| `Email` | `varchar(200)` | Required; `EmailAddress.Value`, normalized to lower case |
| `PasswordHash` | `varchar(500)` | Required; Argon2id hash string |
| `Status` | `varchar(20)` | `AccountStatus.Name` — `ACTIVE` / `SUSPENDED` |
| `Roles` | `text[]` | Array of `Role.Name` — `GUEST`, `HOST`, `ADMIN` (I-IAM-2) |
| `FailedLoginAttempts` | `integer` | `LoginSecurity`; required |
| `LockedUntil` | `timestamptz` | Nullable; I-IAM-4 lockout deadline |
| `PasswordChangedAt` | `timestamptz` | Nullable; token/session invalidation basis |
| `Version` | `integer` | Required; concurrency token, starts at 1 |
| `CreatedAtUtc` | `timestamptz` | Required |
| `UpdatedAtUtc` | `timestamptz` | Required |

**Indexes / constraints**
- PK on `Id`.
- `UX_UserAccounts_Email` — UNIQUE on `Email`. Because `EmailAddress.Create` lowercases the value, this index enforces case-insensitive uniqueness (I-IAM-1).

### `UserAccountSessions`

| Column | Type | Constraints / notes |
|---|---|---|
| `Id` | `uuid` | PK; `SessionId`, never database-generated |
| `UserAccountId` | `uuid` | Required shadow FK → `UserAccounts.Id`, `ON DELETE CASCADE` |
| `RefreshTokenHash` | `varchar(200)` | Required; hash of the opaque rotating refresh token |
| `Device` | `varchar(200)` | Required; free-text device description |
| `IssuedAtUtc` | `timestamptz` | Required |
| `ExpiresAtUtc` | `timestamptz` | Required; `IssuedAtUtc + 7 days` |
| `RevokedAtUtc` | `timestamptz` | Nullable; set by logout, rotation or suspension |

**Indexes / constraints**
- PK on `Id`; index on `UserAccountId`.
- The 10-active-session cap (I-IAM-5) is a domain invariant enforced by `StartSession`, not a database constraint.

> Derived fields (not stored): `LoginSecurity.IsLocked`, `Session.IsActive`.

---

## 9. Design notes

- **Sessions are entities, not aggregates**: they are always loaded and saved with the account, and the session cap (I-IAM-5) spans the whole collection.
- **Identity vs Profile**: e-mail, password and roles never leave IAM; display name, bio and ratings live in the Profiles context. Cross-context references are by `userId` only.
- **Generic subdomain**: authentication is intentionally standard (OIDC/JWT style). Custom business rules are kept in the core contexts.
- **Deferred concerns**: password reset by e-mail is not provided (H6); e-mail verification is out of scope (H7). Both are future additions via new events/ports, not changes to this model.
