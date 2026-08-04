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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<Section>()
        .Property(s => s.Type)
        .HasConversion<string>();

    modelBuilder.Entity<Content>()
        .Property(c => c.ContentType)
        .HasConversion<string>();
}
}