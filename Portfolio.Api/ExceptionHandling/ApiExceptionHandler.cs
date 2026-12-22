using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Portfolio.Api.Configuration;
using Portfolio.Application.Common.Exceptions;
using Portfolio.Application.Common.Exceptions.Email;

namespace Portfolio.Api.ExceptionHandling;

public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IOptions<ProblemDetailsConfigurationOptions> options,
    ILogger<ApiExceptionHandler> logger
) : IExceptionHandler
{
    private sealed record ErrorInfo(int Status, string ErrorCode, string Type, string Title, string? Detail = null);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        // Client disconnected: nothing to write, nobody is listening.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
            return true;
        }

        var info = Map(exception);

        if (info.Status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled API exception. TraceId={TraceId}", context.TraceIdentifier);
        else
            logger.LogWarning(
                exception,
                "Handled API exception {ErrorCode}. TraceId={TraceId}",
                info.ErrorCode,
                context.TraceIdentifier
            );

        var type = $"{options.Value.BaseUrl.TrimEnd('/')}/{info.Type}";

        ProblemDetails problemDetails = exception is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors)
            : new ProblemDetails();

        problemDetails.Type = type;
        problemDetails.Status = info.Status;
        problemDetails.Title = info.Title;
        problemDetails.Detail = info.Detail;
        problemDetails.Instance = context.Request.Path;
        problemDetails.Extensions["errorCode"] = info.ErrorCode;
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = info.Status;

        return await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = exception,
                ProblemDetails = problemDetails,
            }
        );
    }

    private static ErrorInfo Map(Exception exception) =>
        exception switch
        {
            ValidationException e => new(
                400,
                ErrorCodes.Validation,
                "validation-error",
                "One or more validation errors occurred.",
                e.Message
            ),
            BadRequestException e => new(400, ErrorCodes.BadRequest, "bad-request", "Bad request.", e.Message),
            NotFoundException e => new(404, ErrorCodes.NotFound, "not-found", "Resource not found.", e.Message),
            ForbiddenException e => new(403, ErrorCodes.Forbidden, "forbidden", "Forbidden.", e.Message),
            UnauthorizedAccessException e => new(
                401,
                ErrorCodes.Unauthorized,
                "unauthorized",
                "Unauthorized.",
                e.Message
            ),

            // Concurrency derives from DbUpdateException, so it must come first.
            DbUpdateConcurrencyException => new(
                409,
                ErrorCodes.Conflict,
                "concurrency-conflict",
                "Concurrency conflict.",
                "The resource was modified by another request. Reload it and try again."
            ),

            DbUpdateException { InnerException: PostgresException pg } => MapPostgres(pg),
            DbUpdateException => new(500, ErrorCodes.Database, "database-error", "A database error occurred."),

            EmailException => new(500, ErrorCodes.Email, "email-error", "An email processing error occurred."),

            _ => new(500, ErrorCodes.Unexpected, "unexpected-error", "An unexpected error occurred."),
        };

    private static ErrorInfo MapPostgres(PostgresException pg) =>
        pg.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => new(
                409,
                ErrorCodes.Conflict,
                "duplicate-value",
                "Duplicate value.",
                "A record with the same unique value already exists."
            ),

            PostgresErrorCodes.ForeignKeyViolation => new(
                409,
                ErrorCodes.Conflict,
                "related-data-conflict",
                "Related data conflict.",
                "The operation conflicts with related data."
            ),

            PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected => new(
                503,
                ErrorCodes.Database,
                "temporarily-unavailable",
                "Temporarily unavailable.",
                "The operation could not be completed. Please retry."
            ),

            _ => new(500, ErrorCodes.Database, "database-error", "A database error occurred."),
        };
}
