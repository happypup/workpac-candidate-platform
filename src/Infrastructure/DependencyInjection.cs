using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Infrastructure.Messaging;
using WorkPac.Applications.Infrastructure.Persistence;
using WorkPac.Applications.Infrastructure.ReadModel;

namespace WorkPac.Applications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ApplicationsDbContext>(o => o.UseSqlite(connectionString));

        services.AddScoped<IApplicationRepository, EfApplicationRepository>();
        services.AddScoped<IReadModel, EfReadModel>();
        services.AddScoped<IWorklistQuery, EfWorklistQuery>();
        services.AddScoped<ReadModelProjector>();

        // The in-memory bus stand-in. Production swaps these for Service Bus.
        services.AddSingleton<InMemoryIntegrationEventSource>();
        services.AddSingleton<IIntegrationEventSource>(sp => sp.GetRequiredService<InMemoryIntegrationEventSource>());
        services.AddSingleton<IEventPublisher, InMemoryEventPublisher>();
        services.AddHostedService<IntegrationEventConsumer>();

        return services;
    }
}
