using MovieNight.Core.Models;
using MovieNight.Web.Services;
using System.Globalization;

namespace MovieNight.Web.Models;

/// <summary>Карточка каталога: все строки готовы, во вьюхе только вывод.</summary>
public class CardVM
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string TypeKey { get; set; } = "";
    public string MetaText { get; set; } = "";
    public string RatingText { get; set; } = "";
    public string ShortDescription { get; set; } = "";
    public string DetailsUrl { get; set; } = "";
    public string? PosterUrl { get; set; }
    public string? PlayUrl { get; set; }
    public string? DownloadUrl { get; set; }

    /// <summary>Подписи жанров для бейджей на карточке (по текущей культуре).</summary>
    public List<string> GenreLabels { get; set; } = [];
}

public class ChipVM
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public bool Active { get; set; }
}

public class LinkVM
{
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
}

/*public class CatalogVM
{
    public List<CardVM> Cards { get; set; } = [];
    public string Query { get; set; } = "";
    public string Type { get; set; } = "all";
    public string Sort { get; set; } = "popular";
    public List<ChipVM> TypeChips { get; set; } = [];
    public List<ChipVM> SortChips { get; set; } = [];
    public string ResultsText { get; set; } = "";
    public string Cat { get; set; } = "";
    public List<CategoryChipVM> CategoryChips { get; set; } = [];
    public bool ServiceUnavailable { get; set; }
}*/

public class DetailsVM
{
    public CardVM Card { get; set; } = new();
    public string FullDescription { get; set; } = "";
    public List<LinkVM> WatchLinks { get; set; } = [];
    public List<LinkVM> DownloadLinks { get; set; } = [];
    public List<ChipVM> StatusOptions { get; set; } = [];
    public string? TrailerUrl { get; set; }   // ← новое: mp4-трейлер, если есть
    public string? PlayerUrl { get; set; }
    public string? FileUrl { get; set; }
    public bool NotFound { get; set; }
    public bool ServiceUnavailable { get; set; }
    public TrackEntry? Track { get; set; }

}

/// <summary>Запись трекера: статус-метки уже локализованы.</summary>
public class TrackVM
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string TypeKey { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public string StatusKey { get; set; } = "";
    public string ScoreText { get; set; } = "";
    public string Note { get; set; } = "";
    public int MediaItemId { get; set; }
}

public class ListsVM
{
    public List<TrackVM> Planned { get; set; } = [];
    public List<TrackVM> Watching { get; set; } = [];
    public List<TrackVM> Watched { get; set; } = [];
    public List<TrackVM> Dropped { get; set; } = [];
    public int TotalCount { get; set; }
    public string TotalsText { get; set; } = "";
    public bool HasAny { get; set; }
    public bool ServiceUnavailable { get; set; }
}

public class HomeVM
{
    public List<CardVM> TopCards { get; set; } = [];
    public bool ServiceUnavailable { get; set; }
}

public class ErrorVM
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string BackUrl { get; set; } = "/";
}
