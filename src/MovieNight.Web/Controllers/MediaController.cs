using Microsoft.AspNetCore.Mvc;
using MovieNight.Api.Services; // неймспейс ApiClient — подгони под реальный
using MovieNight.Web.Services;
namespace MovieNight.Web.Controllers;

public class MediaController(ApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Download(int id, string? f)
    {
        if (string.IsNullOrEmpty(f)) return NotFound();

        var file = await api.DownloadAsync(id, f);
        if (file is null) return NotFound();

        return File(file.Value.Stream, "application/octet-stream", fileDownloadName: file.Value.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(210_000_000)]
    public async Task<IActionResult> Upload(int mediaItemId, IFormFile? file)
    {
        if (file is null || file.Length == 0 || file.Length > 200 * 1024 * 1024)
            return BadRequest("Файл пустой или слишком большой (до 200 МБ).");

        var ok = await api.UploadAsync(mediaItemId, file);
        if (!ok) return BadRequest("Загрузка не прошла. Проверь формат файла (mp4, webm, mp3, wav, ogg).");

        return Redirect($"/Catalog/Details/{mediaItemId}");
    }
}
