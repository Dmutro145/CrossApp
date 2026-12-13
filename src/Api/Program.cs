using System.Text.Json;
using Api.Endpoints;
using Core;
using Core.Abstractions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Рядок підключення з конфігурації (appsettings + env ConnectionStrings__AppDb)
var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);

if (!Path.IsPathRooted(csb.DataSource))
{
    // відносний шлях - завжди від каталогу застосунку, а не від cwd
    var full = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, csb.DataSource));
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddOpenApi();
// Єдиний стиль імен JSON на межі API
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
builder.Services.AddProblemDetails();                      // формат помилок RFC 9457
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Нерозібране тіло запиту дає чисту відповідь 400 без деталей винятку
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IOrderStore, EfOrderStore>();

var webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? throw new InvalidOperationException("Не задано Cors:WebOrigin");

// CORS потрібен браузерним клієнтам з іншим origin (Blazor WebAssembly).
// Interactive Server викликає Api з сервера Web, тому на нього CORS не впливає.
builder.Services.AddCors(o => o.AddPolicy("Web", p => p
    .WithOrigins(webOrigin)      // точний origin: схема + хост + порт, без слеша в кінці
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();   // виняток не потрапляє клієнту
app.UseStatusCodePages();    // порожні відповіді з помилкою отримують тіло ProblemDetails
app.UseCors("Web");   // до MapOrders(), інакше політика не застосується до маршрутів
app.MapOrders();

using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())   // у Production міграції застосовуються командою ef
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Документація доступна лише під час розробки
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar/v1
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.Run();

// Порушення бізнес-правила - це конфлікт зі станом ресурсу, а не помилка сервера
// (клас має стояти після app.Run(), інакше C# не скомпілює файл)
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException) return false; // решту обробить стандартний 500

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Порушено бізнес-правило",
                Detail = exception.Message
            }
        });
    }
}
