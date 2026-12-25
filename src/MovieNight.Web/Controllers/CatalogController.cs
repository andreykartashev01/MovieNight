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

    // ---------- Плейлисты: Музыка и Клипы ----------

    public async Task<IActionResult> Music() => await PlaylistView("music", "Music_PageTitle");

    public async Task<IActionResult> Clips() => await PlaylistView("video", "Clips_PageTitle");

    private async Task<IActionResult> PlaylistView(string type, string titleKey)
    {
        var items = await api.GetItemsAsync(search: null, type: type, sort: "popular");

        return View("Playlist", new PlaylistVM
        {
            Title = sr[titleKey],
            IsVideo = type == "video",
            Tracks = items is null ? [] : items.Select(Mapper.ToCard).ToList(),
            ServiceUnavailable = items is null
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

    [HttpGet("refresh")]
    public async Task<IActionResult> Refresh(int count = 50)
    {
        await api.RefreshAsync(count);
        return RedirectToAction("Index");
    }
}
