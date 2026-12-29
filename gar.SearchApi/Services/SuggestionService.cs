using System.Text.RegularExpressions;
using gar.DataAccess;
using gar.Models;
using gar.SearchApi.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace gar.SearchApi.Services;

public partial class SuggestionService(AddressRepository addressRepository) : ISuggestionService
{
    private readonly AddressRepository addressRepository = addressRepository;

    public async Task<DaDataAddressResponse> Suggest(
    string address,
    int count = 10,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(address))
            return new DaDataAddressResponse { Suggestions = [] };

        var parsed = ParseQuery(address);

        // 1. Если номер дома не указан — работаем по старому сценарию (только адреса)
        if (string.IsNullOrEmpty(parsed.HouseQuery))
        {
            var addresses = await addressRepository.SearchRawAsync(parsed.AddressQuery, count, cancellationToken);
            var suggestions = addresses.Select(x => x.ToDaDataSuggestion()).ToList();
            return new DaDataAddressResponse { Suggestions = suggestions };
        }

        // 2. Ищем родительские объекты (улицы, поселки, СНТ) по очищенной адресной части
        var parentAddresses = await addressRepository.SearchRawAsync(
            parsed.AddressQuery,
            limit: 5,
            cancellationToken);

        if (parentAddresses.Count == 0)
            return new DaDataAddressResponse { Suggestions = [] };

        // 3. По найденным parent_objectid ищем дома в gar.houses (квартира поиск не ограничивает)
        var parentIds = parentAddresses.Select(x => x.ObjectId).ToArray();
        var houses = await addressRepository.SearchHousesAsync(
            parentIds,
            parsed.HouseNum,
            parsed.AddNum,
            count,
            cancellationToken);

        // 4. Собираем итоговые подсказки (дом + родительский адрес + квартира при наличии)
        var parentsById = parentAddresses.ToDictionary(x => x.ObjectId);
        var result = new List<DaDataAddressSuggestion>(count);

        foreach (var house in houses)
        {
            if (parentsById.TryGetValue(house.ParentObjectId, out var parent))
            {
                var suggestion = house.ToDaDataSuggestion(parent);

                if (!string.IsNullOrEmpty(parsed.FlatNum))
                {
                    suggestion = ApplyFlat(suggestion, parsed.FlatType ?? "кв", parsed.FlatNum);
                }

                result.Add(suggestion);
            }
        }

        // Если дома по запросу еще не нашлись — возвращаем улицы
        if (result.Count == 0)
        {
            var streets = parentAddresses.Take(count).Select(x => x.ToDaDataSuggestion()).ToList();
            return new DaDataAddressResponse { Suggestions = streets };
        }

        return new DaDataAddressResponse { Suggestions = result };
    }

    private static DaDataAddressSuggestion ApplyFlat(
    DaDataAddressSuggestion houseSuggestion,
    string flatTypeShort,
    string flatNum)
    {
        var flatTypeFull = flatTypeShort switch
        {
            "кв" => "квартира",
            "оф" => "офис",
            "пом" => "помещение",
            "ком" => "комната",
            "пав" => "павильон",
            "бокс" => "бокс",
            _ => "квартира"
        };

        var flatPart = $"{flatTypeShort} {flatNum}";

        if (houseSuggestion.Data == null) return houseSuggestion;

        var updatedData = houseSuggestion.Data with
        {
            FlatType = flatTypeShort,
            FlatTypeFull = flatTypeFull,
            Flat = flatNum,
            FiasLevel = "9" // Уровень помещения/квартиры в ФИАС/DaData
        };

        return houseSuggestion with
        {
            Value = $"{houseSuggestion.Value}, {flatPart}",
            UnrestrictedValue = $"{houseSuggestion.UnrestrictedValue}, {flatPart}",
            Data = updatedData
        };

    }

    private static ParsedAddressQuery ParseQuery(string rawQuery)
    {
        var trimmed = rawQuery.Trim();

        string? flatType = null;
        string? flatNum = null;

        var flatMatch = FlatRegex.Match(trimmed);
        if (flatMatch.Success)
        {
            flatType = NormalizeFlatType(flatMatch.Groups["type"].Value);
            flatNum = flatMatch.Groups["num"].Value;
            trimmed = trimmed[..flatMatch.Index].Trim().TrimEnd(',');
        }


        // Ищем в конце строки паттерн дома: необязательные "д/дом", номер дома (цифры/буквы/дробь) 
        // и опциональный корпус/строение ("к 1", "корп 2", "стр 3")
        var match = HouseTailRegex().Match(trimmed);

        if (!match.Success)
            return new ParsedAddressQuery(trimmed, null, null, null, null, null);


        var addressPart = trimmed[..match.Index].Trim(' ', ',');

        // Если до числа ничего нет (ввели просто "12"), считаем это обычным поиском
        if (string.IsNullOrWhiteSpace(addressPart))
            return new ParsedAddressQuery(trimmed, null, null, null, null, null);

        var houseNum = match.Groups["house"].Value;
        var addNum = match.Groups["add"].Success ? match.Groups["add"].Value : null;

        return new ParsedAddressQuery(addressPart, match.Value.Trim(), houseNum, addNum, flatType, flatNum);
    }

    [GeneratedRegex(
        @"(?:,|\s)+(?:д\.?|дом)?\s*(?<house>\d+[а-яА-Яa-zA-Z0-9/-]*)(?:(?:\s*,?\s*(?:к\.?|корп\.?|корпус|стр\.?|строение|лит\.?)\s*|\s*[/\\]\s*)(?<add>[а-яА-Яa-zA-Z0-9-]+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HouseTailRegex();

    public record ParsedAddressQuery(
     string AddressQuery,
     string? HouseQuery,
     string? HouseNum,
     string? AddNum,
     string? FlatType, // например: "кв", "оф", "пом"
     string? FlatNum   // например: "45", "12а"
     );


    private static string NormalizeFlatType(string rawType) => rawType.ToLowerInvariant().TrimEnd('.') switch
    {
        "квартира" or "кв" => "кв",
        "офис" or "оф" => "оф",
        "помещение" or "пом" => "пом",
        "комната" or "ком" => "ком",
        "павильон" or "пав" => "пав",
        "бокс" => "бокс",
        _ => "кв"
    };

    private static readonly Regex FlatRegex = new(
        @"(?:,|\s)+(?:(?<type>кв|квартира|оф|офис|пом|помещение|ком|комната|бокс|пав|павильон)\.?\s*(?<num>[0-9]+[а-яА-Яa-zA-Z0-9/-]*))\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
}
