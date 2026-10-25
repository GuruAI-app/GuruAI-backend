using GuruAI.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GuruAI.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Chapter> Chapters => Set<Chapter>();

    public DbSet<Section> Sections => Set<Section>();

    public DbSet<Content> Contents => Set<Content>();

    public DbSet<UserProgress> UserProgresses => Set<UserProgress>();

    public DbSet<UserVisitedSection> UserVisitedSections => Set<UserVisitedSection>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<Section>()
            .Property(s => s.Type)
            .HasConversion<string>();

        modelBuilder.Entity<Content>()
            .Property(c => c.ContentType)
            .HasConversion<string>();

        modelBuilder.Entity<Content>()
            .Property(c => c.Embedding)
            .HasColumnType("vector");

        // Note: HNSW index is created via raw SQL in migration

        // UserProgress: satu DeviceId → satu record progress
        modelBuilder.Entity<UserProgress>(entity =>
        {
            entity.HasIndex(u => u.DeviceId).IsUnique();

            entity.HasOne(u => u.LastChapter)
                  .WithMany()
                  .HasForeignKey(u => u.LastChapterId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(u => u.LastSection)
                  .WithMany()
                  .HasForeignKey(u => u.LastSectionId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // UserVisitedSection: kombinasi unik DeviceId + SectionId
        modelBuilder.Entity<UserVisitedSection>(entity =>
        {
            entity.HasIndex(u => new { u.DeviceId, u.SectionId }).IsUnique();

            entity.HasOne(u => u.Section)
                  .WithMany()
                  .HasForeignKey(u => u.SectionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}