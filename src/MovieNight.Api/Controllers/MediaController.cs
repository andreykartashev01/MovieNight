using Microsoft.AspNetCore.Mvc;
using MovieNight.Api.Data;
using MovieNight.Api.Services;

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
