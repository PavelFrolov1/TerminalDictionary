using Microsoft.AspNetCore.Mvc;
using TerminalDictionary.Models;
using TerminalDictionary.Services;

namespace TerminalDictionary.Controllers;

/// <summary>
/// Справочник терминалов.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OfficesController : ControllerBase
{
    private readonly IOfficeRepository _repository;
    private readonly ILogger<OfficesController> _logger;

    public OfficesController(IOfficeRepository repository, ILogger<OfficesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Поиск терминалов по названию города и области.
    /// </summary>
    /// <param name="city">Название города (частичное совпадение, регистронезависимо)</param>
    /// <param name="region">Название области (частичное совпадение, регистронезависимо)</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Список офисов, найденных в указанном городе и области</returns>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<OfficeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<OfficeResponse>>> SearchByCity(
        [FromQuery] string city,
        [FromQuery] string region,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(region))
            return BadRequest(new ValidationProblemDetails
            {
                Detail = "Параметры 'city' и 'region' обязательны."
            });

        var offices = await _repository.FindByCityAndRegionAsync(city, region, cancellationToken);

        var response = offices.Select(o => new OfficeResponse
        {
            Id                 = o.Id,
            Code               = o.Code,
            CityCode           = o.CityCode,
            Uuid               = o.Uuid,
            Type               = o.Type?.ToString(),
            CountryCode        = o.CountryCode,
            AddressRegion      = o.AddressRegion,
            AddressCity        = o.AddressCity,
            AddressStreet      = o.AddressStreet,
            AddressHouseNumber = o.AddressHouseNumber,
            AddressApartment   = o.AddressApartment,
            WorkTime           = o.WorkTime,
            Coordinates = o.Coordinates is null ? null : new CoordinatesResponse
            {
                Latitude  = o.Coordinates.Latitude,
                Longitude = o.Coordinates.Longitude
            },
            Phone = o.Phones is null ? null : new PhoneResponse
            {
                PhoneNumber = o.Phones.PhoneNumber,
                Additional  = o.Phones.Additional
            }
        }).ToList();

        return Ok(response);
    }

    /// <summary>
    /// Поиск идентификатора города (CityCode) по названию города и области.
    /// </summary>
    /// <param name="city">Название города</param>
    /// <param name="region">Название области</param>
    /// <param name="cancellationToken"></param>
    /// <returns>CityCode из первого найденного офиса</returns>
    [HttpGet("city-id")]
    [ProducesResponseType(typeof(CityIdResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CityIdResponse>> GetCityId(
        [FromQuery] string city,
        [FromQuery] string region,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(region))
            return BadRequest(new ValidationProblemDetails
            {
                Detail = "Параметры 'city' и 'region' обязательны."
            });

        var office = await _repository.FindCityCodeAsync(city, region, cancellationToken);

        if (office is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title  = "Город не найден",
                Detail = $"Город '{city}' в области '{region}' не найден в справочнике."
            });

        return Ok(new CityIdResponse
        {
            CityCode      = office.CityCode,
            AddressCity   = office.AddressCity,
            AddressRegion = office.AddressRegion
        });
    }
}
