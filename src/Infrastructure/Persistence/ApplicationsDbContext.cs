using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ValueGeneration;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Infrastructure.Persistence;

/// <summary>
/// The write store plus the event-fed read model, in one SQLite database for the
/// prototype (Azure SQL in production). The JobApplication aggregate is mapped
/// directly, so EF gives us change tracking and a real concurrency token on
/// <see cref="JobApplication.Version"/>.
/// </summary>
public sealed class ApplicationsDbContext(DbContextOptions<ApplicationsDbContext> options)
    : DbContext(options)
{
    public DbSet<JobApplication> Applications => Set<JobApplication>();
    public DbSet<CandidateReadEntity> Candidates => Set<CandidateReadEntity>();
    public DbSet<JobReadEntity> Jobs => Set<JobReadEntity>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        var app = b.Entity<JobApplication>();
        app.ToTable("Applications");
        app.HasKey(a => a.Id);
        app.Property(a => a.CandidateRef).IsRequired();
        app.Property(a => a.JobRef).IsRequired();
        app.Property(a => a.RecruiterRef).IsRequired();
        app.Property(a => a.Status).HasConversion<string>();
        app.Property(a => a.Version).IsConcurrencyToken();           // ETag / If-Match → 412
        app.HasIndex(a => new { a.CandidateRef, a.JobRef }).IsUnique(); // dedup at the DB
        app.Ignore(a => a.DomainEvents);
        app.Ignore(a => a.AllowedTransitions);

        // StatusHistory is a regular one-to-many (independent identity), not an owned
        // collection — owned collections use positional/dependent matching, which
        // mis-marks an appended entry as Modified and breaks the concurrency token.
        app.HasMany(a => a.History)
            .WithOne()
            .HasForeignKey("ApplicationId")
            .OnDelete(DeleteBehavior.Cascade);
        app.Navigation(a => a.History)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        b.Entity<StatusHistoryEntry>(e =>
        {
            e.ToTable("StatusHistory");
            e.HasKey(x => x.Id);
            // Generate the surrogate key client-side on every provider, so an
            // appended entry is unambiguously an INSERT.
            e.Property(x => x.Id).ValueGeneratedOnAdd().HasValueGenerator<SequentialGuidValueGenerator>();
            e.Property(x => x.From).HasConversion<string>();
            e.Property(x => x.To).HasConversion<string>();
        });

        app.OwnsOne(a => a.Placement, p =>
        {
            // Owned 1:1 identified by the owner relationship (not Placement.Id, which
            // is a client-set value and would make EF infer an existing row → UPDATE).
            p.ToTable("Placements");
            p.Property(x => x.Status).HasConversion<string>();
            p.OwnsOne(x => x.PayRate, m =>
            {
                m.Property(v => v.Amount).HasColumnName("PayAmount");
                m.Property(v => v.Currency).HasColumnName("PayCurrency");
            });
            p.Navigation(x => x.PayRate).IsRequired();
            p.OwnsOne(x => x.ChargeRate, m =>
            {
                m.Property(v => v.Amount).HasColumnName("ChargeAmount");
                m.Property(v => v.Currency).HasColumnName("ChargeCurrency");
            });
            p.Navigation(x => x.ChargeRate).IsRequired();
        });

        var candidate = b.Entity<CandidateReadEntity>();
        candidate.ToTable("ReadCandidates");
        candidate.HasKey(c => c.CandidateRef);
        candidate.OwnsMany(c => c.Tickets, t =>
        {
            t.ToTable("ReadCandidateTickets");
            t.WithOwner().HasForeignKey("CandidateRef");
            t.HasKey("CandidateRef", "Code");
        });

        var job = b.Entity<JobReadEntity>();
        job.ToTable("ReadJobs");
        job.HasKey(j => j.JobRef);
        job.PrimitiveCollection(j => j.RequiredTickets);
    }
}
