using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Api.Infrastructure;

/// <summary>
/// Single place every failure becomes an RFC 9457 ProblemDetails. Maps the two
/// validation layers and the domain/app errors onto the status-code policy:
/// 400 structural · 403 forbidden · 404 not found · 409 collision · 412 stale ETag
/// · 422 domain-rule violation.
/// </summary>
public sealed class ProblemExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, code) = Classify(exception);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrase(status),
            Detail = exception.Message,
            Type = $"https://problems.workpac.dev/{code}"
        };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        if (exception is ValidationException validation)
        {
            problem.Extensions["errors"] = validation.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static (int Status, string Code) Classify(Exception ex) => ex switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, "validation_failed"),
        ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden"),
        NotFoundException => (StatusCodes.Status404NotFound, "not_found"),
        DuplicateApplicationException => (StatusCodes.Status409Conflict, "duplicate_application"),
        ConcurrencyException => (StatusCodes.Status412PreconditionFailed, "version_conflict"),
        UnknownReferenceException => (StatusCodes.Status422UnprocessableEntity, "unknown_reference"),
        DomainException d => (StatusCodes.Status422UnprocessableEntity, d.Code),
        _ => (StatusCodes.Status500InternalServerError, "internal_error")
    };

    private static string ReasonPhrase(int status) => status switch
    {
        400 => "Validation failed",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        412 => "Precondition failed",
        422 => "Unprocessable entity",
        _ => "Internal server error"
    };
}
