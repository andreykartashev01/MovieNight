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

    private Task<int> CountOfTypeAsync(string typeKey) =>
        _db.MediaItems.CountAsync(m => m.TypeKey == typeKey);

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

    // Разбор карточки фильма общий для обоих эндпоинтов.
    // Возвращает true, если запись добавлена.
    private bool AddMovie(JsonElement f)
    {
        var title = f.TryGetProperty("nameRu", out var n) ? n.GetString() : null;
        if (string.IsNullOrWhiteSpace(title)) return false;

        // Дедуп по внешнему id — надёжнее названия
        var extId = "";
        if (f.TryGetProperty("kinopoiskId", out var kId) && kId.ValueKind != JsonValueKind.Null)
            extId = "kp-" + kId.ToString();
        if (extId != "" && _db.MediaItems.Any(m => m.ExternalId == extId)) return false;
        if (extId == "" && _db.MediaItems.Any(m => m.TypeKey == "Type_movie" && m.Title == title))
            return false;

        double? rating = null;
        if (f.TryGetProperty("ratingKinopoisk", out var r) &&
            double.TryParse(r.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var rv))
            rating = rv;

        _db.MediaItems.Add(new MediaItem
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
        });
        return true;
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
