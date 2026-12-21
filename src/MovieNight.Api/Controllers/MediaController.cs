using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Core.Models;

namespace MovieNight.Api.Controllers;

[ApiController]
[Route("api/media")]
public class MediaController(AppDbContext db, ILogger<MediaController> log) : ControllerBase
{
    // GET api/media?search=&type=&sort=popular|rating|title|year
    [HttpGet]
    public async Task<ActionResult<List<MediaItem>>> Get(
        [FromQuery] string? search, [FromQuery] string? type, [FromQuery] string? sort = "popular")
    {
        try
        {
            var q = db.MediaItems.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(x => x.Title.ToLower().Contains(s) || x.Description.ToLower().Contains(s));
            }

            if (!string.IsNullOrWhiteSpace(type) && type != "all")
                q = q.Where(x => x.Type == type);

            q = sort switch
            {
                "rating" => q.OrderByDescending(x => x.Rating),
                "title"  => q.OrderBy(x => x.Title),
                "year"   => q.OrderByDescending(x => x.Year),
                _        => q.OrderByDescending(x => x.Rating).ThenBy(x => x.Title)
            };

            return Ok(await q.ToListAsync());
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Ошибка выборки каталога");
            return StatusCode(500, "database error");
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MediaItem>> GetById(int id)
    {
        var item = await db.MediaItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return item is null ? NotFound() : Ok(item);
    }
}
