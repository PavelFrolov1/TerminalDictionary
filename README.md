# Terminal Dictionary Service

Фоновая служба (.NET 9 / ASP.NET Core) для периодической загрузки справочника терминалов из JSON и предоставления доступа к нему через HTTP API.

---

## Технический стек

| Компонент | Версия |
|---|---|
| C# / .NET | 13 / 9.0 |
| ASP.NET Core | 9.0 |
| Entity Framework Core | 9.0 |
| PostgreSQL (Npgsql) | 16 / 9.0.x |
| EFCore.BulkExtensions | 8.x |
| Swashbuckle (Swagger) | 7.x |

---

## Быстрый старт

### Предварительные требования
- .NET 9 SDK
- PostgreSQL 14+

### Запуск


1. Настроить строку подключения
    Отредактировать src/appsettings.json:
```bash
   "DefaultConnection": "Host=localhost;Port=5432;Database=terminal_dictionary;Username=postgres;Password=YOUR_PASSWORD"
```
(в реальном проекте пароль нужно хранить в .env, user secret и т.п.)

2. Запустить
dotnet run


Приложение поднимется на `http://localhost:5000`.

---

## API

### GET `/api/offices/search`

Поиск терминалов города по названию города и области.

| Параметр | Тип | Обязателен | Описание |
|---|---|---|---|
| `city` | string | Да | Название города (частичное совпадение) |
| `region` | string | Да | Название области (частичное совпадение) |

**Пример запроса:**
```
GET /api/offices/search?city=Москва&region=Московская
```

**Пример ответа `200 OK`:**
```json
[
  {
    "id": 1,
    "code": "MSK001",
    "cityCode": 77,
    "type": "WAREHOUSE",
    "countryCode": "RU",
    "addressRegion": "Московская область",
    "addressCity": "Москва",
    "addressStreet": "ул. Тверская",
    "addressHouseNumber": "1",
    "workTime": "Пн-Пт 09:00-18:00",
    "coordinates": { "latitude": 55.7558, "longitude": 37.6173 },
    "phone": { "phoneNumber": "+7 (495) 123-45-67", "additional": "доб. 100" }
  }
]
```

---

### GET `/api/offices/city-id`

Поиск идентификатора города (CityCode) по названию города и области.

| Параметр | Тип | Обязателен | Описание |
|---|---|---|---|
| `city` | string | Да | Название города |
| `region` | string | Да | Название области |

**Пример запроса:**
```
GET /api/offices/city-id?city=Москва&region=Московская
```

**Пример ответа `200 OK`:**
```json
{
  "cityCode": 77,
  "addressCity": "Москва",
  "addressRegion": "Московская область"
}
```

**Ответ `404 Not Found`** — если город не найден.

---

## Фоновый импорт

- **Расписание:** ежедневно в **02:00 МСК**
- **При старте:** первый импорт запускается **немедленно**
- **Источник:** `/files/terminals.json`
- **Стратегия:** полная очистка таблиц + bulk insert новых записей
- **Graceful shutdown:** импорт прерывается по `CancellationToken`

---

## Схема БД

### Таблица `offices`

| Колонка | Тип | Описание |
|---|---|---|
| `id` | integer PK | Идентификатор |
| `code` | varchar(50) | Код терминала |
| `city_code` | integer | Идентификатор города |
| `uuid` | varchar(36) | UUID |
| `type` | varchar(20) | PVZ / POSTAMAT / WAREHOUSE |
| `country_code` | varchar(10) | Код страны |
| `latitude` | double | Широта |
| `longitude` | double | Долгота |
| `address_region` | varchar(255) | Область |
| `address_city` | varchar(255) | Город |
| `address_street` | varchar(255) | Улица |
| `address_house_number` | varchar(20) | Дом |
| `address_apartment` | integer | Квартира/офис |
| `work_time` | varchar(500) | Режим работы |

**Индексы:** `address_city`, `address_region`, `(address_city, address_region)`, `city_code`, `code`

### Таблица `phones`

| Колонка | Тип | Описание |
|---|---|---|
| `id` | integer PK | Идентификатор |
| `office_id` | integer FK → offices.id | Ссылка на офис |
| `phone_number` | varchar(50) | Номер телефона |
| `additional` | varchar(100) | Доб. номер |
