using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Abstractions;

/// <summary>
/// Persistence for the JobApplication aggregate. Implementations translate store
/// concurrency conflicts into <see cref="ConcurrencyException"/> and unique-key
/// violations into <see cref="DuplicateApplicationException"/>.
/// </summary>
public interface IApplicationRepository
{
    Task<JobApplication?> GetAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsAsync(string candidateRef, string jobRef, CancellationToken ct);
    void Add(JobApplication application);
    Task SaveChangesAsync(CancellationToken ct);
}
