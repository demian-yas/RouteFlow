using Microsoft.AspNetCore.Diagnostics;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using RouteFlow.Domain;

namespace RouteFlow.API.Errors;

internal sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            TimeoutException => (504, "Routing or geocoding service timed out."),
            InvalidDataException ex when ex.Message.StartsWith("Invalid or unreachable OSRM", StringComparison.Ordinal) =>
                (502, "OSRM returned an invalid or unreachable road segment."),
            HttpRequestException or InvalidDataException => (502, "Routing or geocoding service returned an unusable response."),
            _ when exception.GetBaseException() is PostgresException { SqlState: "40001" or "40P01" } =>
                (409, "Concurrent modification. Refresh and retry."),
            ArgumentException => (400, "Invalid request."),
            KeyNotFoundException => (404, "Resource not found."),
            BusinessConflictException conflict => (409, conflict.Message),
            DbUpdateException { InnerException: PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, TableName: "users", ConstraintName: "EmailIndex" or "UserNameIndex" } }
                => (409, "A user with this email already exists."),
            DbUpdateConcurrencyException => (409, "The resource was changed concurrently."),
            _ => (500, "An unexpected error occurred.")
        };
        if (status == 500)
            _logger.LogError(exception, "Unhandled error while processing {Method} {Path}", context.Request.Method, context.Request.Path);

        await Results.Problem(statusCode: status, title: title).ExecuteAsync(context);
        return true;
    }
}
