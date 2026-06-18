using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Contracts;

namespace WorkPac.Applications.Application.Applications;

public sealed record GetWorklistQuery(WorklistFilter Filter, Actor Actor);

public sealed class GetWorklistHandler(IWorklistQuery query)
{
    public Task<PagedResult<WorklistItemDto>> HandleAsync(GetWorklistQuery request, CancellationToken ct)
    {
        // A candidate's worklist is scoped to their own applications, whatever they asked for.
        var filter = request.Actor.Role == ActorRole.Candidate
            ? request.Filter with { CandidateRef = request.Actor.UserId }
            : request.Filter;

        return query.QueryAsync(filter, ct);
    }
}
