using Dapper;
using gar.Models;
using Microsoft.Extensions.Logging;

namespace gar.DataAccess;

public class AddressRepository(IDbConnectionFactory dbConnectionFactory,
    ILogger<AddressRepository> logger)
{
    private readonly ILogger<AddressRepository> logger = logger;

    static AddressRepository()
    {
        // Автоматический маппинг snake_case (БД) -> PascalCase (C#)
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public async Task<List<DaDataAddressSuggestion>> SuggestAsync(
        string query,
        int count = 10,
        CancellationToken cancellationToken = default)
    {
        var addresses = await SearchRawAsync(query, count, cancellationToken);
        return addresses.Select(x => x.ToDaDataSuggestion()).ToList();
    }

    public async Task<List<GarAddress>> SearchRawAsync(
        string query,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var tokens = query.Trim()
            .ToLowerInvariant()
            .Split([' ', ',', '.'], StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0)
            return [];

        var parameters = new DynamicParameters();
        var whereClauses = new List<string>(tokens.Length);

        for (int i = 0; i < tokens.Length; i++)
        {
            var paramName = $"p{i}";
            whereClauses.Add($"full_address_search ILIKE @{paramName} ESCAPE '\\'");
            parameters.Add(paramName, $"%{EscapeLikePattern(tokens[i])}%");
        }

        parameters.Add("limit", limit);

        var sql = $"""
            SELECT 
                object_id,
                object_guid,
                parent_object_id,
                level,
                region_code,
                path::text AS path,
                full_address,
                full_address_search,
                short_name,
                type_name,
                region_name,
                area_name,
                city_name,
                settlement_name,
                street_name,
                house_number,
                apartment_number,
                postal_code,
                oktmo,
                okato,
                ifns_fl,
                cadastral_number,
                is_active,
                updated_at
            FROM gar.addresses
            WHERE is_active = TRUE
              AND {string.Join(" AND ", whereClauses)}
            ORDER BY level ASC, length(full_address) ASC
            LIMIT @limit;
            """;

        using (var connection = await dbConnectionFactory.CreateConnectionAsync())
        {
            var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);

            var result = await connection.QueryAsync<GarAddress>(command);
            return result.AsList();
        }
    }

    private static string EscapeLikePattern(string input) =>
        input.Replace("\\", "\\\\")
             .Replace("%", "\\%")
             .Replace("_", "\\_");

    public async Task<List<GarHouse>> SearchHousesAsync(
    long[] parentObjectIds,
    string? houseNum,
    string? addNum,
    int limit,
    CancellationToken ct = default)
{
    if (parentObjectIds.Length == 0 || string.IsNullOrWhiteSpace(houseNum))
        return [];

    var escapedHouse = EscapeLikePattern(houseNum) + "%";
    var escapedAdd = !string.IsNullOrWhiteSpace(addNum) ? EscapeLikePattern(addNum) + "%" : null;

    const string sql = """
        WITH matched_houses AS (
            SELECT 
                objectid,
                objectguid,
                parent_objectid,
                housenum,
                addnum1,
                addnum2,
                housetype,
                addtype1,
                addtype2,
                postal_code,
                cadastral_num,
                oktmo
            FROM gar.houses
            WHERE parent_objectid = ANY(@ParentIds)
              AND housenum ILIKE @HousePattern ESCAPE '\'
              AND (@AddPattern IS NULL OR addnum1 ILIKE @AddPattern ESCAPE '\' OR addnum2 ILIKE @AddPattern ESCAPE '\')
            ORDER BY 
                CASE WHEN lower(housenum) = lower(@ExactHouse) THEN 0 ELSE 1 END,
                length(housenum),
                housenum,
                addnum1 NULLS FIRST
            LIMIT @Limit
        )
        SELECT 
            h.objectid                              AS ObjectId,
            h.objectguid                            AS ObjectGuid,
            h.parent_objectid                       AS ParentObjectId,
            h.housenum                              AS HouseNum,
            h.addnum1                               AS AddNum1,
            h.addnum2                               AS AddNum2,
            h.housetype                             AS HouseType,
            h.addtype1                              AS AddType1,
            h.addtype2                              AS AddType2,
            COALESCE(p.postal_code, h.postal_code)  AS PostalCode,
            COALESCE(p.cadastre, h.cadastral_num)   AS CadastralNum,
            COALESCE(p.oktmo, h.oktmo)              AS Oktmo,
            p.okato                                 AS Okato,
            p.kladr_id                              AS KladrId,
            p.tax_office                            AS TaxOffice
        FROM matched_houses h
        LEFT JOIN LATERAL (
            SELECT
                MAX(value) FILTER (WHERE type_id = 5)  AS postal_code,
                MAX(value) FILTER (WHERE type_id = 6)  AS okato,
                MAX(value) FILTER (WHERE type_id = 7)  AS oktmo,
                MAX(value) FILTER (WHERE type_id = 8)  AS cadastre,
                MAX(value) FILTER (WHERE type_id = 10) AS kladr_id,
                MAX(value) FILTER (WHERE type_id = 1)  AS tax_office
            FROM gar.params
            WHERE object_id = h.objectid
              AND type_id IN (1, 5, 6, 7, 8, 10)
        ) p ON true;
        """;

    using var connection = await dbConnectionFactory.CreateConnectionAsync();

    var cmd = new CommandDefinition(
        sql,
        new
        {
            ParentIds = parentObjectIds,
            HousePattern = escapedHouse,
            ExactHouse = houseNum,
            AddPattern = escapedAdd,
            Limit = limit
        },
        cancellationToken: ct);

    var rows = await connection.QueryAsync<GarHouse>(cmd);
    return [.. rows];
}

}
