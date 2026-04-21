using System.Text.Json.Serialization;

namespace TerminalDictionary.Models;

public class TerminalDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("city_code")]
    public int CityCode { get; set; }

    [JsonPropertyName("uuid")]
    public string? Uuid { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("country_code")]
    public string CountryCode { get; set; } = string.Empty;

    [JsonPropertyName("coordinates")]
    public CoordinatesDto? Coordinates { get; set; }

    [JsonPropertyName("address_region")]
    public string? AddressRegion { get; set; }

    [JsonPropertyName("address_city")]
    public string? AddressCity { get; set; }

    [JsonPropertyName("address_street")]
    public string? AddressStreet { get; set; }

    [JsonPropertyName("address_house_number")]
    public string? AddressHouseNumber { get; set; }

    [JsonPropertyName("address_apartment")]
    public int? AddressApartment { get; set; }

    [JsonPropertyName("work_time")]
    public string WorkTime { get; set; } = string.Empty;

    [JsonPropertyName("phones")]
    public PhonesDto? Phones { get; set; }
}

public class CoordinatesDto
{
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }
}

public class PhonesDto
{
    [JsonPropertyName("phone_number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [JsonPropertyName("additional")]
    public string? Additional { get; set; }
}
