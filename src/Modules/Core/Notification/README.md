# Notification Module

Owns `Notification` (docs/architecture.md: "Notification owns notification" — every other module requests delivery, none write to this module's tables).

## Implemented

- **Notification** aggregate: Create → dispatch attempt → `Sent` / `Failed` (retry, up to `MaxAttempts = 3`) / `DeadLettered`. Channels: Email, SMS, Push, Teams, Slack, Webhook.
- **Cross-module request contract**: `ERP.BuildingBlocks.Application.Notifications.NotificationRequested` — any module publishes this shared MediatR notification; only `NotificationRequestedHandler` in this module subscribes and turns it into a persisted, dispatched `Notification` (mirrors the Audit module's `AuditEntryRequested` pattern — docs/standards/module-boundary-standard.md: cross-module communication only through Events).
- **Direct API**: `POST /api/v1/core/notifications` for callers that already know they need Notification specifically (vs. publishing the generic event).
- **Retry sweep**: `RetryFailedNotificationsCommand` re-attempts every notification still `Pending` with `Attempts < MaxAttempts`; exposed at `POST /api/v1/core/notifications/retry` for manual triggering today.
- **Dispatch is real for Webhook** (`WebhookChannelSender` does an actual `HttpClient` POST); Email/SMS/Push/Teams/Slack use `LoggingChannelSender`, which logs at Information level and reports success — this exercises the full pipeline end-to-end without requiring real provider credentials in this Phase 1 pass.

## Known deviations / deferred items

- **No scheduled background job calls the retry sweep automatically.** docs/standards/performance-standard.md requires notifications to be processed asynchronously via "Background Service"; the command exists and is unit-tested, but nothing polls for retryable notifications on a timer yet. Wire an `IHostedService`/RabbitMQ consumer once the Host's background-job infrastructure exists, and swap the manual `POST /retry` endpoint's real caller from "an admin" to "the scheduler."
- **Real channel providers not integrated.** Email/SMS/Push/Teams/Slack are logging placeholders — swap in SendGrid/Twilio/Teams webhook/Slack webhook behind the existing `IChannelSender` interface without touching Application or Domain.
- Not yet implemented: Frontend admin pages (notification log viewer, template management), Dashboard, Reports, notification docs/templates/localization (mentioned in docs/standards/code-generation-workflow.md Phase 15 but out of scope here — `Subject`/`Body` are passed as already-rendered plain strings).

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references. `IChannelSender` keeps every real delivery mechanism out of Application/Domain — swapping a provider never touches business logic.
- Database: `notification` schema, indexes on `Status` and `TenantId` (the retry sweep's query shape). Soft delete via query filter; RowVersion nullable at the DB level for the cross-provider reason documented in the Identity module.
- Security: every endpoint requires `[Authorize(Policy = "Notification.*")]`.
- Testing: 6 + 2 = 8 tests — Domain lifecycle (Pending → Sent / Failed-with-retry / DeadLettered) + SQLite-backed repository round-trip and retryable-query filtering. All pass.
- Migration: `InitialCreate` generated (Notification table under the `notification` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.

## A build quirk worth knowing

Every file in this module whose namespace is nested under `ERP.Modules.Notification.*` and references the bare type name `Notification` hits `CS0118: 'Notification' is a namespace but is used like a type` — the module's own root namespace segment shadows its own aggregate's name. Fixed throughout via a `using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;` alias (a plain `using X = ...;` alias without `global::` does **not** resolve this — it must be fully qualified from the global namespace). If you add new files here that reference the `Notification` type directly, use the same alias.
