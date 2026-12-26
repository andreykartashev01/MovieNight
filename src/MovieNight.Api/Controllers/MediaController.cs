using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Api.Services;
using MovieNight.Core.Models;

namespace MovieNight.Api.Controllers;

[ApiController]
[Route("Media")]
public class MediaController(AppDbContext db, IWebHostEnvironment env, SeedService seed) : ControllerBase
{
    private static readonly string[] AllowedExt = [".mp4", ".webm", ".mp3", ".wav", ".ogg"];
    private const long MaxFileBytes = 200 * 1024 * 1024;

    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        [".mp4"] = "video/mp4",
        [".webm"] = "video/webm",
        [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav",
        [".ogg"] = "audio/ogg",
    };

    [HttpPost("Upload")]
    [RequestSizeLimit(210_000_000)]
    public async Task<IActionResult> Upload(
        [FromForm] int mediaItemId,
        [FromForm] IFormFile? file)
    {
        if (file is null || file.Length == 0 || file.Length > MaxFileBytes)
            return BadRequest();

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExt.Contains(ext)) return BadRequest();

        var item = await db.MediaItems.FindAsync(mediaItemId);
        if (item is null) return NotFound();

        var dir = Path.Combine(env.WebRootPath ?? "wwwroot", "media");
        Directory.CreateDirectory(dir);

        var storedName = $"{Guid.NewGuid():N}{ext}";
        await using (var fs = System.IO.File.Create(Path.Combine(dir, storedName)))
            await file.CopyToAsync(fs);

        item.DownloadLinks[file.FileName] = $"/Media/Download/{item.Id}?f={storedName}";
        item.DownloadLinks = new Dictionary<string, string>(item.DownloadLinks);
        await db.SaveChangesAsync();
        return Ok();
    }

    // Выборка каталога: поиск, тип, категория (сквозной жанр), сортировка
    // "~/..." = маршрут от корня, без префикса "Media" от класса
    [HttpGet("~/api/media")]
    public async Task<IActionResult> Items(
        [FromQuery] string? search, string? type, string? sort, string? category)
    {
        var query = db.MediaItems
            .AsNoTracking()
            .Include(i => i.Categories)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(i => i.Title.Contains(search) ||
                (i.OriginalTitle != null && i.OriginalTitle.Contains(search)));

        // веб присылает movie | music | video | series → Type_movie | Type_music | ...
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(i => i.TypeKey == "Type_" + type);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(i => i.Categories.Any(c => c.Slug == category));

        query = sort switch
        {
            "new" => query.OrderByDescending(i => i.CreatedAt),
            _ => query.OrderByDescending(i => i.Rating ?? 0) // popular
        };

        return Ok(await query.ToListAsync());
    }

    // Справочник жанров для чипов каталога и выпадашки на «Медиа»
    [HttpGet("~/api/media/categories")]
    public async Task<IActionResult> Categories()
        => Ok(await db.Categories.AsNoTracking()
            .OrderBy(c => c.TitleEn)
            .Select(c => new CategoryDto(c.Id, c.Slug, c.Title, c.TitleEn))
            .ToListAsync());

    // Сбор контента по категории с Кинопоиска
    [HttpPost("~/api/media/collect")]
    public async Task<IActionResult> Collect(string? cat)
    {
        if (string.IsNullOrWhiteSpace(cat)) return BadRequest(new { error = "cat is required" });

        var report = await seed.CollectByCategoryAsync(cat);
        return Ok(report);
    }

    // Отдаёт файл "на проигрывание": inline + поддержка Range (перемотка в <video>/<audio>)
    [HttpGet("Stream/{id:int}")]
    public IActionResult Stream(int id, string? f)
    {
        if (string.IsNullOrEmpty(f)) return NotFound();

        var item = db.MediaItems.Find(id);
        if (item is null) return NotFound();

        if (!item.DownloadLinks.Values.Contains($"/Media/Download/{id}?f={f}"))
            return NotFound();

        if (!System.Text.RegularExpressions.Regex.IsMatch(f, @"^[a-zA-Z0-9._-]+$") || f.Contains(".."))
            return BadRequest();

        var path = Path.Combine(env.WebRootPath ?? "wwwroot", "media", f);
        if (!System.IO.File.Exists(path)) return NotFound();

        var contentType = ContentTypes.GetValueOrDefault(
            Path.GetExtension(f).ToLowerInvariant(), "application/octet-stream");

        return PhysicalFile(path, contentType, enableRangeProcessing: true);
    }

    [HttpGet("Download/{id:int}")]
    public IActionResult Download(int id, string? f)
    {
        if (string.IsNullOrEmpty(f)) return NotFound();

        var item = db.MediaItems.Find(id);
        if (item is null) return NotFound();

        if (!item.DownloadLinks.Values.Contains($"/Media/Download/{id}?f={f}"))
            return NotFound();

        if (!System.Text.RegularExpressions.Regex.IsMatch(f, @"^[a-zA-Z0-9._-]+$") || f.Contains(".."))
            return BadRequest();

        var path = Path.Combine(env.WebRootPath ?? "wwwroot", "media", f);
        if (!System.IO.File.Exists(path)) return NotFound();

        var original = item.DownloadLinks.FirstOrDefault(kv => kv.Value.Contains(f)).Key;
        return PhysicalFile(path, "application/octet-stream", fileDownloadName: original);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(int count = 50)
    {
        var added = await seed.RefreshNewMoviesAsync(count);
        return Ok(new { added });
    }
}
