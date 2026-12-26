using Microsoft.EntityFrameworkCore;
using MovieNight.Core.Models;

namespace MovieNight.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.MigrateAsync();

        await SeedCategoriesAsync(db);   // <-- справочник жанров: раньше всего

        await SeedCatalogAsync(db);
        await SeedMusicAsync(db);
    }


    /// <summary>Стартовые фильмы и клипы — если их ещё нет.</summary>
    private static async Task SeedCatalogAsync(AppDbContext db)
    {
        if (await db.MediaItems.AnyAsync(m => m.TypeKey != "Type_music")) return;

        db.MediaItems.AddRange(
    
    new MediaItem
    {
        Title = "Daft Punk — Get Lucky",
        TypeKey = "Type_video",
        Year = 2013,
        Rating = 8.3,
        Genre = "клип",
        Description = "Легендарный клип с Фарреллом Уильямсом и Найлом Роджерсом.",
        PlayerUrl = "https://www.youtube.com/embed/5NV6Rdv1a3I"
    },
    new MediaItem
    {
        Title = "PSY — Gangnam Style",
        TypeKey = "Type_video",
        Year = 2012,
        Rating = 8.0,
        Genre = "клип",
        Description = "Самый узнаваемый клип 2010-х. Танец, который заучил весь мир.",
        PlayerUrl = "https://www.youtube.com/embed/9bZkp7q19f0"
    },
    new MediaItem
    {
        Title = "Luis Fonsi — Despacito",
        TypeKey = "Type_video",
        Year = 2017,
        Rating = 8.4,
        Genre = "клип",
        Description = "Рекордсмен YouTube по просмотром и самый летний хит десятилетия.",
        PlayerUrl = "https://www.youtube.com/embed/kJQP7kiw5Fk"
    },
    new MediaItem
    {
        Title = "The Weeknd — Blinding Lights",
        TypeKey = "Type_video",
        Year = 2020,
        Rating = 8.6,
        Genre = "клип",
        Description = "Синтвейв-возрождение в чистом виде: неон, скорость, ретро-фильм.",
        PlayerUrl = "https://www.youtube.com/embed/4NRXx6U8ABQ"
    },
    new MediaItem
    {
        Title = "a-ha — Take On Me",
        TypeKey = "Type_video",
        Year = 1985,
        Rating = 8.8,
        Genre = "клип",
        Description = "Классика с легендарной карандашной анимацией — один из главных клипов в истории.",
        PlayerUrl = "https://www.youtube.com/embed/djV11Xbc914"
    });

        await db.SaveChangesAsync();      
    }

    /// <summary>Демо-музыка для плейлиста: открытые тестовые MP3 SoundHelix, реально играют в <audio>.</summary>
    private static readonly (string Title, string Genre, int Year, string Url)[] MusicSeed =
    {
        ("Neon Drift",     "Электроника", 2023, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-1.mp3"),
        ("Midnight Synth", "Электроника", 2022, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-2.mp3"),
        ("Paper Rockets",  "Инди",        2021, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-3.mp3"),
        ("Slow Circuitry", "Эмбиент",     2020, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-4.mp3"),
        ("Analog Dreams",  "Эмбиент",     2022, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-5.mp3"),
        ("Groove Machine", "Техно",       2023, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-6.mp3"),
        ("Static Bloom",   "Техно",       2021, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-7.mp3"),
        ("Aurora Loop",    "Электроника", 2024, "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-8.mp3"),
    };

    private static async Task SeedMusicAsync(AppDbContext db)
    {
        if (await db.MediaItems.AnyAsync(m => m.TypeKey == "Type_music")) return;

        db.MediaItems.AddRange(MusicSeed.Select((t, i) => new MediaItem
        {
            ExternalId = $"local-music-{i + 1}",
            TypeKey = "Type_music",
            Title = t.Title,
            Genre = t.Genre,
            Year = t.Year,
            Description = "Демо-трек: открытый тестовый MP3. Плейлист играет его как обычный файл, подмена — позже.",
            Rating = 7 + (i % 3),
            FileUrl = t.Url,
            CreatedAt = DateTime.UtcNow
        }));

        await db.SaveChangesAsync();
    }

    /// <summary>Справочник жанров: сажаем при каждом старте, если слага ещё нет.</summary>
    private static readonly (string Slug, string Title, string TitleEn)[] CategorySeed =
    {
    ("comedy",    "Комедия",     "Comedy"),
    ("drama",     "Драма",       "Drama"),
    ("action",    "Боевик",      "Action"),
    ("scifi",     "Фантастика",  "Sci-Fi"),
    ("horror",    "Ужасы",       "Horror"),
    ("animation", "Анимация",    "Animation"),
    ("documentary", "Документальное", "Documentary"),
    ("rock",      "Рок",         "Rock"),
    ("pop",       "Поп",         "Pop"),
    ("electronic","Электронная", "Electronic"),
    ("soundtrack","Саундтрек",   "Soundtrack"),
};

    private static async Task SeedCategoriesAsync(AppDbContext db)
    {
        var existing = await db.Categories.Select(c => c.Slug).ToListAsync();
        foreach (var (slug, title, titleEn) in CategorySeed)
        {
            if (existing.Contains(slug)) continue;
            db.Categories.Add(new Category { Slug = slug, Title = title, TitleEn = titleEn });
        }
        await db.SaveChangesAsync();
    }

}
