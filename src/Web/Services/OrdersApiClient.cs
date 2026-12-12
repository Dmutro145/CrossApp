using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<List<OrderModel>> ListAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<List<OrderModel>>("api/orders", ct) ?? [];

    // 404 -> null: це "немає такого", а не виняток
    public async Task<OrderModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderModel>(ct);
    }

    public Task<ApiResult> CreateAsync(OrderModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/orders", m, ct);

    public Task<ApiResult> UpdateAsync(OrderModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/orders/{m.Id}", m, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, OrderModel model, CancellationToken ct)
    {
        try
        {
            // SaveOrderRequest в Api: лише customer + lines
            var body = new { customer = model.Customer, lines = model.Lines };
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode) return new ApiResult(true);

            var problem = await ReadProblemAsync(response, ct);
            if (problem?.Errors is { Count: > 0 } errors)
                return new ApiResult(false, "Дані не пройшли перевірку.", errors);

            var message = string.Join(": ",
                new[] { problem?.Title, problem?.Detail }.Where(x => !string.IsNullOrWhiteSpace(x)));

            return new ApiResult(false,
                message.Length > 0 ? message : $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException) // Api не запущений або недоступний по мережі
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    // Повідомлення беремо лише з ProblemDetails, а не з тексту винятку
    private static async Task<ProblemResponse?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct) =>
        response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            ? await response.Content.ReadFromJsonAsync<ProblemResponse>(ct)
            : null;
}