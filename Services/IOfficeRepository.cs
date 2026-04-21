using TerminalDictionary.Entities;

namespace TerminalDictionary.Services;

public interface IOfficeRepository
{
    /// <summary>
    /// Поиск терминалов по названию города и области (регистронезависимый).
    /// </summary>
    Task<IReadOnlyList<Office>> FindByCityAndRegionAsync(
        string city,
        string region,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Поиск идентификатора города (CityCode) по названию города и области.
    /// Возвращает первое совпадение или null.
    /// </summary>
    Task<Office?> FindCityCodeAsync(
        string city,
        string region,
        CancellationToken cancellationToken = default);
}
