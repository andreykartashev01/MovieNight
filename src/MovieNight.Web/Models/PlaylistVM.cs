namespace MovieNight.Web.Models;

/// <summary>Плейлист (Музыка / Клипы): заголовок готов, треки — те же карточки, но с PlayUrl.</summary>
public class PlaylistVM
{
    public string Title { get; set; } = "";
    /// <summary>true — Клипы (видеоплеер), false — Музыка (аудиоплеер).</summary>
    public bool IsVideo { get; set; }
    public List<CardVM> Tracks { get; set; } = [];
    public bool ServiceUnavailable { get; set; }
}
