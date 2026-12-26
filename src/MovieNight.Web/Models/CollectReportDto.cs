namespace MovieNight.Web.Models;

/// <summary>Отчёт сбора: сколько найдено, добавлено и пропущено (дубликаты).</summary>
public record CollectReportDto(int Found, int Added, int Skipped);
