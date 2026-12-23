using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;

namespace MovieNight.Api.Controllers;

[ApiController]
[Route("api/media")]
public class CatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetItems(string? search, string? type, string? sort)
    {
        var q = db.MediaItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(x => x.Title.Contains(search));
        if (!string.IsNullOrWhiteSpace(type))
            q = q.Where(x => x.Type == type); // если поле называется иначе (например, Category) — подставь его

        q = sort switch
        {
            "title" => q.OrderBy(x => x.Title),
            "-title" => q.OrderByDescending(x => x.Title),
            _ => q.OrderBy(x => x.Id)
        };

        return Ok(await q.ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetItem(int id)
    {
        var item = await db.MediaItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : Ok(item);
    }
}
