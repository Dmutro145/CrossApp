using Core.Domain;

namespace Api.Contracts;

public sealed record OrderLineResponse(string ProductId, string ProductName, decimal Price, int Quantity);

public sealed record OrderResponse(
    string Id,
    string Customer,
    DateTimeOffset CreatedAt,
    string Status,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Total);
public sealed record OrderTotalResponse(string Id, decimal Total);

public static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order) => new(
        order.Id,
        order.CustomerId,
        order.CreatedAt,
        order.Status.ToString(),
        order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.Name, l.Price, l.Quantity)).ToList(),
        order.Total);
}
