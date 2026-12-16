using Microsoft.EntityFrameworkCore;
using Policy.Api.Domain;

// TS equivalent: import { Policy as PolicyEntity } from './domain/policy';
using PolicyEntity = Policy.Api.Domain.Policy;

namespace Policy.Api.Infrastructure;

public class PolicyDbContext : DbContext
{
    public PolicyDbContext(
        DbContextOptions<PolicyDbContext> options)
        : base(options)
    {
    }

    public DbSet<PolicyEntity> Policies => Set<PolicyEntity>();

// Fluent API allows developers to configure entity mappings, relationships,
// indexes, constraints and database column types programmatically through OnModelCreating().
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PolicyEntity>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PolicyNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(p => p.Coverage)
                .HasConversion<string>();

            entity.Property(p => p.Status)
                .HasConversion<string>();

            entity.Property(p => p.SumInsured)
                .HasPrecision(18, 2);

// Indexes consume storage and introduce additional overhead during inserts, updates and deletes. 
// They should be selected based on actual query patterns.
            entity.HasIndex(p => p.CustomerId);

            entity.HasIndex(p => p.PolicyNumber)
                .IsUnique();
        });
    }
}
