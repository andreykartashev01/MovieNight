using System.ComponentModel.DataAnnotations;

namespace MovieNight.Web.Models;

/// <summary>Произведение в каталоге: фильм, сериал, альбом или клип.</summary>

public class TrackItem
{
    public int Id { get; set; }

    public int MediaItemId { get; set; }
    public MediaItem? MediaItem { get; set; }

    /// <summary>Статус: watching / planned / watched / dropped.</summary>
    [MaxLength(16)]
    public string Status { get; set; } = "planned";

    /// <summary>Оценка пользователя (1–10) или null.</summary>
    public int? Score { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class MediaItem
{
    public int Id { get; set; }

    /// <summary>Идентификатор во внешнем источнике, например "kp-363". Уникален.</summary>
    [MaxLength(64)]
    public string ExternalId { get; set; } = "";

    /// <summary>Тип контента: movie / series / music / video.</summary>
    [MaxLength(32)]
    public string TypeKey { get; set; } = "movie";

    [MaxLength(300)]
    public string Title { get; set; } = "";

    /// <summary>Краткая строка меты: "2014 · фантастика, драма".</summary>
    [MaxLength(300)]
    public string MetaText { get; set; } = "";

    /// <summary>Оценка строкой — "8.6" или "—", чтобы не возиться с null в вьюхах.</summary>
    [MaxLength(16)]
    public string RatingText { get; set; } = "";

    /// <summary>Полное описание с карточки.</summary>
    public string? FullDescription { get; set; }

    [MaxLength(512)]
    public string? PosterUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Записи в трекерах пользователей: кто и в каком статусе держит это произведение.</summary>
    public List<TrackItem> TrackItems { get; set; } = new();
}
