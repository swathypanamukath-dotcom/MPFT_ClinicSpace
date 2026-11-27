using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<ClinicalSpaceRequest> Requests => Set<ClinicalSpaceRequest>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(200).IsRequired();
            e.Property(u => u.Email).HasMaxLength(256).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Region>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(r => r.Name).IsUnique();
        });

        b.Entity<Site>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(s => new { s.RegionId, s.Name }).IsUnique();
            e.HasOne(s => s.Region).WithMany(r => r.Sites)
                .HasForeignKey(s => s.RegionId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Building>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.SiteId, x.Name }).IsUnique();
            e.HasOne(x => x.Site).WithMany(s => s.Buildings)
                .HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ClinicalSpaceRequest>(e =>
        {
            e.ToTable("ClinicalSpaceRequests", t =>
                t.HasCheckConstraint("CK_Request_EndAfterStart", "[EndDateTime] > [StartDateTime]"));

            e.Property(r => r.CostCode).HasMaxLength(20).IsRequired();
            e.Property(r => r.BudgetHolderName).HasMaxLength(200).IsRequired();
            e.Property(r => r.BudgetHolderEmail).HasMaxLength(256).IsRequired();
            e.Property(r => r.AdditionalRequirements).HasMaxLength(1000);
            e.Property(r => r.DecisionNotes).HasMaxLength(1000);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

            // Never cascade-delete users or buildings into requests: keep the history.
            e.HasOne(r => r.Requester).WithMany(u => u.Requests)
                .HasForeignKey(r => r.RequesterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.DecidedBy).WithMany()
                .HasForeignKey(r => r.DecidedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Building).WithMany()
                .HasForeignKey(r => r.BuildingId).OnDelete(DeleteBehavior.Restrict);

            // Supports "My Requests" and the admin list filtered by status.
            e.HasIndex(r => new { r.RequesterId, r.CreatedAtUtc });
            e.HasIndex(r => new { r.Status, r.CreatedAtUtc });
        });
    }
}
