using Microsoft.EntityFrameworkCore;
using UrlShortener.Analytics.Worker.Entities;

namespace UrlShortener.Analytics.Worker.Persistence;

public class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(
        DbContextOptions<AnalyticsDbContext> options)
        : base(options)
    {
    }

    public DbSet<UrlClick> UrlClicks => Set<UrlClick>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UrlClick>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ShortCode)
                .HasMaxLength(16)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();

            entity.HasIndex(x => x.ShortCode);

            entity.HasIndex(x => x.EventId)
                .IsUnique();
        });
    }
}