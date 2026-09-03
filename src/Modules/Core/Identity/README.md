# Identity Module

Owns `Tenant` and `User` (docs/specifications/core/User.md) plus authentication (login/refresh) per docs/standards/security-standard.md.

## Implemented

- **Tenant**: Create/Suspend/Activate lifecycle. No dedicated specification file exists yet (flagged as a spec gap in the Phase 1 plan) — modeled at the minimum shape `docs/specifications/core/Company.md` and `User.md` require as a hard dependency (Id, Code, Name, Status). Revisit once a formal Tenant specification is authored.
- **User**: full aggregate per spec — UserCompany/UserRole/UserSession child entities, Email value object, status lifecycle (PendingActivation → Active → Locked/Disabled → Archived), commands: Create, ChangePassword, Lock, Unlock, Disable, Enable, AssignRole, RemoveRole, AssignCompany, RemoveCompany, Delete (soft, self-delete forbidden). Queries: GetById, Search (paged/sorted/keyword).
- **Authentication**: Login issues a 15-minute JWT + 7-day refresh token (docs/standards/security-standard.md); RefreshToken rotates the session (old one revoked, new one issued). Passwords hashed with Argon2id (`Infrastructure/Security/Argon2idPasswordHasher.cs`), parameters configuration-driven via `Identity:Argon2id` (`Argon2idOptions`) - defaults to OWASP's second recommended configuration: memory 65536 KB (64 MiB), 3 iterations, 4 lanes. Every hash is a self-describing string (`$argon2id$m=...,t=...,p=...$salt$hash`) embedding the parameters it was created with, so parameter changes never invalidate existing hashes.
- **Permission resolution**: `IUserPermissionResolver` calls the Permission module's own public REST endpoint (`GET /api/v1/core/permissions/resolve`) rather than reading its database directly, per docs/standards/module-boundary-standard.md. Implemented as an HTTP client so splitting Permission into its own service later needs no code change here.

## Password hashing migration (Phase 3.4 — Security Hardening)

The Phase 1 bootstrap shipped PBKDF2-HMACSHA256 as a documented, pre-planned deviation (no vetted
Argon2id/BCrypt implementation in the BCL at the time). Phase 3.4 closed that deviation:

- **Live algorithm**: Argon2id via `Argon2idPasswordHasher`, registered as `IPasswordHasher` in `Infrastructure/DependencyInjection.cs`. `Pbkdf2PasswordHasher` remains in the codebase but is no longer registered in DI directly — `Argon2idPasswordHasher` composes it internally, purely to keep verifying hashes still stored in the legacy format.
- **Backward compatibility, no forced reset**: `Argon2idPasswordHasher.Verify` recognizes both formats — `$argon2id$...` (current) and the legacy `{iterations}.{salt}.{hash}` PBKDF2 encoding (dispatched to `Pbkdf2PasswordHasher`). Every existing user can log in with their current password on their very next attempt; nothing is invalidated and no password reset is required.
- **Transparent rehash-on-login**: after a successful `LoginCommandHandler` login, `IPasswordHasher.NeedsRehash(user.PasswordHash)` is checked. It returns `true` for any legacy PBKDF2 hash, or for an Argon2id hash whose embedded parameters no longer match the configured `Argon2idOptions` (so a future parameter bump also migrates transparently, not just the one-time PBKDF2 → Argon2id switch). When `true`, the plaintext password just authenticated with is re-hashed and persisted via `User.RehashPassword` in the same transaction as the login — a narrow domain method distinct from `ChangePassword`: it does not touch `LastPasswordChangedAt` and raises `UserPasswordRehashed` (not `UserPasswordChanged`), so an automatic format upgrade is never confused in the audit trail with the user actually changing their credentials.

## Account lockout / brute-force throttling (Phase 3.4 — Security Hardening)

The third and final Security Hardening sprint before General Ledger (Phase 7's first real-money Finance
feature) is allowed to proceed. Closes the last named gap: repeated wrong-password attempts had no
per-account throttling at all (the prior sprint's rate limiter only mitigates request *volume*, not a
patient low-and-slow attacker targeting one account). MFA and OIDC external IdP federation remain
separate, larger, still-not-started sprints — not built here.

- **Structurally separate from the admin-invoked `Lock`/`Unlock`**: `User` gains two new fields —
  `FailedLoginAttempts` (int) and `LockedUntil` (`DateTimeOffset?`) — completely independent of `Status`.
  Admin `Lock`/`Unlock` is permanent, `Status`-based (`UserStatus.Locked`), and only ever reversed by an
  explicit admin `Unlock`. Auto-lockout is temporary and self-expiring by time (`LockedUntil` elapses on
  its own); it never touches `Status`, requires no admin action, and is not reversible early. Conflating
  the two would make an admin's permanent lock auto-expire, or make a temporary auto-lockout require
  admin intervention — both wrong. No new permission, no new admin command was added.
- **`User.RecordFailedLoginAttempt(maxAttempts, lockoutDuration)`**: pure domain logic invoked by
  `LoginCommandHandler` on every failed password verification. Increments `FailedLoginAttempts`; at
  `maxAttempts` it sets `LockedUntil = UtcNow + lockoutDuration`, resets `FailedLoginAttempts` to 0 (a
  fresh counting window begins once the lockout expires), and raises `UserAutoLocked`. Below the
  threshold it raises `UserLoginAttemptFailed` (audit-visible, not itself an error state).
  `User.IsLockedOut()` (`LockedUntil.HasValue && LockedUntil.Value > UtcNow`) is checked by
  `LoginCommandHandler` **before** password verification, so a locked-out account never reaches
  `passwordHasher.Verify` — no wasted Argon2id work against an account that cannot succeed regardless of
  the password supplied. `User.RecordLogin()` (a successful login) also resets both fields.
- **Failed attempts are persisted even on the throwing path**: `LoginCommandHandler` calls
  `userRepository.Update(user)` + `unitOfWork.SaveChangesAsync` before throwing `INVALID_CREDENTIALS`,
  otherwise every failed attempt would be silently lost and lockout could never trigger. A nonexistent
  username still throws the exact same `INVALID_CREDENTIALS` with no new behavior — there is no aggregate
  to record an attempt against, so no new user-enumeration signal is introduced. A locked account throws
  the distinct `ACCOUNT_TEMPORARILY_LOCKED`.
- **Configuration**: `Identity:AccountLockout` (`AccountLockoutOptions` — `MaxFailedAttempts` default 5,
  `LockoutDurationMinutes` default 15), bound the same way `RateLimitingOptions`/`Argon2idOptions` bind
  their own sections. Lives in `ERP.Modules.Identity.Application.Contracts` (not `Infrastructure`, unlike
  `Argon2idOptions`) because `LoginCommandHandler` itself is the consumer — Application must never
  reference Infrastructure; `Infrastructure/DependencyInjection.cs` still owns the actual
  `services.Configure<AccountLockoutOptions>` binding.
- **Migration**: `AddAccountLockout` — adds `FailedLoginAttempts` (`int`, not null, default 0) and
  `LockedUntil` (`datetimeoffset`, nullable) to `identity.User`. The first genuine DDL change across all
  three Security Hardening sprints (the prior two were schema-neutral).

## Known deviations / deferred items

- **Not yet implemented**: `ResetPassword` (forgot-password flow, needs Notification module wired first), `GetUserProfile`/`GetUserDashboard`/`GetUserSession` queries, MFA (docs/standards/security-standard.md lists it as required — deferred, needs its own spec for TOTP/Email/SMS OTP providers), Frontend pages, Dashboard widgets, Excel/CSV import-export, Reports. These are explicitly out of scope for this pass and tracked, not silently dropped.
- **.NET target**: net10.0, not net9.0 as docs/product/PRODUCT.md states — approved exception (no .NET 9 runtime on this machine).

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references (verified via project references); Application depends only on Domain + shared BuildingBlocks.Application; cross-module reads go through HTTP, never direct repository/DbContext access.
- Database: `identity` schema, Guid PKs, audit columns (CreatedAt/By, UpdatedAt/By, DeletedAt/By), soft delete via global query filter, unique indexes on Tenant.Code, User(TenantId, UserName), User.Email. RowVersion left nullable at the DB level (see TenantConfiguration comment) so non-SQL-Server test providers don't reject inserts — SQL Server still auto-populates it on every write.
- Security: JWT access token 15 min / refresh 7 days; refresh tokens stored only as SHA-256 hashes; permission-based `[Authorize(Policy = "Module.Resource.Action")]` on every endpoint except `/auth/login` and `/auth/refresh`; passwords hashed with Argon2id, configuration-driven parameters, transparent rehash-on-login migration from the legacy PBKDF2 format (see "Password hashing migration" above).
- Testing: unit tests (Domain business rules + Application handlers with Moq) + integration tests (SQLite-backed repository round-trip, uniqueness check, soft-delete query filter, Argon2id/legacy-PBKDF2 hasher coverage, end-to-end rehash-on-login). All pass. Coverage not yet measured with a coverage tool — recommend running `dotnet test --collect:"XPlat Code Coverage"` before Phase 1 sign-off to confirm the 90%/100% targets in docs/standards/testing-standard.md.
- Migration: `InitialCreate` generated and reviewed (Tenant, User, UserCompany, UserRole, UserSession tables under the `identity` schema); `AddAccountLockout` (Phase 3.4) adds `FailedLoginAttempts`/`LockedUntil` to `User`.
- No TODO/FIXME/stub left in source; deferred items are listed above, not hidden.
