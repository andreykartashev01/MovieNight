using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Core.Models;
using System.Text.Json;

namespace MovieNight.Api.Services;

public class SeedService
{
    private readonly AppDbContext _db;
    private readonly HttpClient _http;
    private readonly string _kpKey;
    public SeedService(AppDbContext db, IHttpClientFactory factory, IConfiguration cfg)
    {
        _db = db;
        _http = factory.CreateClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("MovieNight/0.1 (seed)");
        _kpKey = cfg["Seed:KinopoiskApiKey"] ?? "";
    }

    public async Task SeedIfEmptyAsync()
    {
        await SeedMoviesAsync(50);
        await SeedMusicAsync(50);
        await SeedClipsAsync(30);
        await _db.SaveChangesAsync();
    }

    /// <summary>Догрузить ещё N новых фильмов (вызов из /Media/refresh).</summary>
    public async Task<int> RefreshNewMoviesAsync(int target = 50)
    {
        if (_kpKey == "") return 0;

        var added = 0;
        for (var page = 1; page <= 10 && added < target; page++)
        {
            var req = new HttpRequestMessage(HttpMethod.Get,
                $"https://kinopoiskapiunofficial.tech/api/v2.2/films" +
                $"?order=YEAR&type=FILM&ratingFrom=6&yearFrom={DateTime.Now.Year - 2}&page={page}");
            req.Headers.Add("X-API-KEY", _kpKey);

            var resp = await _http.SendAsync(req);
            if (!resp.IsSuccessStatusCode) break;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            foreach (var f in doc.RootElement.GetProperty("items").EnumerateArray())
            {
                if (AddMovie(f)) added++;
                if (added >= target) break;
            }
            await Task.Delay(600);   // бережём бесплатный лимит
        }
        await _db.SaveChangesAsync();
        return added;
    }

    /// <summary>Сбор контента по slug категории. Дедуп по ExternalId и по паре (тип, название).</summary>
    public async Task<CollectReportDto> CollectByCategoryAsync(string slug)
    {
        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Slug == slug);
        if (cat is null) return new(0, 0, 0);

        var fetched = await FetchByGenreAsync(slug);

        // дедуп: по внешнему Id и по паре (тип, название) — на случай карточек без Id
        var existingExt = await _db.MediaItems
            .Where(m => m.ExternalId != null)
            .Select(m => m.ExternalId!)
            .ToHashSetAsync();
        var existingPairs = (await _db.MediaItems
                .Select(m => new { m.TypeKey, m.Title })
                .ToListAsync())
            .Select(p => (p.TypeKey, p.Title))
            .ToHashSet();

        int added = 0, skipped = 0;
        foreach (var item in fetched)
        {
            var dupByExt = item.ExternalId is not null && existingExt.Contains(item.ExternalId);
            var dupByTitle = existingPairs.Contains((item.TypeKey, item.Title));
            if (dupByExt || dupByTitle) { skipped++; continue; }

            // жанр из источника → наши слаги + сама категория сбора
            var slugs = new List<string> { slug };
            slugs.AddRange(GenreMapper.Map(item.Genre));
            item.Categories = await _db.Categories
                .Where(c => slugs.Distinct().Contains(c.Slug))
                .ToListAsync();

            _db.MediaItems.Add(item);
            if (item.ExternalId is not null) existingExt.Add(item.ExternalId);
            existingPairs.Add((item.TypeKey, item.Title));
            added++;
        }
        await _db.SaveChangesAsync();
        return new(fetched.Count, added, skipped);
    }

    private Task<int> CountOfTypeAsync(string typeKey) =>
        _db.MediaItems.CountAsync(m => m.TypeKey == typeKey);

    // ---------- СБОР ПО КАТЕГОРИИ ----------

    // Слаг → запросы по источникам: жанр Кинопоиска / поисковый запрос Wikimedia / запрос Rutube
    private static readonly Dictionary<string, (string? Kp, string? Wm, string? Rt)> GenreSources = new()
    {
        ["rock"] = (null, "rock music", "rock music video"),
        ["pop"] = (null, "pop music", "pop music video"),
        ["classical"] = (null, "classical music", "classical music video"),
        ["electronic"] = (null, "electronic music", "electronic music video"),
        ["jazz"] = (null, "jazz", "jazz music video"),
        ["hiphop"] = (null, "hip hop music", "hip hop music video"),
        ["soundtrack"] = (null, "film soundtrack", "soundtrack music video"),
        ["action"] = ("боевик", null, null),
        ["comedy"] = ("комедия", null, null),
        ["drama"] = ("драма", null, null),
        ["thriller"] = ("триллер", null, null),
        ["scifi"] = ("фантастика", null, null),
        ["documentary"] = ("документальный", null, "documentary music video"),
        ["animation"] = ("мультфильм", null, null),
        ["fantasy"] = ("фэнтези", null, null),
        ["horror"] = ("ужасы", null, null),
    };

    /// <summary>Обход всех источников по слагу жанра.</summary>
    private async Task<List<MediaItem>> FetchByGenreAsync(string slug)
    {
        if (!GenreSources.TryGetValue(slug, out var src)) return [];

        var result = new List<MediaItem>();
        try
        {
            if (src.Kp is not null) result.AddRange(await FetchMoviesByGenreAsync(src.Kp));
            if (src.Wm is not null) result.AddRange(await FetchMusicByGenreAsync(src.Wm));
            if (src.Rt is not null) result.AddRange(await FetchClipsByGenreAsync(src.Rt));
        }
        catch { /* сеть подвела — вернём что успели */ }
        return result;
    }

    // Кинопоиск: жанр — числовой Id из справочника /films/filters, поэтому два запроса
    private async Task<List<MediaItem>> FetchMoviesByGenreAsync(string kpGenreName, int target = 20)
    {
        var list = new List<MediaItem>();
        if (_kpKey == "") return list;

        var req = new HttpRequestMessage(HttpMethod.Get,
            "https://kinopoiskapiunofficial.tech/api/v2.2/films/filters");
        req.Headers.Add("X-API-KEY", _kpKey);
        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode) return list;

        int? genreId = null;
        using (var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()))
        {
            foreach (var g in doc.RootElement.GetProperty("genres").EnumerateArray())
            {
                if (string.Equals(g.GetProperty("genre").GetString(), kpGenreName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    genreId = g.GetProperty("id").GetInt32();
                    break;
                }
            }
        }
        if (genreId is null) return list;

        await Task.Delay(600);
        var req2 = new HttpRequestMessage(HttpMethod.Get,
            $"https://kinopoiskapiunofficial.tech/api/v2.2/films" +
            $"?genres={genreId}&order=RATING&type=FILM&ratingFrom=6&page=1");
        req2.Headers.Add("X-API-KEY", _kpKey);
        var resp2 = await _http.SendAsync(req2);
        if (!resp2.IsSuccessStatusCode) return list;

        using var doc2 = JsonDocument.Parse(await resp2.Content.ReadAsStringAsync());
        foreach (var f in doc2.RootElement.GetProperty("items").EnumerateArray())
        {
            if (list.Count >= target) break;
            if (BuildMovie(f) is { } item) list.Add(item);
        }
        return list;
    }

    // Wikimedia Commons: тот же запрос, что в сидере, но с произвольным термином
    private async Task<List<MediaItem>> FetchMusicByGenreAsync(string term, int target = 20)
    {
        var list = new List<MediaItem>();

        var url = "https://commons.wikimedia.org/w/api.php?action=query&format=json" +
                  "&generator=search&gsrnamespace=6" +
                  $"&gsrsearch={Uri.EscapeDataString($"filetype:audio {term}")}" +
                  "&gsrlimit=20&prop=imageinfo&iiprop=url|mime";

        var resp = await _http.GetAsync(url);
        if (!resp.IsSuccessStatusCode) return list;

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        if (!doc.RootElement.TryGetProperty("query", out var query)) return list;
        if (!query.TryGetProperty("pages", out var pages)) return list;

        foreach (var p in pages.EnumerateObject())
        {
            if (list.Count >= target) break;
            var pageObj = p.Value;
            if (!pageObj.TryGetProperty("imageinfo", out var info) ||
                info.GetArrayLength() == 0) continue;

            var url0 = info[0].GetProperty("url").GetString() ?? "";
            var mime = info[0].GetProperty("mime").GetString() ?? "";
            if (mime != "audio/mpeg" && mime != "audio/ogg" &&
                mime != "audio/x-flac" && mime != "audio/wav") continue;

            var rawTitle = pageObj.GetProperty("title").GetString() ?? "";
            var title = rawTitle.Replace("File:", "").Replace('_', ' ');
            var dot = title.LastIndexOf('.');
            if (dot > 0) title = title[..dot];
            if (string.IsNullOrWhiteSpace(title)) continue;

            // стабильный внешний Id из URL файла
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256
                .HashData(System.Text.Encoding.UTF8.GetBytes(url0)))[..16];

            list.Add(new MediaItem
            {
                TypeKey = "Type_music",
                Title = title,
                ExternalId = "wm-" + hash,
                Description = "Свободная лицензия (Wikimedia Commons)",
                DownloadLinks = new Dictionary<string, string> { ["Audio"] = url0 },
            });
        }
        return list;
    }

    // Rutube: зеркально сиду, но с произвольным запросом и ExternalId
    private async Task<List<MediaItem>> FetchClipsByGenreAsync(string query, int target = 20)
    {
        var list = new List<MediaItem>();

        var url = "https://rutube.ru/api/search/video/" +
                  $"?query={Uri.EscapeDataString(query)}&page=1";
        var resp = await _http.GetAsync(url);
        if (!resp.IsSuccessStatusCode) return list;

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        if (!doc.RootElement.TryGetProperty("results", out var results)) return list;

        foreach (var v in results.EnumerateArray())
        {
            if (list.Count >= target) break;
            var id = v.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            var title = v.TryGetProperty("title", out var tEl) ? tEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) continue;

            list.Add(new MediaItem
            {
                TypeKey = "Type_video",
                Title = title,
                ExternalId = "rt-" + id,
                PosterUrl = v.TryGetProperty("picture_url", out var pEl)
                    ? pEl.GetString() : null,
                PlayerUrl = $"https://rutube.ru/play/embed/{id}",
            });
        }
        return list;
    }

    // ---------- ФИЛЬМЫ: Кинопоиск ----------
    private async Task SeedMoviesAsync(int target)
    {
        if (_kpKey == "" || await CountOfTypeAsync("Type_movie") >= target) return;

        for (var page = 1; page <= 3; page++)
        {
            var req = new HttpRequestMessage(HttpMethod.Get,
                $"https://kinopoiskapiunofficial.tech/api/v2.2/films/top?type=TOP_250_BEST_FILMS&page={page}");
            req.Headers.Add("X-API-KEY", _kpKey);

            var resp = await _http.SendAsync(req);
            if (!resp.IsSuccessStatusCode) break;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            foreach (var f in doc.RootElement.GetProperty("items").EnumerateArray())
                AddMovie(f);

            await Task.Delay(600);
        }
    }

    private bool AddMovie(JsonElement f)
    {
        var item = BuildMovie(f);
        if (item is null) return false;
        _db.MediaItems.Add(item);
        return true;
    }

    // Разбор карточки фильма: общий для сида и сбора.
    // Возвращает готовую карточку или null (дубликат / без названия).
    private MediaItem? BuildMovie(JsonElement f)
    {
        var title = f.TryGetProperty("nameRu", out var n) ? n.GetString() : null;
        if (string.IsNullOrWhiteSpace(title)) return null;

        // Дедуп по внешнему id — надёжнее названия
        var extId = "";
        if (f.TryGetProperty("kinopoiskId", out var kId) && kId.ValueKind != JsonValueKind.Null)
            extId = "kp-" + kId.ToString();
        if (extId != "" && _db.MediaItems.Any(m => m.ExternalId == extId)) return null;
        if (extId == "" && _db.MediaItems.Any(m => m.TypeKey == "Type_movie" && m.Title == title))
            return null;

        double? rating = null;
        if (f.TryGetProperty("ratingKinopoisk", out var r) &&
            double.TryParse(r.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var rv))
            rating = rv;

        return new MediaItem
        {
            TypeKey = "Type_movie",
            Title = title,
            ExternalId = extId == "" ? null : extId,
            Year = f.TryGetProperty("year", out var y) && y.ValueKind == JsonValueKind.Number
                ? y.GetInt32() : null,
            Genre = string.Join(", ", f.GetProperty("genres").EnumerateArray()
                         .Select(g => g.TryGetProperty("genre", out var gg)
                             ? gg.GetString() ?? "" : "")),
            Description = f.TryGetProperty("description", out var d) ? d.GetString() : null,
            Rating = rating,
            PosterUrl = f.TryGetProperty("posterUrlPreview", out var p) ? p.GetString() : null,
        };
    }

    // ---------- МУЗЫКА: Wikimedia Commons ----------
    // Без ключа. Прямые ссылки на mp3/ogg/flac — играбельно и скачиваемо.
    private async Task SeedMusicAsync(int target)
    {
        if (await CountOfTypeAsync("Type_music") >= target) return;

        var terms = new[] { "classical music", "folk music", "jazz", "electronic music" };
        foreach (var term in terms)
        {
            var url = "https://commons.wikimedia.org/w/api.php?action=query&format=json" +
                      "&generator=search&gsrnamespace=6" +
                      $"&gsrsearch={Uri.EscapeDataString($"filetype:audio {term}")}" +
                      "&gsrlimit=20&prop=imageinfo&iiprop=url|mime";

            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) continue;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (!doc.RootElement.TryGetProperty("query", out var query)) continue;
            if (!query.TryGetProperty("pages", out var pages)) continue;

            foreach (var p in pages.EnumerateObject())
            {
                var pageObj = p.Value;
                if (!pageObj.TryGetProperty("imageinfo", out var info) ||
                    info.GetArrayLength() == 0) continue;

                var url0 = info[0].GetProperty("url").GetString() ?? "";
                var mime = info[0].GetProperty("mime").GetString() ?? "";
                if (mime != "audio/mpeg" && mime != "audio/ogg" &&
                    mime != "audio/x-flac" && mime != "audio/wav") continue;

                // "File:Bach - Suite No. 1.ogg" → "Bach - Suite No. 1"
                var rawTitle = pageObj.GetProperty("title").GetString() ?? "";
                var title = rawTitle.Replace("File:", "").Replace('_', ' ');
                var dot = title.LastIndexOf('.');
                if (dot > 0) title = title[..dot];
                if (string.IsNullOrWhiteSpace(title) ||
                    _db.MediaItems.Any(m => m.TypeKey == "Type_music" && m.Title == title)) continue;

                _db.MediaItems.Add(new MediaItem
                {
                    TypeKey = "Type_music",
                    Title = title,
                    Description = "Свободная лицензия (Wikimedia Commons)",
                    // Обложек нет — сработает фолбэк из site.js
                    DownloadLinks = new Dictionary<string, string>
                    {
                        // Одна ссылка и для ▶ воспроизведения, и для ⬇ скачивания
                        ["Audio"] = url0
                    },
                });
            }
            await Task.Delay(400);
        }
    }

    // ---------- КЛИПЫ: Rutube ----------
    // Публичный API без ключа; воспроизведение — через официальный embed.
    private async Task SeedClipsAsync(int target)
    {
        if (await CountOfTypeAsync("Type_video") >= target) return;

        for (var page = 1; page <= 3; page++)
        {
            var url = $"https://rutube.ru/api/search/video/?query=music%20video&page={page}";
            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) continue;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (!doc.RootElement.TryGetProperty("results", out var results)) continue;

            foreach (var v in results.EnumerateArray())
            {
                var id = v.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
                var title = v.TryGetProperty("title", out var tEl) ? tEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) continue;
                if (_db.MediaItems.Any(m => m.TypeKey == "Type_video" && m.Title == title)) continue;

                _db.MediaItems.Add(new MediaItem
                {
                    TypeKey = "Type_video",
                    Title = title,
                    PosterUrl = v.TryGetProperty("picture_url", out var pEl)
                        ? pEl.GetString() : null,
                    PlayerUrl = $"https://rutube.ru/play/embed/{id}",
                    // DownloadLinks остаётся пустым — прямых файлов нет, кнопка ⬇ не покажется
                });
            }
            await Task.Delay(400);
        }
    }
}
