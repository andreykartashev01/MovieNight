using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using MovieNight.Web.Data;
using MovieNight.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddLocalization();

// База данных: для старта — SQLite-файл рядом с проектом
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")
        ?? "Data Source=movienight.db"));

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<KinoService>(c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<MediaSyncService>();

builder.Services.AddHttpClient<ApiClient>(c =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://api:8081";
    c.BaseAddress = new Uri(baseUrl);
});

var supportedCultures = new[] { "ru", "en" };

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("ru");
    options.AddSupportedCultures(supportedCultures);
    options.AddSupportedUICultures(supportedCultures);
});

var app = builder.Build();

Loc.Init(app.Services.GetRequiredService<IStringLocalizerFactory>());

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseRequestLocalization();
app.UseStaticFiles();
app.UseRouting();
app.MapDefaultControllerRoute();

app.Run();
