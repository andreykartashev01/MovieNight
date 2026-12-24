using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;

namespace MovieNight.Api.Services;

/// <summary>Достаёт ссылку на трейлер (youtube embed) по kp-идентификатору через kinopoisk.dev. Ошибки и отсутствие трейлера — возвращает null.</summary>
public class KinopoiskService(HttpClient http, IConfiguration cfg, IMemoryCache cache)
{
    public async Task<string?> GetTrailerEmbedAsync(string? externalId)
    {
        if (externalId?.StartsWith("kp-", StringComparison.OrdinalIgnoreCase) != true)
            return null;

        var kpId = externalId[3..];
        if (cache.TryGetValue(kpId, out string? cached)) return cached;

        var token = cfg["Kinopoisk:Token"];
        if (string.IsNullOrEmpty(token)) return null;

        MovieDto? data;
        try
        {
            data = await http.GetFromJsonAsync<MovieDto>(
                $"https://api.kinopoisk.dev/v1.4/movie/{kpId}?token={token}");
        }
        catch (Exception)
        {
            return null; // сеть, лимит запросов, нет трейлера — тихо отдаём null
        }

        var raw = data?.Videos?.Trailers?
            .FirstOrDefault(t => t.Url is not null)?.Url;
        if (string.IsNullOrEmpty(raw)) return null;

        // API возвращает и embed-ссылку, и watch?v= — приводим к embed-формату
        var url = raw.Contains("youtube.com/watch")
            ? "https://www.youtube.com/embed/" + raw.Split("v=")[1].Split('&')[0]
            : raw;

        cache.Set(kpId, url, TimeSpan.FromHours(24));
        return url;
    }
}

// Дто — только нужные поля ответа kinopoisk.dev
public record MovieDto(VideosDto? Videos);
public record VideosDto(List<TrailerDto>? Trailers);
public record TrailerDto(string? Type, string? Url);
