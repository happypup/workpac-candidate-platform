namespace WorkPac.Applications.Infrastructure.Persistence;

/// <summary>
/// Event-fed read-model rows. Maintained by the integration-event consumer from
/// CandidateUpdated/JobUpdated, and read by the write path for refs, eligibility,
/// and worklist display fields. Mutable (the projector upserts them), and kept
/// separate from the Application DTOs they're mapped to.
/// </summary>
public sealed class CandidateReadEntity
{
    public string CandidateRef { get; set; } = null!;
    public string Name { get; set; } = null!;
    public bool RightToWorkVerified { get; set; }
    public List<TicketEntity> Tickets { get; set; } = [];
}

public sealed class TicketEntity
{
    public string Code { get; set; } = null!;
    public DateOnly ExpiresOn { get; set; }
}

public sealed class JobReadEntity
{
    public string JobRef { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string OwningRecruiterRef { get; set; } = null!;
    public List<string> RequiredTickets { get; set; } = [];
    public decimal PayAmount { get; set; }
    public string PayCurrency { get; set; } = null!;
    public decimal ChargeAmount { get; set; }
    public string ChargeCurrency { get; set; } = null!;
    public DateOnly StartDate { get; set; }
}
