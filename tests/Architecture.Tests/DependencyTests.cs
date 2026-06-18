using System.Reflection;
using NetArchTest.Rules;
using WorkPac.Applications.Domain.JobApplications;
using Xunit;

namespace WorkPac.Applications.Architecture.Tests;

/// <summary>
/// Structurally enforces the project-structure decision: the Domain core depends on
/// nothing — no other layer, no EF, no ASP.NET. This is what keeps the state machine
/// pure and unit-testable, and it can't quietly rot.
/// </summary>
public class DependencyTests
{
    private static readonly Assembly Domain = typeof(JobApplication).Assembly;

    [Fact]
    public void Domain_depends_on_no_other_layer_or_framework()
    {
        var result = Types.InAssembly(Domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                "WorkPac.Applications.Application",
                "WorkPac.Applications.Infrastructure",
                "WorkPac.Applications.Api",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "FluentValidation")
            .GetResult();

        Assert.True(result.IsSuccessful,
            "Domain must stay dependency-free. Offending types: " +
            string.Join(", ", result.FailingTypeNames ?? []));
    }
}
