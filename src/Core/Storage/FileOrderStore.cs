using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class FileOrderStore(string path) : IOrderStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly Dictionary<string, Order> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _path = Path.GetFullPath(path);
    private bool _loaded;
    private readonly object _sync = new();

    private void EnsureLoaded()
    {
        if (_loaded) return;

        if (File.Exists(_path))
        {
            try
            {
                var dtos = JsonSerializer.Deserialize<List<OrderDto>>(File.ReadAllText(_path), Options) ?? [];
                _cache.Clear();
                foreach (var dto in dtos)
                {
                    var order = Order.FromDto(dto); // повторно перевіряє інваріанти
                    _cache[order.Id] = order;
                }
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or DomainException)
            {
                throw new DomainException($"Файл даних пошкоджений: {_path}. {ex.Message}", ex);
            }
        }

        _loaded = true;
    }

    // атомарний запис: спершу тимчасовий файл, потім заміна основного
    private void Flush()
    {
        var dtos = _cache.Values.Select(o => o.ToDto()).ToList();
        var tmp = _path + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(tmp, JsonSerializer.Serialize(dtos, Options));
        File.Move(tmp, _path, overwrite: true);
    }

        public IReadOnlyList<Order> List()
    {
        lock (_sync)
        {
            EnsureLoaded();
            return _cache.Values.ToList();
        }
    }

    public Order? GetById(string id)
    {
        lock (_sync)
        {
            EnsureLoaded();
            return _cache.GetValueOrDefault(id);
        }
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        lock (_sync)
        {
            EnsureLoaded();

            if (!_cache.TryAdd(order.Id, order))
                throw new DomainException($"Замовлення з id={order.Id} уже існує.");

            Flush();
        }
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        lock (_sync)
        {
            EnsureLoaded();
            _cache[order.Id] = order;
            Flush();
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
        {
            EnsureLoaded();
            if (!_cache.Remove(id)) return false;
            Flush();
            return true;
        }
    }
}