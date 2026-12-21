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

            e.Property(x => x.WatchLinks).HasConversion(LinksConverter);
            e.Property(x => x.DownloadLinks).HasConversion(LinksConverter);
        });

        modelBuilder.Entity<TrackEntry>(e =>
        {
            e.ToTable("TrackEntries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Note).HasMaxLength(2000);
        });
    }
}
