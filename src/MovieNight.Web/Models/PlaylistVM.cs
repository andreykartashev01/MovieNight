namespace MovieNight.Web.Models;

public class PlaylistVM
{
    public string Title { get; set; } = "";
    public bool IsVideo { get; set; }
    public List<CardVM> Tracks { get; set; } = [];
    public bool ServiceUnavailable { get; set; }

    /// <summary>Выбранная категория (сквозной жанр), null = все.</summary>
    public string? Cat { get; set; }

    public List<CategoryChipVM> CategoryChips { get; set; } = [];
}
