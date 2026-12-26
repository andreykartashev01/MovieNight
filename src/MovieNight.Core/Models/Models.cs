namespace MovieNight.Core.Models;

/// <summary>Карточка медиа: фильм, музыка или клип.</summary>
public class MediaItem
{
    public int Id { get; set; }

    /// <summary>Type_movie | Type_music | Type_video | Type_series</summary>
    public string TypeKey { get; set; } = "";

    public string Title { get; set; } = "";
    public string? OriginalTitle { get; set; }   // название на языке оригинала
    public int? Year { get; set; }
    public string? Genre { get; set; }           // "драма, фантастика"
    public string? Description { get; set; }
    public double? Rating { get; set; }          // 0–10

    /// <summary>id во внешнем источнике ("kp-…"); у ручных карточек пустой.</summary>
    public string? ExternalId { get; set; }

    public string? PosterUrl { get; set; }

    /// <summary>Embed-плеер (Rutube) — играет через iframe.</summary>
    public string? PlayerUrl { get; set; }

    /// <summary>Трейлер mp4 — обычный тег video.</summary>
    public string? TrailerUrl { get; set; }

    /// <summary>Собственный загруженный файл.</summary>
    public string? FileUrl { get; set; }

    /// <summary>Ссылки на просмотр онлайн: название → URL.</summary>
    public Dictionary<string, string> WatchLinks { get; set; } = new();

    /// <summary>Прямые ссылки для скачивания: формат → URL.</summary>
    public Dictionary<string, string> DownloadLinks { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Сквозные жанры (категории). Заполняется на стороне API через Include.</summary>
    public List<Category> Categories { get; set; } = [];
}

/// <summary>Сквозной жанр: один и тот же «Рок» навешивается и на музыку, и на клипы, и на фильмы.</summary>
public class Category
{
    public int Id { get; set; }

    /// <summary>Уникальный ключ для URL и фильтров: "rock", "thriller", "electronic"…</summary>
    public string Slug { get; set; } = "";

    /// <summary>Название на русском (для культуры ru).</summary>
    public string Title { get; set; } = "";

    /// <summary>Название на английском (для остальных культур).</summary>
    public string TitleEn { get; set; } = "";

    /// <summary>Карточки с этим жанром. EF построит связующую таблицу сам.</summary>
    public List<MediaItem> MediaItems { get; set; } = [];
}

/// <summary>Категория в ответе API списком (для чипов фильтра на вебе).</summary>
public record CategoryDto(int Id, string Slug, string Title, string TitleEn);

/// <summary>Отчёт сбора контента по категории: сколько нашлось, добавлено и пропущено как дубликаты.</summary>
public record CollectReportDto(int Found, int Added, int Skipped);

/// <summary>Запись трекера: что пользователь смотрит/слушал и что поставил.</summary>
public class TrackEntry
{
    public int Id { get; set; }

    /// <summary>id карточки из MediaItem.</summary>
    public int MediaItemId { get; set; }
    public MediaItem? MediaItem { get; set; }

    /// <summary>planned | watching | watched | dropped</summary>
    public string Status { get; set; } = "planned";

    /// <summary>Оценка 1–10; null — не оценено.</summary>
    public int? Score { get; set; }

    public string Note { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
