using System.Globalization;
using Microsoft.Extensions.Localization;

namespace MovieNight.Web.Services;

/// <summary>Маркер-тип для общего ресурса строк.</summary>
public class Localization { }

/// <summary>Статический доступ к локализованным строкам: L("ключ").</summary>
public static class Loc
{
    private static IStringLocalizer _localizer = default!;

    public static void Init(IStringLocalizerFactory factory)
        => _localizer = factory.Create(typeof(Localization));

    public static string L(string key, params object[] args)
    {
        var value = _localizer[key];
        return args.Length == 0 ? value : string.Format(value, args);
    }

    public static string L(string key, CultureInfo culture, params object[] args)
    {
        var value = _localizer[key];
        return args.Length == 0 ? value : string.Format(culture, value, args);
    }
}
