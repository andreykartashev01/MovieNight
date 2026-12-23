using Microsoft.AspNetCore.Mvc;
using MovieNight.Web.Models;
using MovieNight.Web.Services;
using Microsoft.Extensions.Localization;

namespace MovieNight.Web.Controllers;

public class CatalogController(ApiClient api, IStringLocalizer<Localization> sr) : Controller
{
    public async Task<IActionResult> Index(string? q, string? type, string? sort)
    {
        q ??= "";
        type ??= "all";
        sort ??= "popular";

        // "all" — это «без фильтра», API знает только movie | music | video
        var items = await api.GetItemsAsync(
            search: q,
            type: type == "all" ? null : type,
            sort: sort);

        if (items is null)
        {
            return View(new CatalogVM
            {
                ServiceUnavailable = true,
                Query = q,
                Type = type,
                Sort = sort,
                TypeChips = Mapper.TypeChips(type),
                SortChips = Mapper.SortChips(sort)
            });
        }

        return View(new CatalogVM
        {   
            Cards = items.Select(Mapper.ToCard).ToList(),
            Query = q,
            Type = type,
            Sort = sort,
            TypeChips = Mapper.TypeChips(type),
            SortChips = Mapper.SortChips(sort),
            ResultsText = string.Format(sr["Results_Count"], items.Count)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await api.GetItemAsync(id);
        if (item is null)
            return View("~/Views/Shared/Error.cshtml", new ErrorVM
            {
                Title = sr["NotFound_Title"],
                Text = sr["NotFound_Text"],
                BackUrl = "/Catalog"
            });

        return View(Mapper.ToDetails(item));
    }
}
