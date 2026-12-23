using System.ComponentModel.DataAnnotations;

namespace MovieNight.Core.Models;

/// <summary>Единица каталога: фильм, сериал, музыка, клип.</summary>
public class MediaItem
{
    public int Id { get; set; }

    /// <summary>Идентификатор во внешнем источнике, например "kp-363". Пусто — локальная запись.</summary>
    [MaxLength(64)]
    public string ExternalId { get; set; } = "";

    public string Title { get; set; } = "";

    /// <summary>Тип контента: movie | series | music | video.</summary>
    public string Type { get; set; } = "movie";

    public int Year { get; set; }
    public double Rating { get; set; }
    public string Genre { get; set; } = "";
    public string Description { get; set; } = "";

    [MaxLength(512)]
    public string? PosterUrl { get; set; }

    [MaxLength(512)]
    public string? TrailerUrl { get; set; }

    // Словари хранятся в SQL как JSON (см. ValueConverter в DbContext)
    public Dictionary<string, string> WatchLinks { get; set; } = new();
    public Dictionary<string, string> DownloadLinks { get; set; } = new();
}

/// <summary>Запись личного трекера: статус просмотра + оценка + заметка.</summary>
public class TrackEntry
{
    public int Id { get; set; }
    public int MediaItemId { get; set; }

    /// <summary>Статус: planned | watching | watched | dropped.</summary>
    public string Status { get; set; } = "planned";

    /// <summary>Оценка 1..5, null — ещё не оценено.</summary>
    public int? Score { get; set; }

    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public MediaItem? MediaItem { get; set; }
}
