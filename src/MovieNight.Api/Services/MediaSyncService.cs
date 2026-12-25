using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Core.Models;

namespace MovieNight.Api.Services;

/// <summary>Складывает MediaInfo из внешних источников в каталог БД.</summary>
public class MediaSyncService(AppDbContext db)
{
    /// <summary>Наполнить каталог популярным с Кинопоиска. Возвращает число обработанных записей.</summary>
    public async Task<int> SyncPopularAsync(KinoService kino, int limit = 50)
    {
        var popular = await kino.PopularAsync(limit);
        return await UpsertAsync(popular);
    }

    public async Task<int> UpsertAsync(IEnumerable<MediaInfo> items)
    {
        var count = 0;
        foreach (var info in items)
        {
            var entity = await db.MediaItems.FirstOrDefaultAsync(m => m.ExternalId == info.ExternalId);
            if (entity is null)
            {
                entity = new MediaItem { ExternalId = info.ExternalId };
                db.MediaItems.Add(entity);
            }

            entity.TypeKey = ToTypeKey(info.TypeKey);
            entity.Title = info.Title;
            entity.Year = info.Year;
            entity.Rating = info.Rating;
            entity.Genre = info.Genres;
            entity.Description = info.Description;
            entity.PosterUrl = info.PosterUrl;
            entity.TrailerUrl = info.TrailerUrl;
            entity.WatchLinks = info.WatchLinks.ToDictionary(l => l.Label, l => l.Url);
            entity.DownloadLinks = info.DownloadLinks.ToDictionary(l => l.Label, l => l.Url);
            count++;
        }
        await db.SaveChangesAsync();
        return count;
    }

    /// <summary>Приводит тип из внешнего источника к формату "Type_movie" | "Type_series" | "Type_music" | "Type_video".</summary>
    private static string ToTypeKey(string? raw)
    {
        var t = (raw ?? "").Trim().ToLowerInvariant();
        if (t.StartsWith("Type_")) t = t[5..];
        return t switch
        {
            "series" or "tv" or "сериал" => "Type_series",
            "music" or "track" or "album" => "Type_music",
            "video" or "clip" => "Type_video",
            _ => "Type_movie"
        };
    }
}
