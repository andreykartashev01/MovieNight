namespace MovieNight.Web.Services;

public record MediaInfo
{
    public required string ExternalId { get; init; }   // "kp-363" — id в стороннем источнике
    public string TypeKey { get; init; } = "movie";    // movie / series / music / video
    public required string Title { get; init; }        // название
    public string MetaText { get; init; } = "";        // "2014 · фантастика, драма" — строчка под названием
    public string RatingText { get; init; } = "";      // "8.6" — для звезды в карточке
    public string Description { get; init; } = "";     // описание
    public string? PosterUrl { get; init; }            // ссылка на постер
    public string? TrailerUrl { get; init; }           // mp4-трейлер, если есть
    public List<(string Label, string Url)> WatchLinks { get; init; } = new();    // «где смотреть»
    public List<(string Label, string Url)> DownloadLinks { get; init; } = new(); // прочие ссылки
}
