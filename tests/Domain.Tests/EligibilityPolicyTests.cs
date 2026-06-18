using WorkPac.Applications.Domain.JobApplications;
using Xunit;

namespace WorkPac.Applications.Domain.Tests;

public class EligibilityPolicyTests
{
    private static readonly DateOnly Start = new(2026, 8, 1);
    private static readonly string[] Required = ["WhiteCard", "HRLicence"];

    private static Ticket[] AllValidTickets() =>
        [new("WhiteCard", new DateOnly(2027, 1, 1)), new("HRLicence", new DateOnly(2027, 1, 1))];

    [Fact]
    public void Eligible_when_right_to_work_and_all_tickets_valid()
    {
        var result = EligibilityPolicy.Evaluate(true, AllValidTickets(), Required, Start);
        Assert.True(result.IsEligible);
    }

    [Fact]
    public void Not_eligible_without_right_to_work()
    {
        var result = EligibilityPolicy.Evaluate(false, AllValidTickets(), Required, Start);
        Assert.False(result.IsEligible);
        Assert.False(result.RightToWorkVerified);
    }

    [Fact]
    public void Not_eligible_when_a_required_ticket_is_missing()
    {
        Ticket[] tickets = [new("WhiteCard", new DateOnly(2027, 1, 1))];  // no HRLicence
        var result = EligibilityPolicy.Evaluate(true, tickets, Required, Start);
        Assert.False(result.RequiredTicketsValidAtStart);
    }

    [Fact]
    public void Not_eligible_when_a_ticket_expires_before_start()
    {
        Ticket[] tickets =
        [
            new("WhiteCard", new DateOnly(2027, 1, 1)),
            new("HRLicence", new DateOnly(2026, 7, 31))   // expires the day before start
        ];
        var result = EligibilityPolicy.Evaluate(true, tickets, Required, Start);
        Assert.False(result.RequiredTicketsValidAtStart);
    }
}
