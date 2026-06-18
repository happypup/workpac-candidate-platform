using FluentValidation;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Contracts;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Applications;

/// <summary>Submit — the single write path that creates an application.</summary>
public sealed record SubmitApplicationCommand(string CandidateRef, string JobRef, Actor Actor);

public sealed class SubmitApplicationValidator : AbstractValidator<SubmitApplicationCommand>
{
    public SubmitApplicationValidator()
    {
        RuleFor(x => x.CandidateRef).NotEmpty();
        RuleFor(x => x.JobRef).NotEmpty();
    }
}

public sealed class SubmitApplicationHandler(
    IApplicationRepository repository,
    IReadModel readModel,
    IEventPublisher publisher,
    TimeProvider clock)
{
    public async Task<ApplicationDto> HandleAsync(SubmitApplicationCommand cmd, CancellationToken ct)
    {
        // Ownership: a candidate may only apply on their own behalf; recruiters may apply for anyone.
        if (cmd.Actor.Role == ActorRole.Candidate && cmd.Actor.UserId != cmd.CandidateRef)
            throw new ForbiddenException("A candidate can only apply on their own behalf.");

        // Refs must resolve in the read model (the recruiter is the job's owner).
        var job = await readModel.GetJobAsync(cmd.JobRef, ct)
            ?? throw new UnknownReferenceException($"Unknown job '{cmd.JobRef}'.");
        _ = await readModel.GetCandidateAsync(cmd.CandidateRef, ct)
            ?? throw new UnknownReferenceException($"Unknown candidate '{cmd.CandidateRef}'.");

        // Dedup on (candidate, job).
        if (await repository.ExistsAsync(cmd.CandidateRef, cmd.JobRef, ct))
            throw new DuplicateApplicationException(cmd.CandidateRef, cmd.JobRef);

        var now = clock.GetUtcNow();
        var application = JobApplication.Submit(
            Guid.NewGuid(), cmd.CandidateRef, cmd.JobRef, job.OwningRecruiterRef, cmd.Actor.UserId, now);

        repository.Add(application);
        await repository.SaveChangesAsync(ct);
        await publisher.PublishAsync(application.DomainEvents, ct);
        application.ClearDomainEvents();

        return ApplicationMapper.ToDto(application);
    }
}
