namespace ERP.BuildingBlocks.Api.Responses;

/// <summary>Standard error envelope (standards/api-standard.md). Never includes stack traces.</summary>
public sealed class ApiErrorResponse
{
    public bool Success { get; init; } = false;

    public required string ErrorCode { get; init; }

    public required string Message { get; init; }

    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    public required string TraceId { get; init; }
}
