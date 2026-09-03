using System.Net.Http.Json;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Sales.Infrastructure.ExternalServices;

/// <summary>
/// Starts an approval instance by calling the Workflow module's own public REST API
/// (`POST /api/v1/core/workflow`) - see IWorkflowService for the rationale. The WorkflowDefinitionId
/// for a given `documentType` is read from configuration key `Workflow:Definitions:{documentType}`,
/// set once an administrator has created the matching WorkflowDefinition through the Workflow module's
/// own management API (workflows are configured data, never hardcoded - CLAUDE.md's Workflow Rules).
/// </summary>
public sealed class HttpWorkflowService(HttpClient httpClient, IConfiguration configuration, ILogger<HttpWorkflowService> logger) : IWorkflowService
{
    private sealed record StartWorkflowInstanceRequest(Guid WorkflowDefinitionId, string TargetModule, string TargetEntityId);

    private sealed record WorkflowInstanceEnvelope(bool Success, Guid? Data);

    private sealed record ApproveWorkflowInstanceRequest(string? Comment);

    private sealed record RejectWorkflowInstanceRequest(string Reason);

    public async Task<Guid> StartApprovalAsync(string documentType, string targetModule, string targetEntityId, CancellationToken cancellationToken = default)
    {
        var definitionIdSetting = configuration[$"Workflow:Definitions:{documentType}"];
        if (!Guid.TryParse(definitionIdSetting, out var workflowDefinitionId))
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_CONFIGURED",
                $"No WorkflowDefinitionId is configured for document type '{documentType}' (expected configuration key 'Workflow:Definitions:{documentType}').");
        }

        var response = await httpClient.PostAsJsonAsync(
            "/api/v1/core/workflow",
            new StartWorkflowInstanceRequest(workflowDefinitionId, targetModule, targetEntityId),
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<WorkflowInstanceEnvelope>(cancellationToken);
        return envelope?.Data ?? throw new DomainException("WORKFLOW_START_FAILED", "The Workflow module did not return a WorkflowInstance id.");
    }

    public async Task ApproveAsync(Guid workflowInstanceId, string? comment, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.PatchAsJsonAsync(
                $"/api/v1/core/workflow/{workflowInstanceId}/approve", new ApproveWorkflowInstanceRequest(comment), cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogWarning(ex, "Failed to synchronize WorkflowInstance {WorkflowInstanceId} as Approved - the Sales-owned approval is unaffected.", workflowInstanceId);
        }
    }

    public async Task RejectAsync(Guid workflowInstanceId, string reason, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.PatchAsJsonAsync(
                $"/api/v1/core/workflow/{workflowInstanceId}/reject", new RejectWorkflowInstanceRequest(reason), cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogWarning(ex, "Failed to synchronize WorkflowInstance {WorkflowInstanceId} as Rejected - the Sales-owned approval is unaffected.", workflowInstanceId);
        }
    }
}
