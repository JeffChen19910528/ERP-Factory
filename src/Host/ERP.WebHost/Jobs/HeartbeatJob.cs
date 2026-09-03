namespace ERP.WebHost.Jobs;

/// <summary>
/// Trivial, infra-only demonstration recurring job proving the Hangfire scheduler actually runs jobs on a
/// cadence (PROGRESS.md's Phase 3.4 called out that Workflow/Notification/Inventory already have
/// escalation/retry/expiry commands that nothing schedules). This job deliberately does not call into any
/// business module - it only proves the scheduler infrastructure itself works. Wiring the scheduler to a real
/// business command (e.g. Workflow's escalation sweep) is explicitly out of scope for this pass.
/// </summary>
public sealed class HeartbeatJob(ILogger<HeartbeatJob> logger)
{
    public Task ExecuteAsync()
    {
        logger.LogInformation(
            "Scheduler heartbeat at {HeartbeatUtc:O} - Hangfire background processing is alive.",
            DateTime.UtcNow);

        return Task.CompletedTask;
    }
}
