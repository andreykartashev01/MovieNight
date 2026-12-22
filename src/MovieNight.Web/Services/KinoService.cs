using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace MovieNight.Web.Services;

public class KinoService
{
    private const string Base = "https://api.poiskkino.dev";

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public KinoService(HttpClient http, IConfiguration cfg, IMemoryCache cache)
    {
        _http = http;
        _cache = cache;
        var key = cfg["KINO:ApiKey"]
            ?? throw new InvalidOperationException("KINO:ApiKey не задан в appsettings.json");
        _http.DefaultRequestHeaders.Add("X-API-KEY", key);
    }

    // ---------- Публичные методы ----------

    /// <summary>Поиск фильмов по названию (живой запрос, v1.5: /movie/search?query=...).</summary>
    public async Task<List<MediaInfo>> SearchAsync(string query, CancellationToken ct = default)
    {
        var cacheKey = $"kino:search:{query.ToLowerInvariant()}";
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);
            var url = $"{Base}/v1.5/movie/search?query={Uri.EscapeDataString(query)}&limit=20"
                    + "&selectFields=id&selectFields=name&selectFields=alternativeName&selectFields=year"
                    + "&selectFields=poster&selectFields=genres&selectFields=rating&selectFields=description"
                    + "&selectFields=isSeries";
            var resp = await GetAsync<KinoListResponse>(url, ct);
            return resp?.Docs?.Select(Map).ToList() ?? new List<MediaInfo>();
        }) ?? new List<MediaInfo>();
    }

    /// <summary>Высокооцененные фильмы — наполнение каталога и главной.</summary>
    public async Task<List<MediaInfo>> PopularAsync(int limit = 50, CancellationToken ct = default)
    {
        var cacheKey = $"kino:popular:{limit}";
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);
            // Топ по оценке Кинопоиска, только с постерами и описанием
            var url = $"{Base}/v1.5/movie?rating.kp=8-10&notNullFields=poster.url&notNullFields=description"
                    + $"&sortField=rating.kp&sortType=-1&limit={limit}&page=1"
                    + "&selectFields=id&selectFields=name&selectFields=alternativeName&selectFields=year"
                    + "&selectFields=poster&selectFields=genres&selectFields=rating&selectFields=description"
                    + "&selectFields=isSeries";
            var resp = await GetAsync<KinoListResponse>(url, ct);
            return resp?.Docs?.Select(Map).ToList() ?? new List<MediaInfo>();
        }) ?? new List<MediaInfo>();
    }

    /// <summary>Полная карточка фильма по внешнему id вида "kp-123".</summary>
    public async Task<MediaInfo?> GetByIdAsync(string externalId, CancellationToken ct = default)
    {
        if (!externalId.StartsWith("kp-")) return null;
        var id = externalId["kp-".Length..];

        return await _cache.GetOrCreateAsync($"kino:details:{id}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            var url = $"{Base}/v1.5/movie/{id}"
                    + "?selectFields=id&selectFields=name&selectFields=alternativeName&selectFields=year"
                    + "&selectFields=poster&selectFields=genres&selectFields=rating&selectFields=description"
                    + "&selectFields=isSeries&selectFields=videos";
            var m = await GetAsync<KinoMovie>(url, ct);
            return m is null ? null : MapDetails(m);
        });
    }

    // ---------- Маппинг ----------

    private static MediaInfo Map(KinoMovie m)
    {
        var genres = m.Genres?.Select(g => g.Name).Where(n => !string.IsNullOrEmpty(n)).Take(3)
                     ?? Enumerable.Empty<string>();
        var rating = m.Rating?.Kp is > 0 ? m.Rating.Kp.Value.ToString("0.0") : "—";
        return new MediaInfo
        {
            ExternalId = $"kp-{m.Id}",
            TypeKey = m.IsSeries == true ? "series" : "movie",
            Title = string.IsNullOrWhiteSpace(m.Name) ? (m.AlternativeName ?? "Без названия") : m.Name,
            MetaText = string.Join(" · ",
                new[] { m.Year?.ToString() ?? "", string.Join(", ", genres) }.Where(s => s != "")),
            RatingText = rating,
            Description = m.Description ?? "",
            PosterUrl = m.Poster?.Url
        };
    }

    private static MediaInfo MapDetails(KinoMovie m)
    {
        var info = Map(m);
        var links = new List<(string, string)>
        {
            ("Страница на Кинопоиске", $"https://www.kinopoisk.ru/film/{m.Id}/"),
            ("Искать трейлер на YouTube",
                $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(info.Title + " трейлер")}")
        };

        var trailerUrl = m.Videos?.Trailers?
            .FirstOrDefault(t => !string.IsNullOrEmpty(t.Url) && t.Url.EndsWith(".mp4"))?.Url;
        if (trailerUrl is not null)
            links.Insert(0, ("Трейлер (mp4)", trailerUrl));

        return info with
        {
            WatchLinks = links,
            TrailerUrl = trailerUrl
        };
    }

    // ---------- HTTP ----------

    private async Task<T?> GetAsync<T>(string url, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync(url, ct);
            resp.EnsureSuccessStatusCode();
            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            return await JsonSerializer.DeserializeAsync<T>(stream, Json, ct);
        }
        catch (HttpRequestException)
        {
            return default; // сеть недоступна — контроллер покажет Service_Unavailable
        }
    }

    // ---------- DTO ----------

    private sealed class KinoListResponse
    {
        [JsonPropertyName("docs")] public List<KinoMovie>? Docs { get; set; }
    }

    private sealed class KinoMovie
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("alternativeName")] public string? AlternativeName { get; set; }
        [JsonPropertyName("year")] public int? Year { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("isSeries")] public bool? IsSeries { get; set; }

        [JsonPropertyName("rating")] public KinoRating? Rating { get; set; }
        [JsonPropertyName("poster")] public KinoPoster? Poster { get; set; }
        [JsonPropertyName("genres")] public List<KinoGenre>? Genres { get; set; }
        [JsonPropertyName("videos")] public KinoVideos? Videos { get; set; }
    }

    private sealed class KinoRating
    {
        [JsonPropertyName("kp")] public double? Kp { get; set; }
        [JsonPropertyName("imdb")] public double? Imdb { get; set; }
    }

    private sealed class KinoPoster
    {
        [JsonPropertyName("url")] public string? Url { get; set; }
    }

    private sealed class KinoGenre
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
    }

    private sealed class KinoVideos
    {
        [JsonPropertyName("trailers")] public List<KinoTrailer>? Trailers { get; set; }
    }

    private sealed class KinoTrailer
    {
        [JsonPropertyName("url")] public string? Url { get; set; }
    }
}
