namespace Api.Contracts;

public sealed record SaveOrderLineRequest(string ProductId, string ProductName, decimal Price, int Quantity);

public sealed record SaveOrderRequest(string Customer, List<SaveOrderLineRequest> Lines)
{
    private const int MaxIdLength = 50;
    private const int MaxNameLength = 200;
    private const int MaxLines = 100;
    private const decimal MaxPrice = 1_000_000_000m;
    private const int MaxQuantity = 1_000_000;

    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(Customer) || Customer.Length > MaxIdLength)
            found[nameof(Customer)] = [$"Клієнт обов'язковий, до {MaxIdLength} символів."];

        if (Lines is null || Lines.Count == 0 || Lines.Count > MaxLines)
            found[nameof(Lines)] = [$"Замовлення має містити від 1 до {MaxLines} рядків."];
        else
            for (var i = 0; i < Lines.Count; i++)
                ValidateLine(Lines[i], $"{nameof(Lines)}[{i}]", found);

        errors = found;
        return found.Count == 0;
    }

    private static void ValidateLine(SaveOrderLineRequest? line, string key, Dictionary<string, string[]> found)
    {
        if (line is null)
        {
            found[key] = ["Рядок замовлення не може бути порожнім."];
            return;
        }

        if (string.IsNullOrWhiteSpace(line.ProductId) || line.ProductId.Length > MaxIdLength)
            found[$"{key}.{nameof(line.ProductId)}"] = [$"Id товару обов'язковий, до {MaxIdLength} символів."];

        if (string.IsNullOrWhiteSpace(line.ProductName) || line.ProductName.Length > MaxNameLength)
            found[$"{key}.{nameof(line.ProductName)}"] = [$"Назва товару обов'язкова, до {MaxNameLength} символів."];

        if (line.Price <= 0 || line.Price > MaxPrice)
            found[$"{key}.{nameof(line.Price)}"] = [$"Ціна має бути більшою за 0 і не більшою за {MaxPrice}."];

        if (line.Quantity <= 0 || line.Quantity > MaxQuantity)
            found[$"{key}.{nameof(line.Quantity)}"] = [$"Кількість має бути від 1 до {MaxQuantity}."];
    }
}
