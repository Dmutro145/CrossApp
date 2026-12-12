using System.Globalization;
using Core.Dto;

namespace Core.Import;

public static class ProductCsvImporter
{
    // Роздільник — крапка з комою: не конфліктує з комою в назвах товарів.
    private const char Separator = ';';

    public static ImportResult<ProductDto> Load(string path, Action<string>? onSkipped = null)
    {
        var items = new List<ProductDto>();
        var errors = new List<string>();

        string[] lines = File.ReadAllLines(path);

        for (int i = 0; i < lines.Length; i++)
        {
            int number = i + 1;
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            if (number == 1 && line.StartsWith("id", StringComparison.OrdinalIgnoreCase))
                continue; // рядок заголовків

            switch (ParseLine(line))
            {
                case ParseOk ok:
                    items.Add(ok.Value);
                    break;
                case ParseFailed failed:
                    {
                        string message = $"рядок {number}: {failed.Reason}";
                        errors.Add(message);
                        onSkipped?.Invoke(message);   //lab6 extra: звіт про пропущений рядок
                        break;
                    }
            }
        }

        return new ImportResult<ProductDto>(items, errors);
    }

    private static ParseOutcome ParseLine(string line)
    {
        string[] parts = line.Split(Separator, StringSplitOptions.TrimEntries);

        return parts switch
        {   //1-й патерн
            { Length: < 3 } => new ParseFailed($"очікую 3 колонки, отримав {parts.Length}"),
            //2-й патерн
            ["", _, _] or [_, "", _]
                => new ParseFailed("ID або назва порожні"),
            //3-й патерн
            [_, _, var price] when !decimal.TryParse(price, NumberStyles.AllowDecimalPoint,
                                                     CultureInfo.InvariantCulture, out _)
                => new ParseFailed($"ціна '{price}' не є невід'ємним числом"),

            [var id, var name, var price]
                => new ParseOk(new ProductDto(id, name,
                       decimal.Parse(price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture))),

            _ => new ParseFailed($"занадто багато колонок: {parts.Length}")
        };
    }

    private abstract record ParseOutcome;
    private sealed record ParseOk(ProductDto Value) : ParseOutcome;
    private sealed record ParseFailed(string Reason) : ParseOutcome;
}
