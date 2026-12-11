using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Portfolio.Api.Configuration;
using Portfolio.Application.Common.Exceptions;
using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Responses;

namespace Portfolio.Api.Middleware;

/// <summary>
/// Handles unhandled API exceptions and converts them into RFC 9457 Problem Details responses.
/// </summary>
public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    IProblemDetailsService problemDetailsService,
    IOptions<ProblemDetailsConfigurationOptions> options,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected or canceled the request.
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        var traceId = context.TraceIdentifier;
        var statusCode = StatusCodes.Status500InternalServerError;
        var errorCode = ErrorCodes.Unexpected;
        var title = "An unexpected error occurred.";
        string? detail = null;

        logger.LogError(
            exception,
            "Unhandled API exception. TraceId={TraceId}",
            traceId);

        switch (exception)
        {
            case ValidationException:
                statusCode = StatusCodes.Status400BadRequest;
                errorCode = ErrorCodes.Validation;
                break;

            case NotFoundException notFound:
                statusCode = StatusCodes.Status404NotFound;
                errorCode = ErrorCodes.NotFound;
                title = "Resource not found.";
                detail = notFound.Message;
                break;

            case UnauthorizedAccessException unauthorized:
                statusCode = StatusCodes.Status401Unauthorized;
                errorCode = ErrorCodes.Unauthorized;
                title = "Unauthorized.";
                detail = unauthorized.Message;
                break;

            case DbUpdateException:
                statusCode = StatusCodes.Status500InternalServerError;
                errorCode = ErrorCodes.Database;
                title = "A database error occurred.";
                break;

            case BadRequestException badRequest:
                statusCode = StatusCodes.Status400BadRequest;
                errorCode = ErrorCodes.BadRequest;
                title = "Bad request.";
                detail = badRequest.Message;
                break;

            case ForbiddenException forbidden:
                statusCode = StatusCodes.Status403Forbidden;
                errorCode = ErrorCodes.Forbidden;
                title = "Forbidden.";
                detail = forbidden.Message;
                break;

            case EmailException:
                statusCode = StatusCodes.Status500InternalServerError;
                errorCode = ErrorCodes.Email;
                title = "An email processing error occurred.";
                break;
        }

        var problemTypeBaseUrl = options.Value.BaseUrl.TrimEnd('/');

        var type = exception switch
        {
            ValidationException => "validation-error",
            NotFoundException => "not-found",
            UnauthorizedAccessException => "unauthorized",
            BadRequestException => "bad-request",
            ForbiddenException => "forbidden",
            DbUpdateException => "database-error",
            EmailException => "email-error",
            _ => "unexpected-error"
        };

        ProblemDetails problemDetails = exception switch
        {
            ValidationException validation => new ValidationProblemDetails(validation.Errors)
            {
                Type = $"{problemTypeBaseUrl}/{type}",
                Status = statusCode,
                Title = "One or more validation errors occurred.",
                Instance = context.Request.Path
            },

            _ => new ProblemDetails
            {
                Type = $"{problemTypeBaseUrl}/{type}",
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            }
        };

        problemDetails.Extensions["errorCode"] = errorCode;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;

        if (problemDetails is ValidationProblemDetails)
        {
            problemDetails.Extensions["traceId"] = traceId;

            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(
                problemDetails,
                problemDetails.GetType(),
                cancellationToken: context.RequestAborted);

            return;
        }

        await problemDetailsService.WriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = problemDetails
            });
    }
}
