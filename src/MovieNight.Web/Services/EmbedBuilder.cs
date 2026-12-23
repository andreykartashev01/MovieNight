using System.Text.RegularExpressions;

namespace MovieNight.Web.Services;

/// <summary>Превращает ссылки VK/Rutube/прямые файлы в embed-адрес для плеера.</summary>
public static class EmbedBuilder
{
    public static string? ToEmbed(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var u = url.Trim();

        // VK / VK Видео: https://vk.com/video-12345_67890 или https://vkvideo.ru/video-12345_67890
        var vk = Regex.Match(u, @"video(-?\d+)_(\d+)");
        if (vk.Success)
            return $"https://vk.com/video_ext.php?oid={vk.Groups[1].Value}&id={vk.Groups[2].Value}&hd=2";

        // Rutube: https://rutube.ru/video/<hash>/
        var rt = Regex.Match(u, @"rutube\.ru/video/([a-f0-9]{32})");
        if (rt.Success)
            return $"https://rutube.ru/play/embed/{rt.Groups[1].Value}/";

        // прямые файлы — рендерим нативным <video>
        if (u.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
            u.EndsWith(".webm", StringComparison.OrdinalIgnoreCase))
            return u;

        return null; // неизвестный формат — плеер не показываем
    }
}
