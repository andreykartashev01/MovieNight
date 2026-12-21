using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MovieNight.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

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
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
