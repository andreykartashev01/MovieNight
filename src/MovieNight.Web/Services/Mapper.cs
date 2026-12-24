using MovieNight.Core.Models;
using MovieNight.Web.Models;

namespace MovieNight.Web.Services;

/// <summary>Готовит view-модели: во вьюхах не остаётся ни строчки логики.</summary>
public static class Mapper
{
        
    public static CardVM ToCard(MediaItem m) => new()
    {
        Id = m.Id,
        Title = m.Title,
        TypeKey = "Type_" + Cap(NormalizeType(m.Type)),    
        MetaText = $"{m.Year} · {m.Genre}",
        RatingText = m.Rating.ToString("0.0"),
        ShortDescription = FirstSentence(m.Description),
        DetailsUrl = "/Catalog/Details/" + m.Id,
        PosterUrl = m.PosterUrl
    };

    public static DetailsVM ToDetails(MediaItem m)
    {
        var links = m.WatchLinks
            .Select(kv => new LinkVM { Label = kv.Key, Url = kv.Value })
            .ToList();

        if (m.ExternalId?.StartsWith("kp-", StringComparison.OrdinalIgnoreCase) == true)
            links.Add(new LinkVM
            {
                Label = "Кинопоиск",
                Url = $"https://www.kinopoisk.ru/film/{m.ExternalId[3..]}/"
            });

        return new DetailsVM
        {
            Card = ToCard(m),
            FullDescription = string.IsNullOrWhiteSpace(m.Description) ? "Описание пока не заполнено." : m.Description,
            TrailerUrl = m.TrailerUrl,
            PlayerUrl = BuildPlayerUrl(m.ExternalId),
            FileUrl = m.DownloadLinks.Count > 0
                ? m.DownloadLinks.First().Value.Replace("/Download/", "/Stream/")
                : null,

            WatchLinks = links,   // ← теперь здесь наша расширенная коллекция
            DownloadLinks = m.DownloadLinks.Select(kv => new LinkVM { Label = kv.Key, Url = kv.Value }).ToList(),
            StatusOptions =
            [
            new() { Label = L("Status_Planned"), Value = "planned" },
            new() { Label = L("Status_Watching"), Value = "watching" },
            new() { Label = L("Status_Watched"), Value = "watched" },
            new() { Label = L("Status_Dropped"), Value = "dropped" }
            ]
        };
    }



    public static List<ChipVM> TypeChips(string current) =>
    [
        new() { Label = Loc.L("Filter_All"), Value = "all", Active = current == "all" },
        new() { Label = Loc.L("Filter_Movie"), Value = "movie", Active = current == "movie" },
        new() { Label = Loc.L("Filter_Music"), Value = "music", Active = current == "music" },
        new() { Label = Loc.L("Filter_Video"), Value = "video", Active = current == "video" },
        new() { Label = Loc.L("Filter_Series"), Value = "series", Active = current == "series" }
    ];

    public static List<ChipVM> SortChips(string current) =>
    [
        new() { Label = Loc.L("Sort_Popular"), Value = "popular", Active = current == "popular" },
        new() { Label = Loc.L("Sort_Rating"), Value = "rating", Active = current == "rating" },
        new() { Label = Loc.L("Sort_Title"), Value = "title", Active = current == "title" },
        new() { Label = Loc.L("Sort_Year"), Value = "year", Active = current == "year" }
    ];

    public static TrackVM ToTrack(TrackEntry t)
    {
        var statusLabel = t.Status switch
        {
            "watching" => Loc.L("Status_Watching"),
            "watched" => Loc.L("Status_Watched"),
            "dropped" => Loc.L("Status_Dropped"),
            _ => Loc.L("Status_Planned")
        };
        return new TrackVM
        {
            Id = t.Id,
            Title = t.MediaItem?.Title ?? "?",
            TypeKey = "Type_" + Cap(NormalizeType(t.MediaItem?.Type ?? "movie")),
            StatusLabel = statusLabel,
            StatusKey = t.Status,
            ScoreText = t.Score is int s
        ? new string('★', Math.Clamp(s, 0, 10)) + new string('☆', Math.Clamp(10 - s, 0, 10))
        : "",
            Note = t.Note ?? "",
            MediaItemId = t.MediaItem?.Id ?? 0
        };
    }

    private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
    private static string NormalizeType(string? type)
    {
        var raw = (type ?? "").Trim().ToLowerInvariant();
        return raw switch
        {
            "movie" or "film" or "фильм" => "movie",
            "series" or "tv" or "сериал" => "series",
            "music" or "track" or "album" or "музыка" => "music",
            "video" or "clip" or "клип" => "video",
            _ => "movie"
        };
    }

    private static string FirstSentence(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var i = s.IndexOf('.');
        return i > 0 ? s[..(i + 1)] : s;
    }

    public static string? BuildPlayerUrl(string? externalId)
    {
        if (string.IsNullOrWhiteSpace(externalId))
            return null;

        if (externalId.StartsWith("rt-", StringComparison.OrdinalIgnoreCase))
            return $"https://rutube.ru/play/embed/{externalId[3..]}";

        if (externalId.StartsWith("vk-", StringComparison.OrdinalIgnoreCase))
        {
            var parts = externalId[3..].Split('_', 2);
            return parts.Length == 2
                ? $"https://vkvideo.ru/video_ext.php?oid={parts[0]}&id={parts[1]}"
                : null;
        }
        if (externalId.StartsWith("yt-", StringComparison.OrdinalIgnoreCase))
            return $"https://www.youtube.com/embed/{externalId[3..]}";

        return null; // kp- и прочие префиксы — без эмбеда
    }

    private static string L(string key) => Loc.L(key);
}
