using Microsoft.AspNetCore.Mvc;
using MovieNight.Web.Services;

namespace MovieNight.Web.Controllers;

[Route("Track")]
public class TrackController(ApiClient api) : Controller
{
    [HttpPost("Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int mediaItemId, string status)
    {
        await api.AddTrackAsync(mediaItemId, status);
        return Redirect($"/Catalog/Details/{mediaItemId}");
    }

    [HttpPost("{id:int}/Mark")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Mark(int id, int mediaItemId, string status, int? score)
    {
        await api.MarkAsync(id, status, score);
        return Redirect($"/Catalog/Details/{mediaItemId}");
    }

    [HttpPost("{id:int}/Remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, int mediaItemId)
    {
        await api.RemoveAsync(id);
        return Redirect($"/Catalog/Details/{mediaItemId}");
    }
}
