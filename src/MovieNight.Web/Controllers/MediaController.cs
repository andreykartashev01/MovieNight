using Microsoft.AspNetCore.Mvc;
using MovieNight.Web.Services;
using System.Net;

namespace MovieNight.Web.Controllers;

public class MediaController(ApiClient api) : Controller
{
    // Страница «Медиа»: выбор жанра и сбор контента
    [HttpGet]
    public async Task<IActionResult> Index(string? status)
    {
        ViewBag.Status = status;
        var categories = await api.GetCategoriesAsync();
        return View(categories);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Collect(string? cat)
    {
        if (string.IsNullOrWhiteSpace(cat))
            return RedirectToAction("Index", new { status = "Выберите жанр" });

        var report = await api.CollectAsync(cat);
        return RedirectToAction("Index", new
        {
            status = $"Найдено: {report.Found}, добавлено: {report.Added}, пропущено: {report.Skipped}"
        });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id, string? f)
    {
        if (string.IsNullOrEmpty(f)) return NotFound();

        var file = await api.DownloadAsync(id, f);
        if (file is null) return NotFound();

        return File(file.Value.Stream, "application/octet-stream", fileDownloadName: file.Value.FileName);
    }

    // Прокси проигрывания: Web транслирует Api файл с заголовками диапазонов,
    // чтобы <video>/<audio> на карточке умел перемотку
    [HttpGet]
    public async Task<IActionResult> Stream(int id, string? f)
    {
        if (string.IsNullOrEmpty(f)) return NotFound();

        var file = await api.StreamAsync(id, f, Request.Headers["Range"].ToString());
        if (file is null) return NotFound();

        Response.StatusCode = file.Value.StatusCode;              // 200 или 206
        if (file.Value.ContentRange is not null)
            Response.Headers["Content-Range"] = file.Value.ContentRange;
        Response.Headers["Accept-Ranges"] = "bytes";

        return new FileStreamResult(file.Value.Stream, "application/octet-stream");
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(210_000_000)]
    public async Task<IActionResult> Upload(int mediaItemId, IFormFile? file)
    {
        if (file is null || file.Length == 0 || file.Length > 200 * 1024 * 1024)
            return BadRequest("Файл пустой или слишком большой (до 200 МБ).");

        var status = await api.UploadAsync(mediaItemId, file);
        if (status != HttpStatusCode.OK)
            return BadRequest($"Загрузка не прошла: Api вернул {(int)status}.");

        return Redirect($"/Catalog/Details/{mediaItemId}");
    }

}
