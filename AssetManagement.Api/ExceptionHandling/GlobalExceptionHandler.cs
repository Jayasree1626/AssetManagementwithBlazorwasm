using AssetManagement.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler
    : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }


    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails =
            CreateProblemDetails(httpContext, exception);

        if (problemDetails.Status >= 500)
        {
            _logger.LogError(
                exception,
                "Unexpected exception. Trace ID: {TraceId}",
                httpContext.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Request failed with status {StatusCode}. Trace ID: {TraceId}",
                problemDetails.Status,
                httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode =
            problemDetails.Status
            ?? StatusCodes.Status500InternalServerError;

        httpContext.Response.ContentType =
            "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken);

        return true;
    }

    private static ProblemDetails CreateProblemDetails(
        HttpContext httpContext,
        Exception exception)
    {
        var problemDetails = exception switch
        {
            NotFoundException notFoundException =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Resource not found.",
                    Detail = notFoundException.Message
                },
            ConflictException conflictException =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "A conflict occurred.",
                    Detail = conflictException.Message
                },
            IdentityValidationException identityException =>
CreateIdentityValidationProblem(identityException),

            DbUpdateException =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Database update conflict.",
                    Detail =
                        "The requested change conflicts with existing data."
                },
            AuthenticationFailedException authenticationException =>
new ProblemDetails
{
    Status = StatusCodes.Status401Unauthorized,
    Title = "Authentication failed.",
    Detail = authenticationException.Message
},

            _ =>
                new ProblemDetails
                {
                    Status =
                        StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred.",
                    Detail =
                        "The server encountered an unexpected error."
                }
        };

        problemDetails.Instance =
            httpContext.Request.Path;

        problemDetails.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        return problemDetails;
    }

    private static ProblemDetails
    CreateIdentityValidationProblem(
        IdentityValidationException exception)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Identity validation failed.",
            Detail =
                "One or more user registration values are invalid."
        };

        problemDetails.Extensions["errors"] =
            exception.Errors;

        return problemDetails;
    }
}