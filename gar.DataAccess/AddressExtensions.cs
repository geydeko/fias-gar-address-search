using System.Text.Json;
using System.Text.Json.Nodes;
using gar.Models;
using Microsoft.Extensions.Logging;

namespace gar.DataAccess;

public static class GarToDaDataMapper
{
    public static DaDataAddressSuggestion ToDaDataSuggestion(this GarAddress gar)
    {
        var unrestrictedValue = string.IsNullOrWhiteSpace(gar.PostalCode)
            ? gar.FullAddress
            : $"{gar.PostalCode}, {gar.FullAddress}";

        var data = new DaDataAddress
        {
            FullAddress = gar.FullAddress,
            PostalCode = gar.PostalCode,
            Country = "Россия",
            CountryIsoCode = "RU",

            Region = gar.RegionName,
            Area = gar.AreaName,
            City = gar.CityName,
            Settlement = gar.SettlementName,
            Street = gar.StreetName,
            House = gar.HouseNumber,
            Flat = gar.ApartmentNumber,

            FiasId = gar.ObjectGuid.ToString(),
            FiasLevel = gar.Level.ToString(),
            FiasActualityState = gar.IsActive ? "0" : "51",

            Oktmo = gar.Oktmo,
            Okato = gar.Okato,

            TaxOffice = gar.IfnsFl,
            TaxOfficeLegal = gar.IfnsFl
        };

        // Заполняем специфичные поля в зависимости от уровня объекта в ГАР
        ApplyLevelSpecificFields(gar, data);

        return new DaDataAddressSuggestion
        {
            Value = gar.FullAddress,
            UnrestrictedValue = unrestrictedValue,
            Data = data
        };
    }

    private static void ApplyLevelSpecificFields(GarAddress gar, DaDataAddress data)
    {
        var guid = gar.ObjectGuid.ToString();
        var nameWithType = string.IsNullOrWhiteSpace(gar.TypeName)
            ? gar.ShortName
            : $"{gar.TypeName} {gar.ShortName}";

        switch (gar.Level)
        {
            case 1: // Регион
                data.RegionFiasId = guid;
                data.RegionType = gar.TypeName;
                data.RegionWithType = nameWithType;
                break;

            case 2 or 3: // Административный или муниципальный район
                data.AreaFiasId = guid;
                data.AreaType = gar.TypeName;
                data.AreaWithType = nameWithType;
                break;

            case 5: // Город
                data.CityFiasId = guid;
                data.CityType = gar.TypeName;
                data.CityWithType = nameWithType;
                break;

            case 6: // Населенный пункт
                data.SettlementFiasId = guid;
                data.SettlementType = gar.TypeName;
                data.SettlementWithType = nameWithType;
                break;

            case 8: // Улица
                data.StreetFiasId = guid;
                data.StreetType = gar.TypeName;
                data.StreetWithType = nameWithType;
                break;

            case 9: // Земельный участок
                data.SteadFiasId = guid;
                data.SteadType = gar.TypeName;
                data.Stead = gar.ShortName;
                data.SteadCadnum = gar.CadastralNumber;
                break;

            case 10: // Дом
                data.HouseFiasId = guid;
                data.HouseType = gar.TypeName;
                data.HouseCadnum = gar.CadastralNumber;
                break;

            case 11: // Квартира / помещение
                data.FlatFiasId = guid;
                data.FlatType = gar.TypeName;
                data.FlatCadnum = gar.CadastralNumber;
                break;

            case 12: // Комната
                data.RoomFiasId = guid;
                data.RoomType = gar.TypeName;
                data.Room = gar.ShortName;
                data.RoomCadnum = gar.CadastralNumber;
                break;
        }
    }

    public static DaDataAddressSuggestion ToDaDataSuggestion(this GarHouse house, GarAddress parent)
    {
        // Берем базовую подсказку от родительской улицы / НП
        var baseSuggestion = parent.ToDaDataSuggestion();

        var housePart = FormatHouseString(house);
        var fullValue = $"{baseSuggestion.Value}, {housePart}";

        // Приоритет у почтового индекса дома, если его нет — оставляем индекс улицы
        var postalCode = !string.IsNullOrWhiteSpace(house.PostalCode)
            ? house.PostalCode
            : baseSuggestion.Data.PostalCode;

        var unrestrictedValue = !string.IsNullOrWhiteSpace(postalCode) && !fullValue.StartsWith(postalCode)
            ? $"{postalCode}, {fullValue}"
            : fullValue;

        // Копируем Data родителя и заполняем поля дома (уровень ФИАС = 8)
        var data = baseSuggestion.Data with
        {
            PostalCode = postalCode,
            HouseFiasId = house.ObjectGuid.ToString(),
            HouseType = GetHouseTypeShort(house.HouseType),
            HouseTypeFull = GetHouseTypeFull(house.HouseType),
            House = house.HouseNum,
            BlockType = GetAddTypeShort(house.AddType1),
            BlockTypeFull = GetAddTypeFull(house.AddType1),
            Block = house.AddNum1,
            HouseCadnum = house.CadastralNum,
            Oktmo = house.Oktmo ?? baseSuggestion.Data.Oktmo,
            Okato = house.Okato ?? baseSuggestion.Data.Okato,
            KladrId = house.KladrId ?? baseSuggestion.Data.KladrId,
            TaxOffice = house.TaxOffice ?? baseSuggestion.Data.TaxOffice,
            FiasId = house.ObjectGuid.ToString(),
            FiasLevel = "8"
        };

        return new DaDataAddressSuggestion
        {
            Value = fullValue,
            UnrestrictedValue = unrestrictedValue,
            Data = data
        };
    }

    private static string FormatHouseString(GarHouse h)
    {
        var parts = new List<string>(3);

        if (!string.IsNullOrWhiteSpace(h.HouseNum))
            parts.Add($"{GetHouseTypeShort(h.HouseType)} {h.HouseNum}".Trim());

        if (!string.IsNullOrWhiteSpace(h.AddNum1))
            parts.Add($"{GetAddTypeShort(h.AddType1)} {h.AddNum1}".Trim());

        if (!string.IsNullOrWhiteSpace(h.AddNum2))
            parts.Add($"{GetAddTypeShort(h.AddType2)} {h.AddNum2}".Trim());

        return string.Join(", ", parts);
    }

    // Основные коды справочника AS_HOUSE_TYPES ГАР
    private static string GetHouseTypeShort(short? type) => type switch
    {
        1 => "влд.",
        2 => "д.",
        3 => "двлд.",
        4 => "гараж",
        5 => "зд.",
        6 => "шахта",
        7 => "стр.",
        8 => "соор.",
        9 => "литера",
        10 => "к.",
        11 => "подв.",
        12 => "кот.",
        13 => "погр.",
        14 => "ОНС",
        _ => "д."
    };

    private static string GetHouseTypeFull(short? type) => type switch
    {
        1 => "владение",
        2 => "дом",
        3 => "домовладение",
        5 => "здание",
        7 => "строение",
        8 => "сооружение",
        9 => "литера",
        10 => "корпус",
        _ => "дом"
    };

    // Основные коды справочника AS_ADDHOUSE_TYPES ГАР
    private static string GetAddTypeShort(short? type) => type switch
    {
        1 => "к.",
        2 => "стр.",
        3 => "соор.",
        4 => "литера",
        _ => ""
    };

    private static string GetAddTypeFull(short? type) => type switch
    {
        1 => "корпус",
        2 => "строение",
        3 => "сооружение",
        4 => "литера",
        _ => ""
    };
}
