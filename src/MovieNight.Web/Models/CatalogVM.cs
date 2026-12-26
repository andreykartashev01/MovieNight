namespace MovieNight.Web.Models;

/// <summary>Чип жанра: слаг для URL, подпись по культуре, активен ли сейчас.</summary>
public class CatalogVM
{
    /// <summary>Поисковый запрос.</summary>
    public string Query { get; set; } = "";

    /// <summary>Тип контента: all | movie | music | video.</summary>
    public string Type { get; set; } = "all";

    /// <summary>Порядок сортировки: popular | new.</summary>
    public string Sort { get; set; } = "popular";

    /// <summary>Выбранная категория (сквозной жанр), null = все.</summary>
    public string? Cat { get; set; }

    public List<ChipVM> TypeChips { get; set; } = [];
    public List<ChipVM> SortChips { get; set; } = [];
    public List<CategoryChipVM> CategoryChips { get; set; } = [];

    public List<CardVM> Cards { get; set; } = [];

    public bool ServiceUnavailable { get; set; }

    /// <summary>Строка «Найдено N» под поисковой капсулой.</summary>
    public string? ResultsText { get; set; }
}
