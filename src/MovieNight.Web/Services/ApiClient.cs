using System.Net.Http.Json;
using MovieNight.Core.Models;

namespace MovieNight.Web.Services;

/// <summary>Клиент к MovieNight.Api. Все ошибки сети не всплывают выше — метод возвращает null.</summary>
public class ApiClient(HttpClient http, ILogger<ApiClient> log)
{
    public async Task<List<MediaItem>?> GetItemsAsync(string? search, string? type, string? sort)
    {
        try
        {
            var url = "api/media?";
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(search)) parts.Add("search=" + Uri.EscapeDataString(search));
            if (!string.IsNullOrWhiteSpace(type)) parts.Add("type=" + type);
            if (!string.IsNullOrWhiteSpace(sort)) parts.Add("sort=" + sort);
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
}
