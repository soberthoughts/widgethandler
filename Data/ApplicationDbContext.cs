using Microsoft.EntityFrameworkCore;
using WidgetHandler.Models;

namespace WidgetHandler.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<Page> Pages { get; set; }
    public DbSet<WidgetCatalog> WidgetCatalogs { get; set; }
    public DbSet<TenantPageWidget> TenantPageWidgets { get; set; }
    public DbSet<TenantFeature> TenantFeatures { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tenant configuration
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
        });

        // Page configuration
        modelBuilder.Entity<Page>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Route).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Route).IsRequired().HasMaxLength(200);
        });

        // WidgetCatalog configuration
        modelBuilder.Entity<WidgetCatalog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.WidgetKey).IsUnique();
            entity.Property(e => e.WidgetKey).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ComponentTypeName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
        });

        // TenantPageWidget configuration
        modelBuilder.Entity<TenantPageWidget>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.TenantId, e.PageId, e.WidgetCatalogId })
                  .IsUnique()
                  .HasDatabaseName("IX_TenantPageWidget_Unique");
            
            entity.HasOne(e => e.Tenant)
                  .WithMany(t => t.TenantPageWidgets)
                  .HasForeignKey(e => e.TenantId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Page)
                  .WithMany(p => p.TenantPageWidgets)
                  .HasForeignKey(e => e.PageId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.WidgetCatalog)
                  .WithMany(w => w.TenantPageWidgets)
                  .HasForeignKey(e => e.WidgetCatalogId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // TenantFeature configuration
        modelBuilder.Entity<TenantFeature>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.TenantId, e.FeatureKey })
                  .IsUnique()
                  .HasDatabaseName("IX_TenantFeature_Unique");
            
            entity.Property(e => e.FeatureKey).IsRequired().HasMaxLength(100);
            
            entity.HasOne(e => e.Tenant)
                  .WithMany(t => t.TenantFeatures)
                  .HasForeignKey(e => e.TenantId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

