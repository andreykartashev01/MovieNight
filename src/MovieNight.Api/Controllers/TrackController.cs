using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Core.Models;

namespace MovieNight.Api.Controllers;

public record TrackAddRequest(int MediaItemId, string Status);
public record TrackUpdateRequest(string Status, int? Score);

[ApiController]
[Route("api/track")]
public class TrackController(AppDbContext db) : ControllerBase
{
    // GET api/track — все записи вместе с данными о медиа
    [HttpGet]
    public async Task<ActionResult<List<TrackEntry>>> GetAll() =>
        Ok(await db.TrackEntries.AsNoTracking()
            .Include(t => t.MediaItem)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] TrackAddRequest req)
    {
        if (!await db.MediaItems.AnyAsync(m => m.Id == req.MediaItemId))
            return NotFound("media item not found");

        // Одно медиа — одна запись: повторное добавление меняет статус
        var existing = await db.TrackEntries.FirstOrDefaultAsync(t => t.MediaItemId == req.MediaItemId);
        if (existing is not null)
        {
            existing.Status = NormalizeStatus(req.Status);
            await db.SaveChangesAsync();
            return Ok(existing);
        }

        var entry = new TrackEntry { MediaItemId = req.MediaItemId, Status = NormalizeStatus(req.Status) };
        db.TrackEntries.Add(entry);
        await db.SaveChangesAsync();
        return Created($"/api/track/{entry.Id}", entry);
    }

    // PUT api/track/5?status=watched&score=5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] TrackUpdateRequest req)
    {
        var entry = await db.TrackEntries.FindAsync(id);
        if (entry is null) return NotFound();

        entry.Status = NormalizeStatus(req.Status);
        if (req.Score is int s)
            entry.Score = s; // оценка меняется только когда передана — статусом её не сбить
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(int id)
    {
        var entry = await db.TrackEntries.FindAsync(id);
        if (entry is null) return NotFound();

        db.TrackEntries.Remove(entry);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static string NormalizeStatus(string s) => s switch
    {
        "watching" => "watching",
        "watched" => "watched",
        "dropped" => "dropped",
        _ => "planned"
    };

}
