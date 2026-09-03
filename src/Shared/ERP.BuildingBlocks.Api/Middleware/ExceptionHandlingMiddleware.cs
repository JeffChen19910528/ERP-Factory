using System.Net;
using System.Text.Json;
using ERP.BuildingBlocks.Api.Responses;
using ERP.SharedKernel.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using FluentValidationException = FluentValidation.ValidationException;

namespace ERP.BuildingBlocks.Api.Middleware;

/// <summary>
/// Translates exceptions into the standard ApiErrorResponse envelope with correct HTTP status codes.
/// Never exposes stack traces (security-standard.md / api-standard.md).
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            await HandleAsync(context, exception);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;

        var (statusCode, errorCode, message, details) = Map(exception);

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception. TraceId={TraceId}", traceId);
        }
        else
        {
            logger.LogWarning(exception, "Request failed. TraceId={TraceId} ErrorCode={ErrorCode}", traceId, errorCode);
        }

        var response = new ApiErrorResponse
        {
            ErrorCode = errorCode,
            Message = message,
            Details = details,
            TraceId = traceId
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, SerializerOptions));
    }

    private static (HttpStatusCode StatusCode, string ErrorCode, string Message, IReadOnlyDictionary<string, string[]>? Details) Map(
        Exception exception) => exception switch
    {
        EntityNotFoundException notFound => (HttpStatusCode.NotFound, notFound.ErrorCode, notFound.Message, null),
        ConcurrencyConflictException conflict => (HttpStatusCode.Conflict, conflict.ErrorCode, conflict.Message, null),
        FluentValidationException validation => (
            HttpStatusCode.UnprocessableEntity,
            "VALIDATION_FAILED",
            "One or more validation errors occurred.",
            validation.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
        DomainException domain => (HttpStatusCode.BadRequest, domain.ErrorCode, domain.Message, null),
        UnauthorizedAccessException => (HttpStatusCode.Forbidden, "FORBIDDEN", "You do not have permission to perform this action.", null),
        _ => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.", null)
    };
}
