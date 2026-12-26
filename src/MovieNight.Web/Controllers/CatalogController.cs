using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MovieNight.Web.Models;
using MovieNight.Web.Services;
using System.Diagnostics;

namespace MovieNight.Web.Controllers;

public class CatalogController(ApiClient api, IStringLocalizer<Localization> sr) : Controller
{
    public async Task<IActionResult> Index(string? q, string? type, string? sort, string? cat)
    {
        q ??= ""; type ??= "all"; sort ??= "popular";

        var items = await api.GetItemsAsync(
            search: q,
            type: type == "all" ? null : type,
            sort: sort,
            category: cat);

        var categories = await api.GetCategoriesAsync() ?? [];

        if (items is null)
            return View(new CatalogVM
            {
                ServiceUnavailable = true,
                Query = q,
                Type = type,
                Sort = sort,
                Cat = cat,
                TypeChips = Mapper.TypeChips(type),
                SortChips = Mapper.SortChips(sort),
                CategoryChips = Mapper.CategoryChips(categories, cat)
            });

        return View(new CatalogVM
        {
            Cards = items.Select(Mapper.ToCard).ToList(),
            Query = q,
            Type = type,
            Sort = sort,
            Cat = cat,
            TypeChips = Mapper.TypeChips(type),
            SortChips = Mapper.SortChips(sort),
            CategoryChips = Mapper.CategoryChips(categories, cat),
            ResultsText = string.Format(sr["Results_Count"], items.Count)
        });
    }


    // ---------- Плейлисты: Музыка и Клипы ----------

    public async Task<IActionResult> Music(string? cat) => await PlaylistView("music", "Music_PageTitle", cat);

    public async Task<IActionResult> Clips(string? cat) => await PlaylistView("video", "Clips_PageTitle", cat);

    private async Task<IActionResult> PlaylistView(string type, string titleKey, string? cat)
    {
        var items = await api.GetItemsAsync(search: null, type: type, sort: "popular", category: cat);
        var categories = await api.GetCategoriesAsync() ?? [];

        return View("Playlist", new PlaylistVM
        {
            Title = sr[titleKey],
            IsVideo = type == "video",
            Tracks = items is null ? [] : items.Select(Mapper.ToCard).ToList(),
            ServiceUnavailable = items is null,
            CategoryChips = Mapper.CategoryChips(categories, cat),
            Cat = cat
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

    // ---------- Сбор контента по категории ----------

    [HttpGet("collect")]
    public async Task<IActionResult> Collect()
    {
        var categories = await api.GetCategoriesAsync();
        return View(new CollectVM { Categories = categories ?? [], ServiceUnavailable = categories is null });
    }

    [HttpPost("collect")]
    public async Task<IActionResult> CollectRun(string cat)
    {
        if (string.IsNullOrWhiteSpace(cat)) return RedirectToAction("Collect");

        var report = await api.CollectAsync(cat);
        TempData["Collect_Report"] = report is null
            ? sr["Collect_Failed"].Value
            : string.Format(sr["Collect_Report"], report.Found, report.Added, report.Skipped);

        return RedirectToAction("Index", new { cat });
    }
}
