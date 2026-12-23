using Microsoft.AspNetCore.Mvc;
using MovieNight.Api.Data;

namespace MovieNight.Api.Controllers;

[ApiController]
[Route("Media")]
public class MediaController(AppDbContext db, IWebHostEnvironment env) : ControllerBase
{
    private static readonly string[] AllowedExt = [".mp4", ".webm", ".mp3", ".wav", ".ogg"];
    private const long MaxFileBytes = 200 * 1024 * 1024;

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
}
