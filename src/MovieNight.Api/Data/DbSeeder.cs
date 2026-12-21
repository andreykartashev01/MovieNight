using Microsoft.EntityFrameworkCore;
using MovieNight.Core.Models;

namespace MovieNight.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.MediaItems.AnyAsync()) return;

        db.MediaItems.AddRange(
            new MediaItem { Title = "Интерстеллар", Type = "movie", Year = 2014, Rating = 8.6, Genre = "фантастика",
                Description = "Земля умирает, и группа исследователей отправляется через червоточину искать новый дом человечества.",
                WatchLinks = new() { ["Netflix"] = "https://www.netflix.com", ["Kinopoisk"] = "https://hd.kinopoisk.ru" } },
            new MediaItem { Title = "Тьма", Type = "movie", Year = 2017, Rating = 8.7, Genre = "сериал, триллер",
                Description = "Немецкий сериал о маленьком городке, где исчезают дети, а время ведёт себя подозрительно.",
                WatchLinks = new() { ["Netflix"] = "https://www.netflix.com" } },
            new MediaItem { Title = "Hans Zimmer — Time (Inception OST)", Type = "music", Year = 2010, Rating = 9.1, Genre = "саундтрек",
                Description = "Минималистичный шедевр из финала «Начала» — идеальный вечерний вайб.",
                DownloadLinks = new() { ["MP3 (архив)"] = "https://example.com/zimmer-time.mp3" } },
            new MediaItem { Title = "Daft Punk — Get Lucky", Type = "video", Year = 2013, Rating = 8.3, Genre = "клип",
                Description = "Легендарный клип с Фарреллом Уильямсом и Найлом Роджерсом.",
                WatchLinks = new() { ["YouTube"] = "https://www.youtube.com/watch?v=5NV6Rdv1a3I" } },
            new MediaItem { Title = "Она", Type = "movie", Year = 2013, Rating = 8.0, Genre = "драма",
                Description = "Писатель влюбляется в голос операционной системы. Меланхолично и очень красиво.",
                WatchLinks = new() { ["Kinopoisk"] = "https://hd.kinopoisk.ru" } },
            new MediaItem { Title = "Kavinsky — Nightcall", Type = "music", Year = 2010, Rating = 8.8, Genre = "синтвейв",
                Description = "Тот самый трек из «Драйва». Ночной город, неон и педаль газа.",
                DownloadLinks = new() { ["MP3 (архив)"] = "https://example.com/kavinsky-nightcall.mp3" } });

        await db.SaveChangesAsync();
    }
}
