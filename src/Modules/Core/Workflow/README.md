# Workflow Module

Owns `WorkflowDefinition` and `WorkflowInstance` per docs/specifications/workflows/ApprovalWorkflow.md — the standard approval engine every other module must call instead of implementing approval logic internally.

## Implemented

- **WorkflowDefinition**: Create, AddStep (unlimited approval levels, each requiring either a Role or a User approver), Disable/Enable. Unique `(TenantId, Code)`.
- **WorkflowInstance**: the runtime state machine, following exactly the valid transitions in ApprovalWorkflow.md: `Draft → Submitted → PendingApproval → {Approved | Rejected | Returned}`, `Approved → Completed`, `Rejected/Returned → Draft` (via Resubmit), `Cancelled`/`Completed` terminal. Multi-level approval: `Approve` advances `CurrentLevel` until it reaches `MaxLevel`, only then moving to `Approved`. Every transition appends an immutable `WorkflowHistoryEntry` (spec: "Workflow history is immutable" — entries are append-only, never edited or removed).
- Public read: `GetPendingApproval` backs the "My Pending Tasks" / "Approval Queue" dashboard the spec calls for.

## A bug the tests caught

`WorkflowInstance.Resubmit()` initially recorded the history entry but never actually updated the `State` field — a unit test (`Resubmit_Should_TransitionBackToDraft_When_Rejected`) failed immediately and caught it before this shipped. Fixed in `WorkflowInstance.cs`. This is a concrete example of why docs/standards/testing-standard.md requires tests before marking work done, not after.

## Known deviations / deferred items

- **Timeout/escalation background worker not implemented.** ApprovalWorkflow.md requires a "Scheduled Timeout Processor" that auto-escalates or auto-approves/rejects instances stuck past `WorkflowStepDefinition.TimeoutHours`. The data model supports it (`TimeoutHours` is stored per step) but no `IHostedService` polls for expired instances yet — needs to be added when the Host's background job infrastructure (RabbitMQ/Hangfire, per docs/standards/performance-standard.md) is wired up.
- **Delegate/Transfer/Escalate actions not implemented** — only Approve/Reject/Return/Resubmit/Cancel/Complete. The `WorkflowParticipant`/delegation concept from the spec is not modeled.
- **Notification integration deferred** until the Notification module exists in the Host composition (this session builds it next) — `WorkflowInstanceApproved`/`Rejected`/etc. domain events are raised and ready to be subscribed to once Notification is wired in.
- Consuming modules (Sales, Purchase, ...) don't exist yet in this Phase, so `StartWorkflowInstanceCommand`'s `TargetModule`/`TargetEntityId` are opaque strings today, not validated against a real business document.
- Not yet implemented: Frontend admin pages (workflow designer, approval inbox), Dashboard, Reports, Excel/CSV export of approval history.

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references; approval logic lives entirely in `WorkflowInstance`/`WorkflowDefinition` — no business module is expected to reimplement state transitions (aggregate.template.md / ApprovalWorkflow.md).
- Database: `workflow` schema, unique index on `(TenantId, Code)` for definitions and `(WorkflowDefinitionId, Level)` for steps, indexes on `(TargetModule, TargetEntityId)` and `(TenantId, State)` for instance lookups. Soft delete via query filter; RowVersion nullable at the DB level for the cross-provider reason documented in the Identity module.
- Security: every endpoint requires `[Authorize(Policy = "Workflow.*")]`.
- Testing: 19 + 4 = 23 tests — Domain state-machine coverage for every valid/invalid transition (including the bug found above) + SQLite-backed repository round-trips (owned `Steps`/`History` collections, pending-approval filtering). All pass.
- Migration: `InitialCreate` generated (WorkflowDefinition, WorkflowStepDefinition, WorkflowInstance, WorkflowHistory tables under the `workflow` schema).
- No TODO/FIXME/stub left in source; deferred items listed above, not hidden.
