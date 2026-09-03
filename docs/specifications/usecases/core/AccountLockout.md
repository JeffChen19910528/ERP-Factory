# Account Lockout (Brute-Force Throttling)

## Business Goal

Close the last small, self-contained gap in Phase 3.4's Security Hardening checklist before any real-money
Finance feature (General Ledger's Journal Posting, and later Voucher/AR/AP) is built: today `LoginCommandHandler`
has no failed-attempt counting at all, so a stolen or guessed password can be brute-forced with unlimited
attempts. The prior Security Hardening sprint's rate limiter mitigates *volume* (requests per minute) but
does not stop a patient, low-and-slow attacker; account lockout closes that gap per-account. MFA and OIDC
external IdP federation remain separate, larger, still-not-started sprints - not built here.

## Actors

- **Any user attempting to log in** - subject to lockout after repeated failed attempts.
- **Identity module** (`LoginCommandHandler`) - the only place lockout state is read or mutated.

## Preconditions

- Rate Limiting/CORS/Security Headers and Argon2id password hashing (the two prior Security Hardening
  sprints) are complete.

## Business Rules

1. **`User` gains two new fields, independent of `Status`**: `FailedLoginAttempts` (int, default 0) and
   `LockedUntil` (`DateTimeOffset?`, default null). This is a **deliberately separate mechanism from the
   existing admin-invoked `Lock`/`Unlock` commands** (which operate on `Status = Locked`, permanent until an
   admin explicitly reverses it) - auto-lockout is temporary and self-expiring by time, never requires an
   admin action, and never changes `Status`. Conflating the two would make an admin's permanent `Lock`
   auto-expire, or make a temporary auto-lockout require admin intervention - both wrong.
2. **On a failed password verification**, `User.RecordFailedLoginAttempt(maxAttempts, lockoutDuration)`
   increments `FailedLoginAttempts`. If the new count reaches `maxAttempts` (configuration-driven, default
   5), `LockedUntil` is set to `UtcNow + lockoutDuration` (configuration-driven, default 15 minutes) and
   `FailedLoginAttempts` resets to 0 (a fresh counting window begins once the lockout itself expires) -
   raises `UserAutoLocked`. Below the threshold, only `UserLoginAttemptFailed` is raised (audit-visible, not
   an error state by itself).
3. **On a successful login**, `RecordLogin()` also resets `FailedLoginAttempts` to 0 and `LockedUntil` to
   null - a legitimate login always clears any prior failed-attempt history, never accumulating across
   unrelated login sessions.
4. **`LoginCommandHandler` checks lockout before verifying the password**, not after -
   `user.IsLockedOut()` (`LockedUntil.HasValue && LockedUntil.Value > UtcNow`) short-circuits to
   `ACCOUNT_TEMPORARILY_LOCKED` without ever calling `passwordHasher.Verify`, avoiding wasted Argon2id work
   (deliberately expensive) against an account that cannot succeed anyway regardless of the password
   supplied.
5. **A failed attempt is persisted even though the request ultimately throws** - `LoginCommandHandler` must
   call `unitOfWork.SaveChangesAsync` on the failure path (recording the incremented
   `FailedLoginAttempts`/`LockedUntil`) before throwing `INVALID_CREDENTIALS`, otherwise every failed attempt
   would be silently lost and lockout could never trigger.
6. **User enumeration is not made worse.** A request against a username that does not exist at all still
   throws the exact same `INVALID_CREDENTIALS` it always has (this sprint adds no new behavior for
   nonexistent usernames - there is no `User` aggregate to record an attempt against). A request against a
   real, temporarily-locked username throws a distinct `ACCOUNT_TEMPORARILY_LOCKED` - already an accepted,
   common trade-off (OWASP's user-enumeration concern is about revealing whether a *username* exists, not
   about the lockout state of an attempt against one a caller already targeted specifically).
7. **Both thresholds are configuration-driven** (`Identity:AccountLockout:MaxFailedAttempts`/
   `LockoutDurationMinutes`), mirroring the exact `RateLimitingOptions`/`Argon2idOptions` binding pattern the
   two prior Security Hardening sprints established - never hardcoded.
8. **No new permission, no new admin command.** Auto-lockout self-expires by time; the existing admin
   `LockUserCommand`/`UnlockUserCommand` (permanent, `Status`-based) remain completely untouched and are a
   deliberately separate mechanism (Business Rule 1) - an admin who wants to immediately end a user's session
   entirely already has `Lock`, and a locked-out legitimate user's own lockout expires on its own after
   `LockoutDurationMinutes`.

## Constraints

- Does not touch `AuthController`'s rate limiting, CORS, security headers, or JWT issuance - additive to
  `LoginCommandHandler`/`User` only.
- Does not touch `Lock`/`Unlock`/`UserStatus` - Business Rule 1's separation is structural, not just
  documentation.
- Requires a real EF Core migration this time (two new nullable/defaulted columns on `User`) - unlike the two
  prior sprints' schema-neutral tracking-only fixes.

## Required Data

`User` gains `FailedLoginAttempts` (int, not null, default 0) and `LockedUntil` (datetimeoffset, nullable).

## Acceptance Criteria

- Given a user with 4 prior failed attempts (threshold 5), when a 5th wrong password is submitted, then
  `LockedUntil` is set `LockoutDurationMinutes` in the future, `FailedLoginAttempts` resets to 0, and
  `ACCOUNT_TEMPORARILY_LOCKED` is thrown (not `INVALID_CREDENTIALS`).
- Given a user with `LockedUntil` in the future, when any login is attempted (even with the correct
  password), then `ACCOUNT_TEMPORARILY_LOCKED` is thrown and `passwordHasher.Verify` is never called.
- Given a user with `LockedUntil` in the past, when a login is attempted with the correct password, then it
  succeeds and both `FailedLoginAttempts`/`LockedUntil` are reset.
- Given a user with 2 prior failed attempts, when a login succeeds, then `FailedLoginAttempts` resets to 0.
- Given a nonexistent username, when login is attempted, then `INVALID_CREDENTIALS` is thrown (unchanged
  behavior, no new enumeration signal).

## Unit Test

- `UserTests`: `RecordFailedLoginAttempt` increments below threshold, locks and resets counter at threshold;
  `IsLockedOut` true/false around the `LockedUntil` boundary; `RecordLogin` clears both fields.

## Integration Test

- `LoginCommandHandlerTests`/`LoginLockoutIntegrationTests`: full failed-attempt-to-lockout sequence against a
  real `IdentityDbContext`; locked account rejects even a correct password without calling `Verify`; lockout
  naturally expires and a subsequent correct login succeeds and clears state.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Domain

`User.RecordFailedLoginAttempt(int maxAttempts, TimeSpan lockoutDuration)`, `User.IsLockedOut()`, both pure
(no I/O) - thresholds are passed in as primitives by the Application layer (which reads them from
`IOptions<AccountLockoutOptions>`), mirroring how `CreateAccountCommandHandler` loads a parent's
`AccountGroup` and passes it into `Account.Create` as a primitive rather than the Domain touching a
repository directly.

## New events

`UserLoginAttemptFailed(UserId, FailedLoginAttempts)`, `UserAutoLocked(UserId, LockedUntil)` -
`Events/UserEvents.cs`, same style as `UserLoggedIn`/`UserPasswordRehashed`.

## Configuration

`AccountLockoutOptions` (`Identity:AccountLockout` section: `MaxFailedAttempts` default 5,
`LockoutDurationMinutes` default 15) - bound in `Identity.Infrastructure`'s `DependencyInjection.cs`, mirrors
`RateLimitingOptions`/`Argon2idOptions` exactly.

## Migration

A real schema migration (two new columns on `identity.User`) - the first genuine DDL change across all three
Security Hardening sprints.
