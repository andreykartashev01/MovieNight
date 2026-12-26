using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;
using MovieNight.Api.Services;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.ReferenceHandler =
        System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<KinopoiskService>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHttpClient<KinoService>(c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<MediaSyncService>();
builder.Services.AddScoped<SeedService>();

var app = builder.Build();

// К БД можно стучаться раньше, чем контейнер SQL проснётся — ретраи 15 раз по 2 сек.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var delay = TimeSpan.FromSeconds(2);
    for (var attempt = 1; attempt <= 15; attempt++)
    {
        try { await DbSeeder.SeedAsync(db); break; }
        catch (Exception ex) when (attempt < 15)
        {
            app.Logger.LogWarning(ex, "БД ещё не готова, попытка {Attempt}/15", attempt);
            await Task.Delay(delay);
        }
    }

    // Наполняем каталог с Кинопоиска, если записей оттуда ещё нет.
    // Демо-данные сидера этому не мешают: проверяем именно по ExternalId.
    try
    {
        if (!await db.MediaItems.AnyAsync(m => m.ExternalId != null && m.ExternalId.StartsWith("kp-")))
        {
            var sync = scope.ServiceProvider.GetRequiredService<MediaSyncService>();
            var kino = scope.ServiceProvider.GetRequiredService<KinoService>();
            var count = await sync.SyncPopularAsync(kino);
            app.Logger.LogInformation("Каталог наполнен с Кинопоиска: {Count} записей", count);
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Не удалось наполнить каталог из Кинопоиска — запустится при следующем старте");
    }

    // Догружаем музыку (Wikimedia Commons) и клипы (Rutube), если их ещё нет.
    try
    {
        await scope.ServiceProvider.GetRequiredService<SeedService>().SeedIfEmptyAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Не удалось дозаполнить каталог музыкой и клипами — запустится при следующем старте");
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
