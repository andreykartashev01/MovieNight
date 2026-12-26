using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MovieNight.Core.Models;
using System.Text.Json;

namespace MovieNight.Api.Data;

public class AppDbContext : DbContext
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private static readonly ValueConverter<Dictionary<string, string>, string> LinksConverter =
        new(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, JsonOptions)
                 ?? new Dictionary<string, string>());

    private static readonly ValueComparer<Dictionary<string, string>> LinksComparer =
        new(
            (a, b) => a!.SequenceEqual(b!),
            v => v.Aggregate(
                0,
                (hash, kv) => HashCode.Combine(hash, kv.Key, kv.Value)),
            v => new Dictionary<string, string>(v));

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<MediaItem> MediaItems => Set<MediaItem>();
    public DbSet<TrackEntry> TrackEntries => Set<TrackEntry>();

    public DbSet<Category> Categories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MediaItem>(e =>
        {
            e.ToTable("MediaItems");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Genre).HasMaxLength(200);
            e.HasIndex(x => x.Title);

            // Поля под внешние источники (Кинопоиск)
            e.Property(x => x.ExternalId).HasMaxLength(64);
            e.Property(x => x.PosterUrl).HasMaxLength(512);
            e.Property(x => x.TrailerUrl).HasMaxLength(512);

            // Уникальность только среди записей из внешних источников:
            // демо-записи сидера с ExternalId = "" не конфликтуют между собой
            e.HasIndex(x => x.ExternalId)
                .IsUnique()
                .HasFilter("[ExternalId] IS NOT NULL AND [ExternalId] <> ''");

            e.Property(x => x.WatchLinks).HasConversion(LinksConverter, LinksComparer);
            e.Property(x => x.DownloadLinks).HasConversion(LinksConverter, LinksComparer);
        });

        modelBuilder.Entity<TrackEntry>(e =>
        {
            e.ToTable("TrackEntries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Note).HasMaxLength(2000);
            e.HasIndex(x => new { x.MediaItemId, x.Status });
        });

        // У записи трекера один MediaItem; удаление медиа сносит и его записи
        modelBuilder.Entity<TrackEntry>()
            .HasOne(x => x.MediaItem)
            .WithMany()
            .HasForeignKey(x => x.MediaItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Category>(b =>
        {
            b.HasIndex(c => c.Slug).IsUnique();
            b.HasData(
                new Category { Id = 1, Slug = "rock", Title = "Рок", TitleEn = "Rock" },
                new Category { Id = 2, Slug = "pop", Title = "Поп", TitleEn = "Pop" },
                new Category { Id = 3, Slug = "classical", Title = "Классика", TitleEn = "Classical" },
                new Category { Id = 4, Slug = "electronic", Title = "Электро", TitleEn = "Electronic" },
                new Category { Id = 5, Slug = "jazz", Title = "Джаз", TitleEn = "Jazz" },
                new Category { Id = 6, Slug = "hiphop", Title = "Хип-хоп", TitleEn = "Hip-hop" },
                new Category { Id = 7, Slug = "soundtrack", Title = "Саундтрек", TitleEn = "Soundtrack" },
                new Category { Id = 8, Slug = "action", Title = "Боевик", TitleEn = "Action" },
                new Category { Id = 9, Slug = "comedy", Title = "Комедия", TitleEn = "Comedy" },
                new Category { Id = 10, Slug = "drama", Title = "Драма", TitleEn = "Drama" },
                new Category { Id = 11, Slug = "thriller", Title = "Триллер", TitleEn = "Thriller" },
                new Category { Id = 12, Slug = "scifi", Title = "Фантастика", TitleEn = "Sci-fi" },
                new Category { Id = 13, Slug = "documentary", Title = "Документальное", TitleEn = "Documentary" },
                new Category { Id = 14, Slug = "animation", Title = "Анимация", TitleEn = "Animation" }
            );
        });
    }
}
