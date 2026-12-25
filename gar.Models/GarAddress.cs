namespace gar.Models;

public class GarAddress
{
    public long ObjectId { get; set; }
    public Guid ObjectGuid { get; set; }
    public long? ParentObjectId { get; set; }

    public short Level { get; set; }
    public string RegionCode { get; set; } = string.Empty;
    public string? Path { get; set; }

    public string FullAddress { get; set; } = string.Empty;
    public string FullAddressSearch { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string? TypeName { get; set; }

    public string? RegionName { get; set; }
    public string? AreaName { get; set; }
    public string? CityName { get; set; }
    public string? SettlementName { get; set; }
    public string? StreetName { get; set; }
    public string? HouseNumber { get; set; }
    public string? ApartmentNumber { get; set; }

    public string? PostalCode { get; set; }
    public string? Oktmo { get; set; }
    public string? Okato { get; set; }
    public string? IfnsFl { get; set; }
    public string? CadastralNumber { get; set; }

    public bool IsActive { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}