namespace MovieNight.Api.Services;

/// <summary>Транспортная модель: данные фильма из внешнего источника в едином виде.</summary>
public record MediaInfo
{
    public required string ExternalId { get; init; }   // "kp-363"
    public string TypeKey { get; init; } = "movie";    // movie / series
    public required string Title { get; init; }
    public string MetaText { get; init; } = "";        // "2014 · фантастика, драма"
    public int Year { get; init; }
    public string Genres { get; init; } = "";
    public double Rating { get; init; }
    public string Description { get; init; } = "";
    public string? PosterUrl { get; init; }
    public string? TrailerUrl { get; init; }
    public List<(string Label, string Url)> WatchLinks { get; init; } = new();
    public List<(string Label, string Url)> DownloadLinks { get; init; } = new();
}
