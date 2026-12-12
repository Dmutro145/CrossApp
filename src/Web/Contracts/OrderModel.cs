using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class OrderLineModel
{
    [Required(ErrorMessage = "Код товару обов'язковий.")]
    [StringLength(50)]
    public string ProductId { get; set; } = "";

    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(200)]
    public string ProductName { get; set; } = "";

    [Range(0.01, 1_000_000_000, ErrorMessage = "Ціна має бути більшою за 0.")]
    public decimal Price { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Кількість має бути від 1.")]
    public int Quantity { get; set; } = 1;
}

public sealed class OrderModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Клієнт обов'язковий.")]
    [StringLength(50, ErrorMessage = "Клієнт: не більше 50 символів.")]
    public string Customer { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
    public string Status { get; set; } = "";

    [MinLength(1, ErrorMessage = "Додайте хоча б один рядок замовлення.")]
    public List<OrderLineModel> Lines { get; set; } = new();

    public decimal Total => Lines.Sum(l => l.Price * l.Quantity);
}
