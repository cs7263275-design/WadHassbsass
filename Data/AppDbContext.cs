using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Models;

namespace WadHasabo.RealEstate.Data;

public class AppDbContext(
    DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    // Companies
    public DbSet<Company> Companies => Set<Company>();

    // Properties
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<PropertyImage> PropertyImages => Set<PropertyImage>();
    public DbSet<PropertyVideo> PropertyVideos => Set<PropertyVideo>();

    // Customers
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<ViewingAppointment> ViewingAppointments => Set<ViewingAppointment>();

    // Deals
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<PropertyDocument> PropertyDocuments => Set<PropertyDocument>();

    // System
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PropertyStatusHistory> PropertyStatusHistories => Set<PropertyStatusHistory>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // =====================================
        // Company Configuration
        // =====================================

        b.Entity<Company>()
            .HasIndex(x => x.Slug)
            .IsUnique();

        // Company - Users Relationship
        b.Entity<ApplicationUser>()
            .HasIndex(x => x.CompanyId);

        b.Entity<ApplicationUser>()
            .HasOne(x => x.Company)
            .WithMany(x => x.Users)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        // Company - Properties Relationship
        b.Entity<Property>()
            .HasOne(x => x.Company)
            .WithMany(x => x.Properties)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        // =====================================
        // Existing Configurations
        // =====================================

        b.Entity<Property>()
            .Property(x => x.Price)
            .HasPrecision(18, 2);

        b.Entity<Deal>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        b.Entity<Deal>()
            .Property(x => x.Commission)
            .HasPrecision(18, 2);

        b.Entity<Property>()
            .HasQueryFilter(x => !x.IsDeleted);

        b.Entity<Property>()
            .HasIndex(x => new
            {
                x.State,
                x.City,
                x.ListingKind,
                x.Status
            });

        b.Entity<Favorite>()
            .HasIndex(x => new
            {
                x.UserId,
                x.PropertyId
            })
            .IsUnique();

        b.Entity<Property>()
            .HasOne(x => x.Agent)
            .WithMany()
            .HasForeignKey(x => x.AgentId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Entity<PropertyDocument>()
            .HasOne(x => x.Property)
            .WithMany()
            .HasForeignKey(x => x.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Deal>()
            .HasOne(x => x.Property)
            .WithMany()
            .HasForeignKey(x => x.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}