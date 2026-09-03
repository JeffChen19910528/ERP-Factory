namespace ERP.BuildingBlocks.Api.Responses;

/// <summary>Standard success envelope (standards/api-standard.md).</summary>
public sealed class ApiResponse<T>
{
    public bool Success { get; init; } = true;

    public string? Message { get; init; }

    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new()
    {
        Success = true,
        Data = data,
        Message = message
    };
}
