using MovieNight.Core.Models;

namespace MovieNight.Web.Models;

/// <summary>Страница сбора контента: список категорий для выбора.</summary>
public class CollectVM
{
    public List<CategoryDto> Categories { get; set; } = [];
    public bool ServiceUnavailable { get; set; }
}
