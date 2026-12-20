using Microsoft.EntityFrameworkCore;
using ScrubLine.Domain;

namespace ScrubLine.Data;

/// <summary>
/// EF Core context for claims, their audit entries, and payments.
/// Postgres is the store; migrations are EF Core migrations in production
/// (this slice creates the schema with EnsureCreated so it runs standalone).
/// </summary>
public sealed class ScrubLineDbContext(DbContextOptions<ScrubLineDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimAuditEntry> ClaimAudit => Set<ClaimAuditEntry>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(b =>
        {
            b.ToTable("claims");
            b.HasKey(c => c.Id);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            b.HasMany(c => c.Audit)
                .WithOne()
                .HasForeignKey(a => a.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Audit).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ClaimAuditEntry>(b =>
        {
            b.ToTable("claim_audit");
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedOnAdd();
            b.Property(a => a.FromStatus).HasConversion<string>().HasMaxLength(20);
            b.Property(a => a.ToStatus).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Payment>(b =>
        {
            b.ToTable("payments");
            b.HasKey(p => p.Id);
            b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}
