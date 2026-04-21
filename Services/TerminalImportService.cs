using System.Data;
using System.Text.Json;
using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TerminalDictionary.Data;
using TerminalDictionary.Entities;
using TerminalDictionary.Models;

namespace TerminalDictionary.Services;

public class TerminalImportService : ITerminalImportService
{
    private readonly IDbContextFactory<TerminalDictionaryDbContext> _contextFactory;
    private readonly ILogger<TerminalImportService> _logger;
    private readonly IWebHostEnvironment _env;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public TerminalImportService(
        IDbContextFactory<TerminalDictionaryDbContext> contextFactory,
        ILogger<TerminalImportService> logger,
        IWebHostEnvironment env)
    {
        _contextFactory = contextFactory;
        _logger = logger;
        _env = env;
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_env.ContentRootPath, "files", "terminals.json");

        _logger.LogInformation("Начало импорта терминалов из {FilePath}", filePath);

        if (!File.Exists(filePath))
        {
            _logger.LogError("Файл терминалов не найден: {FilePath}", filePath);
            return;
        }

        List<TerminalDto> terminals;
        try
        {
            await using var stream = File.OpenRead(filePath);
            terminals = await JsonSerializer.DeserializeAsync<List<TerminalDto>>(
                            stream, JsonOptions, cancellationToken)
                        ?? [];

            _logger.LogInformation("Загружено {Count} терминалов из JSON", terminals.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка импорта: {Exception}", ex.Message);
            return;
        }

        await using var ctx = await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Открываем соединение явно — транзакция, TRUNCATE и BulkInsert
        // должны работать через одно и то же физическое соединение.
        await ctx.Database.OpenConnectionAsync(cancellationToken);
        var connection = ctx.Database.GetDbConnection();

        await using var transaction = await ctx.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);
        try
        {
            // 1. Считаем и чистим в рамках транзакции
            int oldCount;
            await using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction.GetDbTransaction();
                cmd.CommandText = "SELECT COUNT(*) FROM offices";
                var scalar = await cmd.ExecuteScalarAsync(cancellationToken);
                oldCount = Convert.ToInt32(scalar);
            }

            await ctx.Database.ExecuteSqlRawAsync(
                "TRUNCATE TABLE phones, offices RESTART IDENTITY CASCADE",
                cancellationToken);

            _logger.LogInformation("Удалено {OldCount} старых записей", oldCount);

            // 2. bulk insert офисов
            var (offices, phones) = MapToEntities(terminals);
            // EFCore.BulkExtensions для PostgreSQL использует соединение из контекста.
            // Передаём контекст с уже открытой транзакцией — вставка идёт в неё.
            await ctx.BulkInsertAsync(offices, cancellationToken: cancellationToken);

            // 3. Получаем назначенные Id через ADO.NET в той же транзакции ───
            var idByUuid = new Dictionary<string, int>();
            var idByCodeCity = new Dictionary<string, int>();
            var duplicateErrors = new List<string>();

            await using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction.GetDbTransaction();
                cmd.CommandText = "SELECT id, uuid, code, city_code FROM offices";
                await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var id = reader.GetInt32(0);
                    var uuid = reader.IsDBNull(1) ? null : reader.GetString(1);
                    var code = reader.IsDBNull(2) ? null : reader.GetString(2);
                    var cityCode = reader.GetInt32(3);

                    if (uuid != null)
                    {
                        if (idByUuid.ContainsKey(uuid))
                        {
                            duplicateErrors.Add($"Duplicate Uuid '{uuid}': offices Id={idByUuid[uuid]} and Id={id}");
                            continue;
                        }
                        idByUuid[uuid] = id;
                    }
                    else
                    {
                        var key = $"{cityCode}:{(code ?? string.Empty).Trim().ToLowerInvariant()}";

                        if (idByCodeCity.ContainsKey(key))
                        {
                            duplicateErrors.Add($"Duplicate fallback key '{key}': offices Id={idByCodeCity[key]} and Id={id}");
                            continue;
                        }
                        idByCodeCity[key] = id;
                    }
                }
            }

            if (duplicateErrors.Count > 0)
            {
                var summary = string.Join("; ", duplicateErrors.Take(5));
                if (duplicateErrors.Count > 5) summary += $"... (+{duplicateErrors.Count - 5})";

                _logger.LogError("Нарушение уникальности ключей офисов: {Errors}. Импорт отменён.", summary);
                throw new InvalidOperationException($"Office identifier collision: {summary}");
            }

            // 4. Проставляем OfficeId и вставляем телефоны
            var validPhones = new List<Phone>(phones.Count);
            var skippedPhones = 0;

            for (var i = 0; i < offices.Count; i++)
            {
                var office = offices[i];
                var phone = phones[i];

                if (string.IsNullOrWhiteSpace(phone.PhoneNumber))
                    continue;

                int? matchedOfficeId = null;
                if (office.Uuid != null && idByUuid.TryGetValue(office.Uuid, out var uuidId))
                {
                    matchedOfficeId = uuidId;
                }
                else if (office.Uuid == null)
                {
                    var fallbackKey = $"{office.CityCode}:{(office.Code ?? string.Empty).Trim().ToLowerInvariant()}";
                    if (idByCodeCity.TryGetValue(fallbackKey, out var codeId))
                    {
                        matchedOfficeId = codeId;
                    }
                }

                if (matchedOfficeId == null)
                {
                    skippedPhones++;
                    _logger.LogWarning("Телефон '{Phone}' пропущен: не найден офис (Uuid={Uuid}, CityCode={CityCode}, Code={Code})",
                        phone.PhoneNumber,
                        office.Uuid ?? "null",
                        office.CityCode,
                        office.Code ?? "null");
                    continue;
                }

                phone.OfficeId = matchedOfficeId.Value;
                validPhones.Add(phone);
            }

            if (skippedPhones > 0)
            {
                _logger.LogWarning("Импорт завершён с предупреждениями: {Skipped} телефонов не сопоставлены с офисами", skippedPhones);
            }

            if (validPhones.Count > 0)
                await ctx.BulkInsertAsync(validPhones, cancellationToken: cancellationToken);

            // 5. Фиксируем всё атомарно
            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Сохранено {NewCount} новых терминалов", offices.Count);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Ошибка импорта: {Exception}", ex.Message);
            throw;
        }
    }

    private static (List<Office> offices, List<Phone> phones) MapToEntities(List<TerminalDto> dtos)
    {
        var offices = new List<Office>(dtos.Count);
        var phones = new List<Phone>(dtos.Count);

        foreach (var dto in dtos)
        {
            OfficeType? type = dto.Type?.ToUpperInvariant() switch
            {
                "PVZ" => OfficeType.PVZ,
                "POSTAMAT" => OfficeType.POSTAMAT,
                "WAREHOUSE" => OfficeType.WAREHOUSE,
                _ => null
            };

            offices.Add(new Office
            {
                Code = dto.Code,
                CityCode = dto.CityCode,
                Uuid = dto.Uuid,
                Type = type,
                CountryCode = dto.CountryCode ?? string.Empty,
                AddressRegion = dto.AddressRegion,
                AddressCity = dto.AddressCity,
                AddressStreet = dto.AddressStreet,
                AddressHouseNumber = dto.AddressHouseNumber,
                AddressApartment = dto.AddressApartment,
                WorkTime = dto.WorkTime ?? string.Empty,
                Coordinates = new Coordinates
                {
                    Latitude = dto.Coordinates?.Latitude ?? 0,
                    Longitude = dto.Coordinates?.Longitude ?? 0
                }
            });

            phones.Add(new Phone
            {
                PhoneNumber = dto.Phones?.PhoneNumber ?? string.Empty,
                Additional = dto.Phones?.Additional
            });
        }

        return (offices, phones);
    }
}
