using MovieNight.Core.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MovieNight.Web.Services;

/// <summary>Клиент к MovieNight.Api. Все ошибки сети не всплывают выше — метод возвращает null.</summary>
public class ApiClient(HttpClient http, ILogger<ApiClient> log)
{
    public async Task<List<MediaItem>?> GetItemsAsync(
     string? search, string? type, string? sort, string? category = null)
    {
        try
        {
            var url = "api/media?";
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(search)) parts.Add("search=" + Uri.EscapeDataString(search));
            if (!string.IsNullOrWhiteSpace(type)) parts.Add("type=" + type);
            if (!string.IsNullOrWhiteSpace(sort)) parts.Add("sort=" + sort);
            if (!string.IsNullOrWhiteSpace(category)) parts.Add("category=" + Uri.EscapeDataString(category));
            url += string.Join("&", parts);

            return await http.GetFromJsonAsync<List<MediaItem>>(url);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен");
            return null;
        }
    }

    public async Task<MediaItem?> GetItemAsync(int id)
    {
        try { return await http.GetFromJsonAsync<MediaItem>("api/media/" + id); }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (item {Id})", id);
            return null;
        }
    }

    /// <returns>Item — карточка; Unreachable — Api недоступен (иначе null значит «не найдено»)</returns>
    public async Task<(MediaItem? Item, bool Unreachable)> TryGetItemAsync(int id)
    {
        try
        {
            return (await http.GetFromJsonAsync<MediaItem>("api/media/" + id), false);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return (null, false); // честное «не найдено»
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (item {Id})", id);
            return (null, true);
        }
    }

    public async Task<List<TrackEntry>?> GetTrackAsync()
    {
        try { return await http.GetFromJsonAsync<List<TrackEntry>>("api/track"); }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (track)");
            return null;
        }
    }

    public async Task<bool> AddTrackAsync(int mediaItemId, string status)
    {
        try
        {
            var resp = await http.PostAsJsonAsync("api/track", new { mediaItemId, status });
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (track add)");
            return false;
        }
    }

    /// <summary>Список категорий (жанров) из API. null — сервис недоступен.</summary>
    public async Task<List<CategoryDto>?> GetCategoriesAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<List<CategoryDto>>("api/media/categories");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>Сбор контента по слагу категории. null — сервис недоступен.</summary>
    public async Task<CollectReportDto?> CollectAsync(string slug)
    {
        try
        {
            using var resp = await http.PostAsync(
                $"api/media/collect?cat={Uri.EscapeDataString(slug)}",
                content: null);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<CollectReportDto>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    public async Task<bool> MarkAsync(int id, string status, int? score = null)
    {
        try
        {
            var url = $"api/track/{id}?status={status}" + (score is int s ? $"&score={s}" : "");
            var resp = await http.PutAsJsonAsync(url, new { status, score });
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (track update)");
            return false;
        }
    }

    public async Task<bool> RemoveAsync(int id)
    {
        try
        {
            var resp = await http.DeleteAsync("api/track/" + id);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (track remove)");
            return false;
        }
    }

    public async Task<HttpStatusCode> UploadAsync(int mediaItemId, IFormFile file)
    {
        using var content = new MultipartFormDataContent();
        await using var stream = file.OpenReadStream();
        content.Add(new StreamContent(stream), "file", file.FileName);
        content.Add(new StringContent(mediaItemId.ToString()), "mediaItemId");
        var resp = await http.PostAsync("/Media/Upload", content);
        return resp.StatusCode;
    }

    public async Task<(Stream Stream, string FileName)?> DownloadAsync(int id, string f)
    {
        var resp = await http.GetAsync($"/Media/Download/{id}?f={Uri.EscapeDataString(f)}");
        if (!resp.IsSuccessStatusCode) return null;
        var name = resp.Content.Headers.ContentDisposition?.FileNameStar
                   ?? resp.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? f;
        var stream = await resp.Content.ReadAsStreamAsync();
        return (stream, name);
    }

    /// <summary>Потоковое воспроизведение файла с поддержкой перемотки (Range).</summary>
    /// <summary>Потоковое воспроизведение с проксированием Range-заголовка (перемотка).</summary>
    public async Task<(Stream Stream, string FileName, int StatusCode, string? ContentRange)?>
        StreamAsync(int id, string f, string? range)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get,
                $"/Media/Stream/{id}?f={Uri.EscapeDataString(f)}");
            if (!string.IsNullOrEmpty(range))
                req.Headers.Range = RangeHeaderValue.Parse(range);

            var resp = await http.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return null;

            var name = resp.Content.Headers.ContentDisposition?.FileNameStar
                       ?? resp.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? f;
            var stream = await resp.Content.ReadAsStreamAsync();
            return (stream, name, (int)resp.StatusCode, resp.Content.Headers.ContentRange?.ToString());
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (stream {Id})", id);
            return null;
        }
    }

    /// <summary>Догрузить новые фильмы на стороне Api. Ошибки не всплывают выше.</summary>
    public async Task<bool> RefreshAsync(int count)
    {
        try
        {
            // ApiClient.RefreshAsync: было media/refresh, станет
            var resp = await http.PostAsync("api/media/refresh?count=" + count, content: null);

            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "API недоступен (refresh)");
            return false;
        }
    }

}
