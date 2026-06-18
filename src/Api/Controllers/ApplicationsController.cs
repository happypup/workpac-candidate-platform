using Asp.Versioning;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkPac.Applications.Api.Auth;
using WorkPac.Applications.Api.Contracts;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Applications;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Api.Controllers;

/// <summary>
/// The job-applications surface: one create, one transition (the sub-resource that
/// is the whole state machine), three reads. Authentication is enforced here;
/// authorization (role + ownership) lives in the handlers, close to the aggregate.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/applications")]
[Authorize]
public sealed class ApplicationsController(
    SubmitApplicationHandler submitHandler,
    TransitionApplicationHandler transitionHandler,
    GetApplicationHandler getHandler,
    GetWorklistHandler worklistHandler,
    IValidator<SubmitApplicationCommand> submitValidator,
    IValidator<TransitionApplicationCommand> transitionValidator) : ControllerBase
{
    /// <summary>Submit an application (the single write path that creates one).</summary>
    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] SubmitApplicationRequest request, CancellationToken ct)
    {
        var command = new SubmitApplicationCommand(request.CandidateRef, request.JobRef, User.ToActor());
        await submitValidator.ValidateAndThrowAsync(command, ct);

        var dto = await submitHandler.HandleAsync(command, ct);
        SetETag(dto.Version);
        return Created($"/v1/applications/{dto.Id}", dto);
    }

    /// <summary>Advance or off-ramp the application. Requires <c>If-Match</c> with the current ETag.</summary>
    [HttpPost("{id:guid}/transitions")]
    public async Task<IActionResult> Transition(Guid id, [FromBody] TransitionRequest request, CancellationToken ct)
    {
        if (!TryGetIfMatchVersion(out var expectedVersion))
            return Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "Precondition required",
                detail: "An If-Match header carrying the application's current ETag is required.");

        if (!Enum.TryParse<ApplicationStatus>(request.To, ignoreCase: true, out var to))
            throw new ValidationException([new ValidationFailure(nameof(request.To), $"'{request.To}' is not a valid status.")]);

        var command = new TransitionApplicationCommand(id, to, request.Reason, expectedVersion, User.ToActor());
        await transitionValidator.ValidateAndThrowAsync(command, ct);

        var dto = await transitionHandler.HandleAsync(command, ct);
        SetETag(dto.Version);
        return Ok(dto);
    }

    /// <summary>Get one application with its full status history and placement link.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dto = await getHandler.HandleAsync(new GetApplicationQuery(id, User.ToActor()), ct);
        SetETag(dto.Version);
        return Ok(dto);
    }

    /// <summary>The recruiter worklist — filter by recruiter, job, candidate, status.</summary>
    [HttpGet]
    public async Task<IActionResult> GetWorklist(
        [FromQuery] string? recruiterRef,
        [FromQuery] string? jobRef,
        [FromQuery] string? candidateRef,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        ApplicationStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ApplicationStatus>(status, ignoreCase: true, out var parsed))
                throw new ValidationException([new ValidationFailure("status", $"'{status}' is not a valid status.")]);
            statusFilter = parsed;
        }

        var filter = new WorklistFilter(recruiterRef, jobRef, candidateRef, statusFilter, page, pageSize);
        var result = await worklistHandler.HandleAsync(new GetWorklistQuery(filter, User.ToActor()), ct);
        return Ok(result);
    }

    /// <summary>The placement, once the application has been placed.</summary>
    [HttpGet("{id:guid}/placement")]
    public async Task<IActionResult> GetPlacement(Guid id, CancellationToken ct)
    {
        var dto = await getHandler.HandleAsync(new GetApplicationQuery(id, User.ToActor()), ct);
        return dto.Placement is null ? NotFound() : Ok(dto.Placement);
    }

    private void SetETag(int version) => Response.Headers.ETag = $"\"{version}\"";

    private bool TryGetIfMatchVersion(out int version)
    {
        version = 0;
        var raw = Request.Headers.IfMatch.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw)) return false;

        raw = raw.Replace("W/", "", StringComparison.OrdinalIgnoreCase).Trim().Trim('"');
        return int.TryParse(raw, out version);
    }
}
