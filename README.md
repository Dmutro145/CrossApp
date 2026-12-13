# CrossApp
Наскрізний проєкт з крос-платформного програмування.

Предметна область:Замовлення. Сутності: Customer, Product, Order, OrderLine.
Призначення: оформлення замовлень клієнтів та підрахунок їх сум.
## Запуск
dotnet build

dotnet run --project src/Cli
## Середовище
.NET SDK 10.0.401, Windows 11 x64 (RID: win-x64)

## Порівняння розміру self-contained публікацій

| RID       | Розмір каталогу publish      |
| win-x64    | ≈ 76.8 MB (80 564 821 байт) |
| linux-x64 | ≈ 78.8 MB (82 621 721 байт) |

## Лабораторна робота 2 — Core + Cli

### Порівняння режимів публікації (лаб. 2)

| RID | Режим | Розмір publish | Потрібен runtime |
|-----|-------|-----------------|-------------------|
| win-x64 | self-contained | ≈76.85 МБ | ні |
| win-x64 | framework-dependent | ≈0.19 МБ | так (.NET 10) |

**Self-contained**
 включає копію .NET runtime — застосунок запускається на будь-якій машині без попередньо встановленого .NET, але каталог значно більший.
**Framework-dependent**
 містить лише код і залежності NuGet — розмір мінімальний, але потребує сумісного .NET 10 runtime на цільовій машині.

### Multi-targeting
Бібліотека Core успішно зібрана під два TFM (net8.0 і net10.0) — SDK 10.0.401 має необхідні targeting packs, додаткове встановлення не знадобилось.

## Лабораторна робота 3 — records, імпорт CSV

Формат `data/sample.csv`: роздільник `;`, перший рядок — заголовок (`id;name;price`),
кодування UTF-8, ціна з крапкою як десятковим роздільником (InvariantCulture).
У файлі навмисно є 3 пошкоджені рядки (12 — мало колонок, 13 — нечислова ціна,
14 — порожня назва): вони перевіряють, що імпорт не падає на поганих даних.
Extra
JSON importer (.csv / .json через switch expression)
Mixed CSV importer (P;..., C;...)
Import statistics (total / accepted / skipped / error %)

Запуск: `dotnet run --project src/Cli` (з кореня репозиторію)
або `dotnet run --project src/Cli -- шлях/до/файлу.csv`.

## Лабораторна 4: доменна модель

Сутності: `Order` та `OrderLine` у `src/Core/Domain`.
Records з лаби 3 (`ProductDto`, `CustomerDto`) лишаються DTO; додано `OrderDto` і `OrderLineDto`.

### Інваріанти
- Id замовлення не порожній (`Order.Create`, `ArgumentException`)
- Id клієнта не порожній (`Order.Create`, `ArgumentException`)
- Id товару в рядку не порожній (`OrderLine.Create`, `ArgumentException`)
- Назва товару в рядку не порожня (`OrderLine.Create`, `ArgumentException`)
- Ціна не від'ємна (`OrderLine.Create`, `ArgumentOutOfRangeException`)
- Кількість у рядку більша за нуль (`OrderLine.Create`, `ArgumentOutOfRangeException`)
- Не можна додати рядок до підтвердженого замовлення (`Order.AddLine`, `InvalidOperationException`)
- Не можна підтвердити порожнє замовлення (`Order.Confirm`, `InvalidOperationException`)
- Не можна підтвердити замовлення повторно (`Order.Confirm`, `InvalidOperationException`)
- `FromDto` відновлює сутність через `Create` / `AddLine` / `Confirm`, тобто з тими самими перевірками

### Запуск демонстрації
dotnet run --project src/Cli -- --domain

## Лабораторна 5: сервісний шар, два сховища, ручний DI

Інтерфейс: `IOrderStore` (`src/Core/Abstractions`) — `List`, `GetById`, `Add`, `Update`, `Remove`.
Реалізації (`src/Core/Storage`): `InMemoryOrderStore` (словник у пам'яті), `FileOrderStore` (кеш + JSON-файл).
Сервіс: `OrderService` (`src/Core/Services`) — `CreateOrder`, `AddLine`, `Confirm`, `All`, `Find`; залежить лише від `IOrderStore` (конструктор).

Залежності: `Cli → OrderService → IOrderStore → InMemoryOrderStore | FileOrderStore`.
Composition root — `src/Cli/Program.cs`: конкретні сховища створюються тільки там; DI-контейнер не підключено.

На диск іде `OrderDto` (додано поле `Status`, щоб зберігався і стан `Cancelled`).
Файл даних: `data/orders.json` поруч із виконуваним файлом (`src/Cli/bin/Debug/net10.0/data/`).

### Запуск
dotnet run --project src/Cli              # InMemoryOrderStore, дані зникають після виходу
dotnet run --project src/Cli -- --file    # FileOrderStore, дані накопичуються

Сценарій: створити замовлення, додати рядки, підтвердити, показати список, знайти за id, потім сценарій відмови (дубль id, неіснуючий id, повторне підтвердження).
Режими попередніх лабораторних: `-- --domain` (лаб. 4), `-- data/sample.csv` (лаб. 3).

## Лабораторна 6: події, Func, лямбди

Подія `OrderService.Changed` (`EventHandler<OrderChangedEventArgs>`) повідомляє, що замовлення змінилося. `Core` не пише в консоль і файл: як обробити подію, вирішує `Cli`.

Типи в `src/Core/Events`: `OrderChangeKind` (`OrderCreated`, `LineAdded`, `OrderConfirmed`), `OrderChangedEventArgs` (`OrderId`, `Kind`, `LinesCount`, `Total`, `At`).
Подію піднімає приватний `OnChanged` лише після збереження в сховищі, тому при винятку події немає.

Підписники в `Cli`: локальний метод `OnOrderChanged` (консоль і `logs/app.log`) та лямбда-лічильник. Є відписка `-=`. Пошук через `Func<Order, bool>`: `OrderService.Search`.

### Запуск
dotnet run --project src/Cli -- --events

Лог: `src/Cli/bin/Debug/net10.0/logs/app.log`.

## Лабораторна робота 7: звіти через LINQ

Усі запити лежать у `src/Core/Reports/ReportService.cs` і повертають DTO (`OrderLineReport`, `GroupSummary`), а не `Order`. `Cli` лише викликає їх і друкує результат.

Звіти: `report-top` (топ-5 клієнтів за сумою замовлень), `report-big` (замовлення дорожче 1000), `report-groups` (групування за статусом), `report-sum` (кількість, сума, середнє, максимум), `report-empty` (перевірка звітів на порожній послідовності).

Запуск: `dotnet run --project src/Cli -- report-top` (аналогічно `report-big`, `report-groups`, `report-sum`, `report-empty`, `report-lazy`).

### Відкладене виконання (`report-lazy`)

Запит `source.Where(o => o.Total < 1000m)` лише описує умову відбору і не виконується в момент оголошення. Він виконується щоразу, коли його перебирають: у `Count()`, `ToList()` чи `foreach`. Тому перший `query.Count()` дав 7 (до змін у списку), а після `source.Add(...)` другий `query.Count()` пройшов список заново, побачив нове замовлення з сумою 0 і дав 8. Виклик `query.ToList()` один раз фіксує результат у списку `snapshot`, і навіть після `source.Clear()` в ньому лишається 8 елементів, бо `snapshot.Count` читає вже збережену властивість, а не виконує запит повторно.

## Лабораторна робота 8 — async/await, скасування, DomainException, тести
### Запуск тестів
dotnet test
### Перевірка скасування
dotnet run --project src/Cli -- --import --cancel-now   # «Імпорт скасовано.»
Також скасування спрацьовує по Ctrl+C під час імпорту.

## Лабораторна робота 9: шляхи, JSON, конфігурація, secrets

### Порядок джерел конфігурації
Пізніше джерело перекриває попереднє:

1. `src/Cli/appsettings.json`
2. `src/Cli/appsettings.{Environment}.json`
3. user-secrets
4. змінні середовища з префіксом `CROSSAPP_`

Для шляху даних окрема змінна `CROSSAPP_DATA_PATH` має найвищий пріоритет.

### Профілі
Профіль задає змінна `CROSSAPP_ENVIRONMENT` (якщо не задана, `Development`).

| Профіль | Файли | Рівень логування | Розташування даних |
|---|---|---|---|
| Development | `appsettings.json` + `appsettings.Development.json` | Debug | `data/` поруч із програмою |
| Production | `appsettings.json` | Warning | `data/` поруч із програмою |

Рівень логування поки лише читається з конфігурації та виводиться на екран.

### Ключі конфігурації

| Ключ | Змінна середовища | Значення за замовчуванням | Призначення |
|---|---|---|---|
| `EnvironmentName` | `CROSSAPP_EnvironmentName` | `Production` | назва профілю у виводі |
| `Logging:MinimumLevel` | `CROSSAPP_Logging__MinimumLevel` | `Warning` | рівень логування |
| `Storage:DataPath` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | `data` | каталог даних |
| `Storage:FileName` | `CROSSAPP_Storage__FileName` | `orders.json` | файл замовлень |
| `Orders:Currency` | `CROSSAPP_Orders__Currency` | `UAH` | валюта |
| `Integration:ApiKey` | `CROSSAPP_Integration__ApiKey` | не заданий | secret |

Відносний `DataPath` рахується від `AppContext.BaseDirectory`, абсолютний береться як є.
Тому файл даних не залежить від того, з якого каталогу запущено програму.

### Приклади змінних

PowerShell:

```powershell
$env:CROSSAPP_ENVIRONMENT = "Production"
$env:CROSSAPP_DATA_PATH = "$env:TEMP\crossapp-data"
$env:CROSSAPP_Orders__Currency = "USD"
dotnet run --project src/Cli -- export
Remove-Item Env:CROSSAPP_ENVIRONMENT, Env:CROSSAPP_DATA_PATH, Env:CROSSAPP_Orders__Currency
```

bash (змінні діють лише для цієї команди):

```bash
CROSSAPP_ENVIRONMENT=Production CROSSAPP_DATA_PATH=/tmp/crossapp-data CROSSAPP_Orders__Currency=USD \
  dotnet run --project src/Cli -- export
```

### Secret
Ключ не зберігається в репозиторії:

```bash
dotnet user-secrets set "Integration:ApiKey" "<ваш-ключ>" --project src/Cli
dotnet user-secrets list --project src/Cli
```

Файл `secrets.json`:
- Windows: `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`
- Linux / macOS: `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`

Програма виводить лише факт наявності ключа та його довжину.

### Експорт та імпорт
```bash
dotnet run --project src/Cli -- export          # додає демонстраційні замовлення у файл даних
dotnet run --project src/Cli -- --import --file # імпорт із samples/import-orders.json
```

JSON пишеться в camelCase, кирилиця не екранується. Запис атомарний: спочатку `.tmp`, потім `File.Move`.
Для пошкодженого файлу даних виводиться повідомлення без stack trace.

## Лабораторна робота 10: Minimal API

### Запуск
```bash
dotnet run --project src/Api
```
Порт: `http://localhost:5080` (задано в `src/Api/Properties/launchSettings.json`).
У Development доступні Scalar UI `/scalar/v1` та документ `/openapi/v1.json`.
Дані зберігаються в пам'яті та зникають після зупинки API.

### Маршрути

| Метод | Шлях | Тіло | Коди відповідей |
|---|---|---|---|
| GET | `/health` | немає | 200 |
| GET | `/api/orders` | немає | 200 |
| GET | `/api/orders/{id}` | немає | 200, 404 |
| GET | `/api/orders/{id}/total` | немає | 200, 404 |
| POST | `/api/orders` | `SaveOrderRequest` | 201, 400 |
| PUT | `/api/orders/{id}` | `SaveOrderRequest` | 200, 400, 404, 409 |
| DELETE | `/api/orders/{id}` | немає | 204, 404 |

### Приклади curl (bash)

```bash
# створити (201 + Location)
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customer":"C-100","lines":[{"productId":"P-1","productName":"Цемент","price":185.5,"quantity":4}]}'

# помилка валідації (400)
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customer":"","lines":[]}'

# отримати, сума, видалити (замініть {id})
curl -i http://localhost:5080/api/orders/{id}
curl -i http://localhost:5080/api/orders/{id}/total
curl -i -X DELETE http://localhost:5080/api/orders/{id}
```

У PowerShell тіло передається через конвеєр:

```powershell
'{"customer":"C-100","lines":[{"productId":"P-1","productName":"Cement","price":185.5,"quantity":4}]}' | curl.exe -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" --data-binary "@-"
```

## Лабораторна робота 11: EF Core + SQLite

Сховище замінено на SQLite через `EfOrderStore` (`src/Infrastructure`), що реалізує незмінений `IOrderStore`.
Core не залежить від EF Core, маршрути та формат JSON з лаби 10 не змінилися.

Залежності: `Api → Infrastructure → Core`.
Схема: `Orders` (1) — (N) `OrderLines`, зовнішній ключ `OrderId`, `ON DELETE CASCADE`.

### Рядок підключення
Ключ `ConnectionStrings:AppDb` у `src/Api/appsettings.json` (за замовчуванням `Data Source=data/app.db`).
Змінна середовища: `ConnectionStrings__AppDb`. Відносний шлях рахується від `ContentRootPath`
(для Api це `src/Api`), тому файл БД: `src/Api/data/app.db`. Каталог створюється автоматично.

### Міграції
Інструмент (один раз на машину): `dotnet tool install --global dotnet-ef --version "10.*"`

```bash
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
dotnet ef migrations script --project src/Infrastructure --startup-project src/Api
```

У Development міграції також застосовуються автоматично під час старту Api. Файли міграцій у git, файл БД — ні.

### Як скинути БД
```bash
dotnet ef database drop --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
Або вручну видалити `src/Api/data/app.db*` (разом із `-shm` і `-wal`) і виконати `database update`.

### Перегляд БД
`sqlite3 src/Api/data/app.db ".tables"` або DB Browser for SQLite.

## Лабораторна 12. Blazor-клієнт (src/Web)

**Шаблон:** Blazor Web App, .NET 10, режим **Interactive Server** (`--interactivity Server --all-interactive`).

**Де виконується код:** компоненти (`.razor`) і C#-код сторінок виконуються **на сервері Web** (процес на порту 5090).
Браузер отримує лише HTML і оновлення інтерфейсу через з'єднання **SignalR**.
Виклики до Api робить сервер Web (`HttpClient`), тобто це запит **сервер → сервер**, а не з браузера.

**Залежності:** `Web` не посилається на `Infrastructure` і не містить рядка підключення до БД.
Він знає лише базову адресу Api та JSON-контракт `/api/orders`.

**CORS:** в Api налаштована політика `Web` з origin із ключа `Cors:WebOrigin` (`http://localhost:5090`), а `UseCors("Web")` викликається перед `MapOrders()`.
Вона потрібна клієнту, код якого виконується **в браузері** (Blazor WebAssembly або будь-який SPA з іншим origin): браузер блокує такі запити, поки Api не дозволить цей origin.
У режимі **Interactive Server** запит до Api робить сервер Web (`HttpClient`), а не браузер, тому механізм CORS до нього не застосовується, і Web працює навіть без цієї політики.
Scalar теж працює без CORS, бо відкривається з того самого origin, що й Api (5080).
CORS не замінює автентифікацію, авторизацію чи валідацію: це лише браузерний механізм контролю міжджерельних запитів.

### Порти і конфігурація

| Процес | Проєкт | Адреса | Роль |
|---|---|---|---|
| Api | `src/Api` | http://localhost:5080 | HTTP-контракт, бізнес-правила, SQLite |
| Web | `src/Web` | http://localhost:5090 | Blazor Web App (Interactive Server), клієнт Api |

| Ключ | Файл | Значення | Призначення |
|---|---|---|---|
| `Api:BaseUrl` | `src/Web/appsettings.json` | `http://localhost:5080` | базова адреса Api для `OrdersApiClient` (`AddHttpClient`) |
| `Cors:WebOrigin` | `src/Api/appsettings.json` | `http://localhost:5090` | origin, дозволений у CORS-політиці Api |

### Запуск (два термінали)

```
# Термінал 1
dotnet run --project src/Api --urls http://localhost:5080

# Термінал 2
dotnet run --project src/Web --urls http://localhost:5090
```

Перевірка контракту: `curl -s http://localhost:5080/api/orders`. Scalar UI: http://localhost:5080/scalar/v1.
Очікувані рядки в терміналах: `Now listening on: http://localhost:5080` (Api) і `Now listening on: http://localhost:5090` (Web).

### Сторінки Web

| Сторінка | Маршрут UI | Виклик Api | Код відповіді |
|---|---|---|---|
| Список замовлень | `/orders` | `GET /api/orders` | 200 |
| Нове замовлення | `/orders/new` | `POST /api/orders` | 201, 400 |
| Редагування | `/orders/{id}` | `GET /api/orders/{id}`, `PUT /api/orders/{id}` | 200, 404, 400, 409 |

Недоступний Api показується повідомленням «Api недоступний. Перевірте, чи запущено src/Api.»

![Список замовлень](docs/lab12-list.png)

## Лабораторна 13
## Архітектура

Залежності спрямовані всередину, до доменної моделі (`A -> B` означає «A посилається на B»).

```
Core            -> нічого з наших проєктів
Infrastructure  -> Core
Api             -> Core, Infrastructure
Cli             -> Core
Web             -> лише HTTP-контракт Api (без ProjectReference)
Core.Tests      -> Core
```

Інверсія залежностей: інтерфейс `IOrderStore` оголошено в `Core`, реалізація `EfOrderStore` лежить в `Infrastructure`, а з'єднує їх DI в `src/Api/Program.cs`.

## Запуск у Docker (лаб. 14)

Потрібен Docker Desktop (або Podman) з Compose.

```
docker compose up --build -d
docker compose ps
curl http://localhost:8080/health
```

Api: `http://localhost:8080/api/orders`. Зупинка: `docker compose down`.

Web запускається на хості (PowerShell), адреса `http://localhost:5090/orders`:

```
$env:Api__BaseUrl="http://localhost:8080"
dotnet run --project src/Web
```

**Зайнятий порт 8080** (код не змінюється):

```
$env:API_PORT="8081"
docker compose up -d
```

У цьому разі для Web вкажіть `Api__BaseUrl=http://localhost:8081`.

**Дані.** SQLite лежить у `./data/app.db` на хості (bind mount `./data:/app/data`), тому зберігається після `docker compose down` і `up`.

**Конфігурація** передається через environment: `ConnectionStrings__AppDb`, `Cors__WebOrigin`, `ASPNETCORE_URLS`.

**Міграції** застосовуються під час старту Api (`Database.Migrate()` у `Program.cs`): для навчального проєкту з одним контейнером це найпростіший спосіб, і EF-інструменти в образі не потрібні.

Scalar доступний лише в режимі Development, тому в контейнері він вимкнений.