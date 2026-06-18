using FluentValidation;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Contracts;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Applications;

/// <summary>Advance or off-ramp an application through the funnel.</summary>
public sealed record TransitionApplicationCommand(
    Guid ApplicationId,
    ApplicationStatus To,
    string? Reason,
    int ExpectedVersion,
    Actor Actor);

public sealed class TransitionApplicationValidator : AbstractValidator<TransitionApplicationCommand>
{
    public TransitionApplicationValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty()
            .When(x => x.To is ApplicationStatus.Rejected or ApplicationStatus.Withdrawn)
            .WithMessage("A reason is required when rejecting or withdrawing.");
    }
}

public sealed class TransitionApplicationHandler(
    IApplicationRepository repository,
    IReadModel readModel,
    IEventPublisher publisher,
    TimeProvider clock)
{
    public async Task<ApplicationDto> HandleAsync(TransitionApplicationCommand cmd, CancellationToken ct)
    {
        var application = await repository.GetAsync(cmd.ApplicationId, ct)
            ?? throw new NotFoundException($"Application '{cmd.ApplicationId}' was not found.");

        // Per-transition authorization (role + ownership), then optimistic-concurrency check.
        var isOwner = cmd.Actor.Role == ActorRole.Candidate && cmd.Actor.UserId == application.CandidateRef;
        if (!TransitionAuthorization.IsAllowed(cmd.To, cmd.Actor.Role, isOwner))
            throw new ForbiddenException($"Role {cmd.Actor.Role} may not transition this application to {cmd.To}.");

        if (cmd.ExpectedVersion != application.Version)
            throw new ConcurrencyException(
                $"If-Match version {cmd.ExpectedVersion} does not match the current version {application.Version}.");

        // The placement guard needs the event-fed snapshot; the domain enforces eligibility.
        PlacementContext? placement = cmd.To == ApplicationStatus.Placed
            ? await BuildPlacementContextAsync(application, ct)
            : null;

        application.Transition(cmd.To, cmd.Actor.UserId, cmd.Reason, placement, clock.GetUtcNow());

        await repository.SaveChangesAsync(ct);
        await publisher.PublishAsync(application.DomainEvents, ct);
        application.ClearDomainEvents();

        return ApplicationMapper.ToDto(application);
    }

    private async Task<PlacementContext> BuildPlacementContextAsync(JobApplication application, CancellationToken ct)
    {
        var job = await readModel.GetJobAsync(application.JobRef, ct)
            ?? throw new UnknownReferenceException($"Unknown job '{application.JobRef}'.");
        var candidate = await readModel.GetCandidateAsync(application.CandidateRef, ct)
            ?? throw new UnknownReferenceException($"Unknown candidate '{application.CandidateRef}'.");

        var eligibility = EligibilityPolicy.Evaluate(
            candidate.RightToWorkVerified, candidate.Tickets, job.RequiredTickets, job.StartDate);

        return new PlacementContext(eligibility, job.PayRate, job.ChargeRate, job.StartDate);
    }
}
