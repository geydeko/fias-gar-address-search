using Dapper;
using Npgsql;
using gar.Models;

namespace gar.DataAccess;

public class AddressRepository(IDbConnectionFactory dbConnectionFactory)
{
    static AddressRepository()
    {
        // Автоматический маппинг snake_case (БД) -> PascalCase (C#)
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public async Task<List<Address>> SuggestAsync(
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

        using(var connection = await  dbConnectionFactory.CreateConnectionAsync())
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
}
