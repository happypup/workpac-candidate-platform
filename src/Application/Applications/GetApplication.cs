using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Contracts;

namespace WorkPac.Applications.Application.Applications;

public sealed record GetApplicationQuery(Guid Id, Actor Actor);

public sealed class GetApplicationHandler(IApplicationRepository repository)
{
    public async Task<ApplicationDetailDto> HandleAsync(GetApplicationQuery query, CancellationToken ct)
    {
        var application = await repository.GetAsync(query.Id, ct)
            ?? throw new NotFoundException($"Application '{query.Id}' was not found.");

        // A candidate may only read their own application — return 404 (not 403) so we don't leak existence.
        if (query.Actor.Role == ActorRole.Candidate && query.Actor.UserId != application.CandidateRef)
            throw new NotFoundException($"Application '{query.Id}' was not found.");

        return ApplicationMapper.ToDetail(application);
    }
}
