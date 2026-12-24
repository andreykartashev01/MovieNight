using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MovieNight.Web.Models;
using MovieNight.Web.Services;
using System.Diagnostics;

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
        var (item, unreachable) = await api.TryGetItemAsync(id);
        if (item is null)
            return View("~/Views/Shared/Error.cshtml", new ErrorVM
            {
                Title = unreachable ? "Сервис недоступен" : sr["NotFound_Title"],
                Text = unreachable
                    ? "Не удалось связаться с сервером. Попробуйте позже."
                    : sr["NotFound_Text"],
                BackUrl = "/Catalog"
            });

        var vm = Mapper.ToDetails(item);
        vm.Track = (await api.GetTrackAsync())?.FirstOrDefault(t => t.MediaItemId == id);

        return View(vm);
    }
}
