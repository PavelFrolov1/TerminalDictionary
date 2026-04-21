namespace TerminalDictionary.Models;

public class OfficeResponse
{
    public int Id { get; set; }
    public string? Code { get; set; }
    public int CityCode { get; set; }
    public string? Uuid { get; set; }
    public string? Type { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public CoordinatesResponse? Coordinates { get; set; }
    public string? AddressRegion { get; set; }
    public string? AddressCity { get; set; }
    public string? AddressStreet { get; set; }
    public string? AddressHouseNumber { get; set; }
    public int? AddressApartment { get; set; }
    public string WorkTime { get; set; } = string.Empty;
    public PhoneResponse? Phone { get; set; }
}

public class CoordinatesResponse
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class PhoneResponse
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Additional { get; set; }
}

public class CityIdResponse
{
    public int CityCode { get; set; }
    public string? AddressCity { get; set; }
    public string? AddressRegion { get; set; }
}
