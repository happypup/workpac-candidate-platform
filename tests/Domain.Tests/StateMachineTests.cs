using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;
using Xunit;

namespace WorkPac.Applications.Domain.Tests;

public class StateMachineTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 18, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Start = new(2026, 8, 1);

    private static JobApplication NewApplication() =>
        JobApplication.Submit(Guid.NewGuid(), "cand-1", "job-1", "rec-1", "cand-1", Now);

    private static PlacementContext EligiblePlacement() => new(
        new EligibilitySnapshot(RightToWorkVerified: true, RequiredTicketsValidAtStart: true),
        new Money(45m, "AUD"), new Money(65m, "AUD"), Start);

    [Fact]
    public void Submit_starts_in_Submitted_with_history_and_event()
    {
        var app = NewApplication();

        Assert.Equal(ApplicationStatus.Submitted, app.Status);
        Assert.Equal(1, app.Version);
        var entry = Assert.Single(app.History);
        Assert.Null(entry.From);
        Assert.Equal(ApplicationStatus.Submitted, entry.To);
        var evt = Assert.Single(app.DomainEvents);
        var status = Assert.IsType<ApplicationStatusChanged>(evt);
        Assert.Null(status.From);
        Assert.Equal(ApplicationStatus.Submitted, status.To);
    }

    [Theory]
    [InlineData(ApplicationStatus.Screening)]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Withdrawn)]
    public void Submitted_allows_expected_transitions(ApplicationStatus to)
    {
        var app = NewApplication();
        app.Transition(to, "rec-1", to is ApplicationStatus.Rejected or ApplicationStatus.Withdrawn ? "reason" : null, null, Now);
        Assert.Equal(to, app.Status);
    }

    [Theory]
    [InlineData(ApplicationStatus.Mobilisation)]  // can't skip Screening
    [InlineData(ApplicationStatus.Placed)]        // can't skip the funnel
    public void Submitted_rejects_illegal_transitions(ApplicationStatus to)
    {
        var app = NewApplication();
        Assert.Throws<IllegalTransitionException>(() => app.Transition(to, "rec-1", null, EligiblePlacement(), Now));
    }

    [Fact]
    public void Legal_transition_increments_version_and_appends_history()
    {
        var app = NewApplication();
        app.Transition(ApplicationStatus.Screening, "rec-1", null, null, Now);

        Assert.Equal(ApplicationStatus.Screening, app.Status);
        Assert.Equal(2, app.Version);
        Assert.Equal(2, app.History.Count);
        Assert.Equal(ApplicationStatus.Screening, app.History[^1].To);
    }

    [Fact]
    public void Reaching_Placed_when_eligible_snapshots_placement_and_raises_event()
    {
        var app = NewApplication();
        app.Transition(ApplicationStatus.Screening, "rec-1", null, null, Now);
        app.Transition(ApplicationStatus.Mobilisation, "rec-1", null, null, Now);
        app.ClearDomainEvents();

        app.Transition(ApplicationStatus.Placed, "rec-1", null, EligiblePlacement(), Now);

        Assert.Equal(ApplicationStatus.Placed, app.Status);
        Assert.NotNull(app.Placement);
        Assert.Equal(45m, app.Placement!.PayRate.Amount);   // snapshotted from the job
        Assert.Equal(65m, app.Placement.ChargeRate.Amount);
        Assert.Equal(Start, app.Placement.StartDate);
        Assert.Contains(app.DomainEvents, e => e is PlacementCreated);
    }

    [Fact]
    public void Reaching_Placed_when_ineligible_is_refused()
    {
        var app = NewApplication();
        app.Transition(ApplicationStatus.Screening, "rec-1", null, null, Now);
        app.Transition(ApplicationStatus.Mobilisation, "rec-1", null, null, Now);

        var ineligible = new PlacementContext(
            new EligibilitySnapshot(RightToWorkVerified: false, RequiredTicketsValidAtStart: true),
            new Money(45m, "AUD"), new Money(65m, "AUD"), Start);

        Assert.Throws<EligibilityNotMetException>(() =>
            app.Transition(ApplicationStatus.Placed, "rec-1", null, ineligible, Now));
        Assert.Equal(ApplicationStatus.Mobilisation, app.Status);  // unchanged
        Assert.Null(app.Placement);
    }

    [Theory]
    [InlineData(ApplicationStatus.Placed)]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Withdrawn)]
    public void Terminal_states_allow_no_further_transitions(ApplicationStatus terminal)
    {
        Assert.Empty(StatusTransitions.From(terminal));
    }
}
