using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using MovieNight.Web.Models;
using MovieNight.Web.Services;

namespace MovieNight.Web.Controllers;

public class HomeController(ApiClient api) : Controller
{
    /// <summary>Главная: топ популярных карточек из каталога.</summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await api.GetItemsAsync(search: null, type: null, sort: "popular");

        var vm = new HomeVM
        {
            ServiceUnavailable = items is null,
            TopCards = items is null
                ? []
                : items.Take(8).Select(Mapper.ToCard).ToList()
        };
        return View(vm);
    }

    /// <summary>Переключение языка: пишет куку культуры и возвращает пользователя назад.</summary>
    [HttpGet]
    public IActionResult SetLanguage(string culture, string? returnUrl = null)
    {
        var supported = new[] { "ru", "en" };

        if (!string.IsNullOrWhiteSpace(culture) &&
            Array.IndexOf(supported, culture.ToLowerInvariant()) >= 0)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true
                });
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }


    public IActionResult Error() => View();
}
