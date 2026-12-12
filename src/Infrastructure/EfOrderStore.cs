using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    // Row -> Order: лише через фабрики домену, щоб інваріанти перевірялися
    private static Order ToDomain(OrderRow row)
    {
        var order = Order.Create(row.Id, row.CustomerId, row.CreatedAt);

        foreach (var l in row.Lines.OrderBy(x => x.Id))
            order.AddLine(l.ProductId, l.Name, l.Price, l.Quantity);

        // Статус виставляємо після рядків: до підтвердженого чи скасованого рядки не додати
        if (!Enum.TryParse(row.Status, ignoreCase: true, out OrderStatus status)
            || !Enum.IsDefined(status))
            throw new InvalidOperationException(
                $"У базі невідомий статус '{row.Status}' замовлення {row.Id}");

        switch (status)
        {
            case OrderStatus.Confirmed: order.Confirm(); break;
            case OrderStatus.Cancelled: order.Cancel(); break;
        }

        return order;
    }

    private static OrderRow ToRow(Order o) => new()
    {
        Id = o.Id,
        CustomerId = o.CustomerId,
        CreatedAt = o.CreatedAt,
        Status = o.Status.ToString(),
        Lines = o.Lines.Select(l => new OrderLineRow
        {
            ProductId = l.ProductId,
            Name = l.Name,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };

    public IReadOnlyList<Order> List() =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .AsEnumerable()                       // далі LINQ to Objects
            .OrderBy(o => o.CreatedAt)            // SQLite не сортує DateTimeOffset у SQL
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefault(o => o.Id == id) is { } row
            ? ToDomain(row) : null;

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (db.Orders.Any(o => o.Id == order.Id))
            throw new DomainException($"Замовлення з id={order.Id} уже існує.");

        db.Orders.Add(ToRow(order));
        db.SaveChanges();
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var row = db.Orders.Include(o => o.Lines).SingleOrDefault(o => o.Id == order.Id);
        if (row is null)
        {
            // як у InMemoryOrderStore: Update без запису працює як вставка
            db.Orders.Add(ToRow(order));
        }
        else
        {
            row.CustomerId = order.CustomerId;
            row.Status = order.Status.ToString();
            row.Lines.Clear();                        // старі рядки видаляються як осиротілі
            row.Lines.AddRange(ToRow(order).Lines);
        }

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Orders.SingleOrDefault(o => o.Id == id);
        if (row is null) return false;

        db.Orders.Remove(row);                        // рядки видаляє каскад у БД
        db.SaveChanges();
        return true;
    }
}
