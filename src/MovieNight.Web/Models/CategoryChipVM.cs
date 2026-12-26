namespace MovieNight.Web.Models;

   /// <summary>Чип жанра: слаг для URL, подпись по культуре, активен ли сейчас.</summary>
    public record CategoryChipVM(string Slug, string Label, bool Active);

