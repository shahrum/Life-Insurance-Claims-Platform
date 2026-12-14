using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Infrastructure;

public class ClaimsDbContext : DbContext
{
    public ClaimsDbContext(
        DbContextOptions<ClaimsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasKey(claim => claim.Id);

            entity.Property(claim => claim.Description)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(claim => claim.Type)
                .HasConversion<string>();

            entity.Property(claim => claim.Status)
                .HasConversion<string>();

            entity.HasIndex(claim => claim.CustomerId);

            entity.HasIndex(claim => claim.PolicyId);
        });
    }
}