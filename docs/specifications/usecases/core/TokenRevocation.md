# Token Revocation (Logout / Forced Session Revocation)

## Business Goal

Close the fourth Security Hardening gap: `security-standard.md`'s own Session Management section mandates
"Forced Logout: Supported" and "Token Revocation: Required," and today neither exists - there is no Logout
endpoint anywhere in this platform. A user cannot end their own session before it naturally expires or is
rotated, and there is no way to invalidate every session for a suspected-compromised account. This is a
repo-wide audit finding (2026-07-27), not a Chart of Accounts/General Ledger-driven flag like the prior three
Security Hardening sprints - Journal Posting itself already shipped under an explicit accepted-risk decision
recorded in `CHANGELOG.md`, and this sprint proceeds as ongoing platform hardening, not a re-opened gate.

## Actors

- **Any authenticated user** - may log out of their current session, or log out of every session
  (account-compromise response).
- **Identity module** (`AuthController`/`LoginCommandHandler`'s own siblings) - the only place session state
  is read or mutated.

## Preconditions

- Rate Limiting/CORS/Security Headers, Argon2id password hashing, and Account Lockout (the three prior
  Security Hardening sprints) are complete.

## Business Rules

1. **Two new commands, both authenticated (`[Authorize]`, not `[AllowAnonymous]` like `Login`/`Refresh`)** -
   `LogoutCommand` (revokes one specific session, identified by the same refresh token the caller already
   holds - mirrors `RefreshTokenCommand`'s own input shape exactly) and `LogoutAllSessionsCommand` (revokes
   every currently-active session for the calling user, using the authenticated user's own Id from JWT claims
   - no refresh token needed, since it targets all sessions, not one). Both reuse `User.RevokeSession`/a new
   `User.RevokeAllSessions()` - already-proven domain methods (`RevokeSession` already exists, used by
   `RefreshTokenCommand`'s own rotation-revokes-the-old-session step; `RevokeAllSessions` is additive,
   trivially composed from the same primitive).
2. **`LogoutCommand`** hashes the supplied refresh token (same `IAuthTokenIssuer.HashRefreshToken` already
   used by Login/Refresh - never a new hashing scheme), finds the matching active `UserSession` via the
   existing `User.FindActiveSession`, and revokes it. An already-revoked or unknown token is treated as a
   **successful no-op** (`Status 204`, not an error) - logging out of a session that no longer exists is not
   a failure from the caller's own point of view, and revealing "was this token ever valid" to an
   unauthenticated-at-that-point caller would be an unnecessary information leak (though this endpoint is
   itself authenticated, the *token being revoked* might belong to a different, now-expired session).
3. **`LogoutAllSessionsCommand`** revokes every `UserSession` for the calling user whose own `IsActive` is
   still true (not yet expired or already revoked) - the account-compromise response: "I think someone else
   has a valid refresh token for my account, invalidate everything." Does **not** invalidate the caller's own
   already-issued access token (Constraints - access tokens remain stateless, this sprint does not add
   access-token revocation/a denylist, a real, larger, separate gap documented in "Integration Points"); the
   caller's current access token remains valid for its own remaining ≤15-minute lifetime even after this
   call, but no *new* access token can be minted from any of the now-revoked refresh tokens.
4. **Both commands are `IAuditableCommand`** (`Action = "Logout"`/`"LogoutAllSessions"`) - the existing
   `AuditBehavior` pipeline captures them on success automatically, the same mechanism that already captures
   `Login`'s own success path, closing `security-standard.md`'s own "Logout... shall be logged" requirement
   for the one new action this sprint adds. **Not fixed by this sprint** (documented, not silently expanded
   into scope): `AuditBehavior` only fires on successful completion, so a failed `Login`/lockout event still
   does not reach the Audit trail - a separate, already-identified gap this sprint does not close (see
   "Integration Points").
5. **No new permission** - both commands operate only on the calling user's own session(s), gated by
   `[Authorize]` (any authenticated user), not a new Permission-module policy - logging yourself out
   requires no elevated authorization, mirroring how `ChangePassword` (an existing, unaudited-by-permission
   self-service action) already works.

## Constraints

- Does not add access-token revocation/a denylist - JWTs remain stateless, validated purely by signature and
  expiry, unchanged from today. A revoked refresh token stops future token *refreshes*; it does not
  invalidate an already-issued access token before its own natural ≤15-minute expiry.
- Does not touch `LoginCommandHandler`, `RefreshTokenCommandHandler`, Account Lockout, Argon2id, Rate
  Limiting/CORS/Security Headers, or MFA/OIDC - additive to `AuthController`/`User`/two new commands only.
- Reuses `IAuthTokenIssuer.HashRefreshToken` and `User.FindActiveSession`/`RevokeSession` completely
  unchanged - no new hashing scheme, no new session-lookup mechanism.

## Required Data

No new columns - `UserSession.RevokedAt` already exists and is exactly what both new commands set.

## Acceptance Criteria

- Given a valid, active refresh token, when Logout is called, then the matching `UserSession.RevokedAt` is
  set and a subsequent `Refresh` call with the same token fails.
- Given an already-revoked or unknown refresh token, when Logout is called, then it still returns success
  (no-op), never an error.
- Given a user with 3 active sessions, when Logout All Sessions is called, then all 3 have `RevokedAt` set,
  and every one of their refresh tokens subsequently fails to `Refresh`.
- Given Logout succeeds, then an Audit Log entry exists for `Action = "Logout"` (mirrors the existing
  successful-Login audit entry).

## Unit Test

- `UserTests`: `RevokeAllSessions` marks every active session revoked, leaves already-revoked/expired ones
  untouched (idempotent), raises one event per session actually revoked (not for no-ops).

## Integration Test

- `LogoutIntegrationTests`: full `LogoutCommand`/`LogoutAllSessionsCommand` against a real SQLite
  `IdentityDbContext` - valid token revokes and blocks a subsequent Refresh; unknown/already-revoked token
  still succeeds; Logout All revokes every session for the user, leaves other users' sessions untouched
  (cross-user isolation).

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Application

`LogoutCommand(string RefreshToken)`/`LogoutAllSessionsCommand()` (Application/Authentication/Logout/,
Application/Authentication/LogoutAllSessions/) - both `IAuditableCommand`. Handlers reuse
`IUserRepository`/`IAuthTokenIssuer`/`IUnitOfWork` exactly like `LoginCommandHandler`/
`RefreshTokenCommandHandler` already do - no new port.

## API

`POST /api/v1/core/auth/logout` (`[Authorize]`, body: `{ refreshToken }`), `POST
/api/v1/core/auth/logout-all` (`[Authorize]`, no body - targets the caller's own `UserId` from JWT claims).

## Integration Points (future sprints, not built now)

- Access-token revocation/a denylist (so a stolen access token can be invalidated before its own natural
  expiry, not just refresh tokens) remains a real, larger, separate gap - would require a stateful
  revocation-check on every request (e.g. Redis-backed), a meaningful architecture change from today's pure
  signature/expiry JWT validation, not attempted this sprint.
- `AuditBehavior` only captures successful command completions - failed `Login`/Account Lockout events still
  do not reach the Audit trail, a separate, already-identified gap (repo-wide security audit, 2026-07-27) not
  closed by this sprint.
- MFA and OIDC external IdP federation remain separate, larger, not-started sprints, per the same standing
  decision recorded across the prior three Security Hardening sprints.
