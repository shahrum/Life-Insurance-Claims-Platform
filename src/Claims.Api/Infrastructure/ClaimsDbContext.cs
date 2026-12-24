using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Infrastructure;

// The DbContext is responsible for managing the interaction between my application and the database.
public class ClaimsDbContext : DbContext
{
    public ClaimsDbContext(DbContextOptions<ClaimsDbContext> options)
        : base(options) { }

    // Query and manage Claim entities
    public DbSet<Claim> Claims => Set<Claim>();

    // Configure database mappings
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasKey(claim => claim.Id);

            entity.Property(claim => claim.Description).IsRequired().HasMaxLength(1000);

            // I keep eligibility properties nullable because a submitted
            // claim may still be waiting for asynchronous policy validation.
            //
            // Null represents an unprocessed eligibility result, rather
            // than an unsuccessful validation.

            entity.Property(claim => claim.IsPolicyEligible).IsRequired(false);

            entity
                .Property(claim => claim.PolicyEligibilityReason)
                .HasMaxLength(1000)
                .IsRequired(false);

            entity.Property(claim => claim.PolicyValidatedAt).IsRequired(false);

            // Store enums as readable strings
            entity.Property(claim => claim.Type).HasConversion<string>();

            entity.Property(claim => claim.Status).HasConversion<string>();

            // Improve relevant database lookups
            entity.HasIndex(claim => claim.CustomerId);

            entity.HasIndex(claim => claim.PolicyId);
        });
    }
}
