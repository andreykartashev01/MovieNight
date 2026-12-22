using Microsoft.EntityFrameworkCore;
using MovieNight.Web.Models;
using System.Reflection.Emit;

namespace MovieNight.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<MediaItem> MediaItems => Set<MediaItem>();
    public DbSet<TrackItem> TrackItems => Set<TrackItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // MediaItem: уникальный внешний идентификатор — защита от дублей при повторных синках
        builder.Entity<MediaItem>().HasIndex(x => x.ExternalId).IsUnique();

        builder.Entity<MediaItem>()
            .Property(x => x.ExternalId)
            .HasMaxLength(64);
        builder.Entity<MediaItem>()
            .Property(x => x.TypeKey)
            .HasMaxLength(32);
        builder.Entity<MediaItem>()
            .Property(x => x.Title)
            .HasMaxLength(300);
        builder.Entity<MediaItem>()
            .Property(x => x.MetaText)
            .HasMaxLength(300);
        builder.Entity<MediaItem>()
            .Property(x => x.RatingText)
            .HasMaxLength(16);
        builder.Entity<MediaItem>()
            .Property(x => x.PosterUrl)
            .HasMaxLength(512);

        // TrackItem: быстрая выборка «все записи по произведению со статусом X»
        builder.Entity<TrackItem>().HasIndex(x => new { x.MediaItemId, x.Status });

        builder.Entity<TrackItem>()
            .Property(x => x.Status)
            .HasMaxLength(16);
        builder.Entity<TrackItem>()
            .Property(x => x.Note)
            .HasMaxLength(500);

        // Связь: у произведения много трек-записей, у записи одно произведение
        builder.Entity<TrackItem>()
            .HasOne(x => x.MediaItem)
            .WithMany(m => m.TrackItems)
            .HasForeignKey(x => x.MediaItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
