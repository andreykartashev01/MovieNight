using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Api.Services;
using MovieNight.Core.Models;

namespace MovieNight.Api.Controllers;

// Детальная карточка: список каталога теперь живёт в MediaController (~/api/media),
// здесь оставили только получение одной карточки с догрузкой трейлера.
[ApiController]
[Route("api/media")]
public class CatalogController(AppDbContext db, KinopoiskService kp) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetItem(int id)
    {
        var item = await db.MediaItems
            .Include(i => i.Categories)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (item is null) return NotFound();

        // Если трейлер ещё не подтянут и стоит kp-ID — запросим и сохраним
        item.TrailerUrl ??= await kp.GetTrailerEmbedAsync(item.ExternalId);
        if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync();

        return Ok(item);
    }
}
