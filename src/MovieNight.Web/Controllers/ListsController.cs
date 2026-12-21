using Microsoft.AspNetCore.Mvc;
using MovieNight.Web.Models;
using MovieNight.Web.Services;
using Microsoft.Extensions.Localization;

namespace MovieNight.Web.Controllers;

public class ListsController(ApiClient api, IStringLocalizer<Localization> sr) : Controller
{
    public async Task<IActionResult> Index()
    {
        var entries = await api.GetTrackAsync();
        if (entries is null)
            return View(new ListsVM { ServiceUnavailable = true });

        var tracks = entries.Select(Mapper.ToTrack).ToList();

        return View(new ListsVM
        {
            Planned = tracks.Where(t => t.StatusKey == "planned").ToList(),
            Watching = tracks.Where(t => t.StatusKey == "watching").ToList(),
            Watched = tracks.Where(t => t.StatusKey == "watched").ToList(),
            Dropped = tracks.Where(t => t.StatusKey == "dropped").ToList(),
            TotalCount = tracks.Count,
            TotalsText = string.Format(sr["Lists_Totals"], tracks.Count),
            HasAny = tracks.Count > 0
        });
    }

    [HttpPost]
    public async Task<IActionResult> Add([FromForm] int mediaItemId, [FromForm] string status)
    {
        await api.AddTrackAsync(mediaItemId, status ?? "planned");
        return RedirectToAction("Index", "Lists");
    }

    [HttpPost]
    public async Task<IActionResult> Mark([FromForm] int id, [FromForm] string? status, [FromForm] int? score)
    {
        await api.MarkAsync(id, status ?? "watched", score);
        return RedirectToAction("Index", "Lists");
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        await api.RemoveAsync(id);
        return RedirectToAction("Index", "Lists");
    }
}
