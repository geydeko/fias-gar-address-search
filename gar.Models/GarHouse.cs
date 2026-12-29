namespace gar.Models;

public sealed class GarHouse
{
    public long ObjectId { get; init; }
    public Guid ObjectGuid { get; init; }
    public long ParentObjectId { get; init; }
    public string? HouseNum { get; init; }
    public string? AddNum1 { get; init; }
    public string? AddNum2 { get; init; }
    public short? HouseType { get; init; }
    public short? AddType1 { get; init; }
    public short? AddType2 { get; init; }
    public string? PostalCode { get; init; }
    public string? CadastralNum { get; init; }
    public string? Oktmo { get; init; }
    public string? Okato { get; set; }
    public string? KladrId { get; set; }
    public string? TaxOffice { get; set; }
}
