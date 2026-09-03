using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.SharedKernel.Exceptions;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>
/// Starts an approval instance by calling the Workflow module's own public REST API
/// (`POST /api/v1/core/workflow`) - see IWorkflowService for the rationale. The WorkflowDefinitionId for a
/// given `documentType` is read from configuration key `Workflow:Definitions:{documentType}`, set once an
/// administrator has created the matching WorkflowDefinition through the Workflow module's own management
/// API (workflows are configured data, never hardcoded - CLAUDE.md's Workflow Rules).
/// </summary>
public sealed class HttpWorkflowService(HttpClient httpClient, IConfiguration configuration) : IWorkflowService
{
    private sealed record StartWorkflowInstanceRequest(Guid WorkflowDefinitionId, string TargetModule, string TargetEntityId);

    private sealed record WorkflowInstanceEnvelope(bool Success, Guid? Data);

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
}
