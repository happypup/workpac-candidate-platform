using Microsoft.Extensions.DependencyInjection;
using WorkPac.Applications.Application.Applications;

namespace WorkPac.Applications.Application;

public static class DependencyInjection
{
    /// <summary>Registers the use-case handlers. Validators are registered by the host
    /// (FluentValidation's assembly scan) since it owns the DI extensions package.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<SubmitApplicationHandler>();
        services.AddScoped<TransitionApplicationHandler>();
        services.AddScoped<GetApplicationHandler>();
        services.AddScoped<GetWorklistHandler>();
        return services;
    }
}
