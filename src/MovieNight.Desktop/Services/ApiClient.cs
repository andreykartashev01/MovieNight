using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace MovieNight.Desktop.Services;

/// <summary>Упрощённая модель для десктопа (только то, что показываем).</summary>
public class CatalogItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "movie";
    public int Year { get; set; }
    public double Rating { get; set; }
    public string Genre { get; set; } = "";
    public string Description { get; set; } = "";

    [JsonIgnore] public string TypeLabel => Type switch { "movie" => "Фильм", "music" => "Музыка", _ => "Клип" };
    [JsonIgnore] public string Meta => $"{Year} · {Genre} · ★ {Rating:0.0}";
}

public class ApiClient(string baseUrl)
{
    private readonly HttpClient http = new() { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };

    public async Task<List<CatalogItem>?> GetItemsAsync()
    {
        try { return await http.GetFromJsonAsync<List<CatalogItem>>("api/media"); }
        catch { return null; }
    }
}
