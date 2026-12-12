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
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Замовлення не знайдено - можливо, його вже видалили.");
            if (response.StatusCode == HttpStatusCode.Conflict)
                return new ApiResult(false, "Конфлікт: змінювати можна лише замовлення у статусі Draft.");
            if (response.StatusCode != HttpStatusCode.BadRequest)
                return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(false, "Дані не пройшли перевірку.", problem?.Errors);
        }
        catch (HttpRequestException) // Api не запущений або недоступний по мережі
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}