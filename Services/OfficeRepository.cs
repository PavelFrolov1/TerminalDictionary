using Microsoft.EntityFrameworkCore;
using TerminalDictionary.Data;
using TerminalDictionary.Entities;

namespace TerminalDictionary.Services;

public class OfficeRepository : IOfficeRepository
{
    private readonly IDbContextFactory<TerminalDictionaryDbContext> _contextFactory;
    private readonly ILogger<OfficeRepository> _logger;

    public OfficeRepository(
        IDbContextFactory<TerminalDictionaryDbContext> contextFactory,
        ILogger<OfficeRepository> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Office>> FindByCityAndRegionAsync(
        string city,
        string region,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Поиск терминалов: город={City}, область={Region}", city, region);

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var result = await context.Offices
            .Include(o => o.Phones)
            .Where(o =>
                EF.Functions.ILike(o.AddressCity!,   $"%{city}%") &&
                EF.Functions.ILike(o.AddressRegion!, $"%{region}%"))
            .OrderBy(o => o.Id)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Найдено {Count} терминалов для города={City}, область={Region}",
            result.Count, city, region);

        return result;
    }

    public async Task<Office?> FindCityCodeAsync(
        string city,
        string region,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Поиск CityCode: город={City}, область={Region}", city, region);

        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var office = await context.Offices
            .Where(o =>
                EF.Functions.ILike(o.AddressCity!,   city)   &&
                EF.Functions.ILike(o.AddressRegion!, region))
            .OrderBy(o => o.CityCode)
            .ThenBy(o => o.Id)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (office is null)
            _logger.LogWarning(
                "CityCode не найден для города={City}, область={Region}", city, region);
        else
            _logger.LogInformation(
                "Найден CityCode={CityCode} для города={City}, область={Region}",
                office.CityCode, city, region);

        return office;
    }
}
