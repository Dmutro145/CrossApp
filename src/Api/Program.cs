using Api.Endpoints;
using Core;
using Core.Abstractions;
using Core.Storage;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();                      // формат помилок RFC 9457
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Нерозібране тіло запиту дає чисту відповідь 400 без деталей винятку
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();

var app = builder.Build();

app.UseExceptionHandler();   // виняток не потрапляє клієнту
app.UseStatusCodePages();    // порожні 400/404/409 отримують тіло ProblemDetails

// Документація доступна лише під час розробки
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar/v1
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapOrders();

app.Run();

// Порушення бізнес-правила - це конфлікт зі станом ресурсу, а не помилка сервера
// (клас має стояти після app.Run(), інакше C# не скомпілює файл)
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not DomainException) return false; // решту обробить стандартний 500

        context.Response.StatusCode = StatusCodes.Status409Conflict;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Порушено бізнес-правило",
                Detail = exception.Message
            }
        });
    }
}