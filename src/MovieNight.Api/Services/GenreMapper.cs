namespace MovieNight.Api.Services;

public static class GenreMapper
{
    private static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["rock"] = "rock",
        ["рок"] = "rock",
        ["pop"] = "pop",
        ["поп"] = "pop",
        ["classical"] = "classical",
        ["classic"] = "classical",
        ["классика"] = "classical",
        ["electronic"] = "electronic",
        ["edm"] = "electronic",
        ["dance"] = "electronic",
        ["электронная"] = "electronic",
        ["электро"] = "electronic",
        ["jazz"] = "jazz",
        ["джаз"] = "jazz",
        ["hip hop"] = "hiphop",
        ["hip-hop"] = "hiphop",
        ["rap"] = "hiphop",
        ["хип-хоп"] = "hiphop",
        ["рэп"] = "hiphop",
        ["soundtrack"] = "soundtrack",
        ["саундтрек"] = "soundtrack",
        ["action"] = "action",
        ["боевик"] = "action",
        ["comedy"] = "comedy",
        ["комедия"] = "comedy",
        ["drama"] = "drama",
        ["драма"] = "drama",
        ["thriller"] = "thriller",
        ["триллер"] = "thriller",
        ["sci-fi"] = "scifi",
        ["sci fi"] = "scifi",
        ["science fiction"] = "scifi",
        ["фантастика"] = "scifi",
        ["fantastic"] = "scifi",
        ["documentary"] = "documentary",
        ["documentary"] = "documentary",
        ["документальное"] = "documentary",
        ["animation"] = "animation",
        ["anime"] = "animation",
        ["анимация"] = "animation",
        ["мультфильм"] = "animation",
        ["fantasy"] = "fantasy",
        ["фэнтези"] = "fantasy",
        ["horror"] = "horror",
        ["ужасы"] = "horror",
    };

    /// <summary>Жанр (или список через запятую) → список наших слагов, без повторов.</summary>
    public static List<string> Map(string? genres)
    {
        if (string.IsNullOrWhiteSpace(genres)) return [];
        var result = new List<string>();
        foreach (var g in genres.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var key = g.Trim();
            if (Known.TryGetValue(key, out var slug) && !result.Contains(slug))
                result.Add(slug);
        }
        return result;
    }
}
