using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using WorkPac.Applications.Api.Auth;
using WorkPac.Applications.Api.Infrastructure;
using WorkPac.Applications.Application;
using WorkPac.Applications.Application.Applications;
using WorkPac.Applications.Infrastructure;
using WorkPac.Applications.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ---- API + versioning ----
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services
    .AddApiVersioning(o =>
    {
        o.DefaultApiVersion = new ApiVersion(1, 0);
        o.AssumeDefaultVersionWhenUnspecified = true;
        o.ReportApiVersions = true;
    })
    .AddMvc()
    .AddApiExplorer(o =>
    {
        o.GroupNameFormat = "'v'VVV";
        o.SubstituteApiVersionInUrl = true;
    });

// ---- Application + Infrastructure ----
var connectionString = builder.Configuration.GetConnectionString("Applications")
    ?? "Data Source=applications.db";
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApplication();
builder.Services.AddValidatorsFromAssemblyContaining<SubmitApplicationCommand>();
builder.Services.AddSingleton(TimeProvider.System);

// ---- Errors as ProblemDetails ----
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();

// ---- Auth: Dev scheme locally, Entra JWT in production ----
var authentication = builder.Services.AddAuthentication(o =>
    o.DefaultScheme = builder.Environment.IsDevelopment()
        ? DevAuthHandler.SchemeName
        : JwtBearerDefaults.AuthenticationScheme);

if (builder.Environment.IsDevelopment())
    authentication.AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.SchemeName, _ => { });
else
    authentication.AddJwtBearer(o => builder.Configuration.GetSection("Entra").Bind(o));

builder.Services.AddAuthorization();

// ---- Health ----
builder.Services.AddHealthChecks()
    .AddCheck<DbReadinessHealthCheck>("db", tags: ["ready"]);

// ---- Observability: OpenTelemetry (console in the prototype, Azure Monitor distro in prod) ----
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("workpac-applications-api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddConsoleExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation());

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi(); // OpenAPI document at /openapi/v1.json

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

// Prototype: create the schema at startup. Production runs EF migrations as a discrete pipeline step.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationsDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment() && app.Configuration.GetValue("SeedDevData", true))
    await DevSeed.PublishAsync(app.Services);

app.Run();

// Exposed for WebApplicationFactory in the integration tests.
public partial class Program;
