using WorkPac.Applications.Domain.Common;

namespace WorkPac.Applications.Domain.JobApplications;

public enum PlacementStatus { Active, Ended }

/// <summary>
/// Created when an application reaches Placed — the seam handed to payroll. The
/// pay/charge rates are <b>snapshotted</b> here, so a later edit to the Job never
/// silently changes what someone is paid or what the client is billed.
/// </summary>
public sealed class Placement
{
    public Guid Id { get; private set; }
    public Guid ApplicationId { get; private set; }
    public string CandidateRef { get; private set; } = null!;
    public string JobRef { get; private set; } = null!;
    public Money PayRate { get; private set; } = null!;
    public Money ChargeRate { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }
    public PlacementStatus Status { get; private set; }

    private Placement() { }

    public static Placement Create(
        Guid applicationId, string candidateRef, string jobRef,
        Money payRate, Money chargeRate, DateOnly startDate) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        CandidateRef = candidateRef,
        JobRef = jobRef,
        PayRate = payRate,
        ChargeRate = chargeRate,
        StartDate = startDate,
        Status = PlacementStatus.Active
    };

    /// <summary>Reconstruct from persistence (no rules re-applied).</summary>
    public static Placement Rehydrate(
        Guid id, Guid applicationId, string candidateRef, string jobRef,
        Money payRate, Money chargeRate, DateOnly startDate, PlacementStatus status) => new()
    {
        Id = id,
        ApplicationId = applicationId,
        CandidateRef = candidateRef,
        JobRef = jobRef,
        PayRate = payRate,
        ChargeRate = chargeRate,
        StartDate = startDate,
        Status = status
    };
}
