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
