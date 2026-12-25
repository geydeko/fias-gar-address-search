using gar.Models;

namespace gar.DataAccess;

public static class GarToDaDataMapper
{
    public static Address ToDaDataSuggestion(this GarAddress gar)
    {
        var unrestrictedValue = string.IsNullOrWhiteSpace(gar.PostalCode)
            ? gar.FullAddress
            : $"{gar.PostalCode}, {gar.FullAddress}";

        var data = new Address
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
        };

        // Заполняем специфичные поля в зависимости от уровня объекта в ГАР
        ApplyLevelSpecificFields(gar, data);

        return data;
    }

    private static void ApplyLevelSpecificFields(GarAddress gar, Address data)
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
}
