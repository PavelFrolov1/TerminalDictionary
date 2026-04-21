using Microsoft.EntityFrameworkCore;
using TerminalDictionary.Data;
using TerminalDictionary.Services;

namespace TerminalDictionary;

/// <summary>
/// BackgroundService: создаёт схему БД и запускает импорт терминалов
/// ежедневно в 02:00 MSK. При старте выполняет первый импорт немедленно.
/// </summary>
public class TerminalImportWorker : BackgroundService
{
    private static readonly TimeZoneInfo MoscowTz =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");

    private const int ScheduledHour = 2; // 02:00 MSK

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TerminalImportWorker> _logger;

    public TerminalImportWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<TerminalImportWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TerminalImportWorker запущен");

        await RunImportSafe(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateDelayUntilNextRun();
            _logger.LogInformation(
                "Следующий импорт запланирован через {Delay:hh\\:mm\\:ss} в {Time:HH:mm} MSK",
                delay,
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow.Add(delay), MoscowTz));

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await RunImportSafe(stoppingToken);
        }

        _logger.LogInformation("TerminalImportWorker остановлен");
    }

    private async Task RunImportSafe(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();

            var dbFactory = scope.ServiceProvider
                .GetRequiredService<IDbContextFactory<TerminalDictionaryDbContext>>();
            await using (var db = await dbFactory.CreateDbContextAsync(cancellationToken))
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
            }

            var service = scope.ServiceProvider.GetRequiredService<ITerminalImportService>();
            await service.ImportAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Импорт прерван по сигналу остановки");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка импорта: {Exception}", ex.Message);
        }
    }

    private static TimeSpan CalculateDelayUntilNextRun()
    {
        var nowMoscow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, MoscowTz);
        var nextRun = nowMoscow.Date.AddHours(ScheduledHour);

        if (nowMoscow >= nextRun)
            nextRun = nextRun.AddDays(1);

        var nextRunUtc = TimeZoneInfo.ConvertTimeToUtc(nextRun, MoscowTz);
        return nextRunUtc - DateTime.UtcNow;
    }
}
