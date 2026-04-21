using App.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace App.Data;

public sealed class HybridSearchDbContext(DbContextOptions<HybridSearchDbContext> options) : DbContext(options)
{
    public DbSet<EventEntity> Events => Set<EventEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<DocumentEntity> Documents => Set<DocumentEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventEntity>(entity =>
        {
            entity.ToTable("events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2_000).IsRequired();
            entity.Property(x => x.DayOfWeek).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.StartDateTimeUtc);
            entity.HasIndex(x => x.DayOfWeek);
        });

        modelBuilder.Entity<ProductEntity>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2_000).IsRequired();
            entity.Property(x => x.AttributesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.FlavorTags).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => x.Category);
            entity.HasIndex(x => x.IsCarbonated);
        });

        modelBuilder.Entity<DocumentEntity>(entity =>
        {
            entity.ToTable("documents");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2_000).IsRequired();
            entity.Property(x => x.FilePath).HasMaxLength(1_000).IsRequired();
            entity.Property(x => x.Company).HasMaxLength(120).IsRequired();
            entity.Property(x => x.DocType).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.DocDateUtc);
            entity.HasIndex(x => x.Company);
            entity.HasIndex(x => x.DocType);
        });
    }
}
