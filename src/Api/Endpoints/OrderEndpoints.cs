using System.Security.Cryptography;
using Api.Contracts;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapGet("/", (IOrderStore store) =>
            TypedResults.Ok(store.List()
                .OrderBy(o => o.CreatedAt)
                .Select(o => o.ToResponse())
                .ToList()));

        group.MapGet("/{id}", Results<Ok<OrderResponse>, NotFound> (string id, IOrderStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToResponse())
                : TypedResults.NotFound());
                group.MapGet("/{id}/total", Results<Ok<OrderTotalResponse>, NotFound> (string id, IOrderStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(new OrderTotalResponse(found.Id, found.Total))
                : TypedResults.NotFound());
        group.MapPost("/", Results<Created<OrderResponse>, ValidationProblem>
            (SaveOrderRequest request, IOrderStore store) =>
        {
            if (!request.TryValidate(out var errors)) return TypedResults.ValidationProblem(errors);

            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Build(id, request);
            store.Add(created);
            return TypedResults.Created($"/api/orders/{created.Id}", created.ToResponse());
        });

        group.MapPut("/{id}", Results<Ok<OrderResponse>, NotFound, Conflict, ValidationProblem>
            (string id, SaveOrderRequest request, IOrderStore store) =>
        {
            if (!request.TryValidate(out var errors)) return TypedResults.ValidationProblem(errors);
            if (store.GetById(id) is not { } existing) return TypedResults.NotFound();
            if (existing.Status != OrderStatus.Draft) return TypedResults.Conflict();

            // PUT замінює стан повністю, але id і дата створення зберігаються
            var replacement = Build(existing.Id, request, existing.CreatedAt);
            store.Update(replacement);
            return TypedResults.Ok(replacement.ToResponse());
        });

        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, IOrderStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());
    }

    private static Order Build(string id, SaveOrderRequest request, DateTimeOffset? createdAt = null)
    {
        var order = Order.Create(id, request.Customer, createdAt);

        foreach (var line in request.Lines)
            order.AddLine(line.ProductId, line.ProductName, line.Price, line.Quantity);

        return order;
    }
}