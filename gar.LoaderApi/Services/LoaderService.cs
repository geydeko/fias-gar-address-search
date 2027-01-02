using System.Globalization;
using System.IO.Compression;
using System.Xml;
using gar.DataAccess;
using gar.LoaderApi.Models;
using Npgsql;
using NpgsqlTypes;

namespace gar.LoaderApi.Services;

public class LoaderService(
    ILogger<LoaderService> logger,
    DatabaseRepository databaseRepository,
    IDbConnectionFactory dbConnectionFactory) : ILoaderService
{
    private const int MaxDegreeOfParallelism = 4;

    private sealed class RegionFiles
    {
        public List<string> AddrObjPaths { get; } = [];
        public List<string> AdmHierarchyPaths { get; } = [];
        public List<string> HousesPaths { get; } = [];
        public List<string> ParamsPaths { get; } = [];
    }

    public async Task CreateDatabase(CancellationToken ct = default)
    {
        await databaseRepository.CreateSchemas(ct);
        await databaseRepository.CreateStagingTables(ct);
        await databaseRepository.CreateMainTables(ct);
    }

    public async Task LoadFullArchive(InitialLoadRequest initialLoadRequest, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(initialLoadRequest);

        // 1. Группируем пути XML-файлов по кодам регионов за один проход по оглавлению архива
        var groupedByRegion = GroupArchiveEntriesByRegion(initialLoadRequest.ZipPath);


        var filesByRegion = (initialLoadRequest.Regions.Length > 0)?
              groupedByRegion.Where(f => initialLoadRequest.Regions.Contains(f.Key)).ToDictionary<string, RegionFiles>():
              groupedByRegion;


        logger.LogInformation("Found {RegionCount} regions in archive", filesByRegion.Count);

        // 2. Обрабатываем каждый регион изолированно через staging-слой
        foreach (var (regionCode, files) in filesByRegion.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            logger.LogInformation("Starting region {RegionCode}...", regionCode);

            await databaseRepository.TruncateStagingTables(ct);
            logger.LogInformation("Truncated stagin tables");

            await ProcessEntriesParallelAsync(initialLoadRequest.ZipPath, files.AddrObjPaths, ImportAddrObjAsync, logger, ct);
            await ProcessEntriesParallelAsync(initialLoadRequest.ZipPath, files.AdmHierarchyPaths, ImportAdmHierarchyAsync, logger, ct);
            await ProcessEntriesParallelAsync(initialLoadRequest.ZipPath, files.HousesPaths, ImportHousesAsync, logger, ct);
            await ProcessEntriesParallelAsync(initialLoadRequest.ZipPath, files.ParamsPaths, ImportParamsAsync, logger, ct);

            logger.LogInformation(
                "Region {RegionCode} loaded to staging (AddrObj: {Addr}, Hierarchy: {Hier}, Houses: {Houses}, Params: {Params})",
                regionCode,
                files.AddrObjPaths.Count,
                files.AdmHierarchyPaths.Count,
                files.HousesPaths.Count,
                files.ParamsPaths.Count);

            // Переносим данные региона из gar_staging в основные таблицы схемы gar
            await databaseRepository.UploadAddresses(ct);
            logger.LogInformation("Addresses uploaded");

            await databaseRepository.UploadHouses(ct);
            logger.LogInformation("Houses uploaded");
            
            await databaseRepository.UploadParams(ct);
            logger.LogInformation("Params uploaded");

            logger.LogInformation("Region {RegionCode} uploaded to main tables", regionCode);
        }

        // Очищаем staging после последнего региона, чтобы не занимать место на диске
        await databaseRepository.TruncateStagingTables(ct);
    }

    public async Task Update(UploadRequest uploadRequest, CancellationToken ct = default)
    {
        await databaseRepository.UpdateStatistics(ct);
    }

    private static Dictionary<string, RegionFiles> GroupArchiveEntriesByRegion(string zipPath)
    {
        var result = new Dictionary<string, RegionFiles>(StringComparer.Ordinal);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name) || !TryGetRegionCode(entry.FullName, out var regionCode))
                continue;

            if (!result.TryGetValue(regionCode, out var regionFiles))
            {
                regionFiles = new RegionFiles();
                result[regionCode] = regionFiles;
            }

            if (entry.Name.StartsWith("AS_ADDR_OBJ_2", StringComparison.OrdinalIgnoreCase))
                regionFiles.AddrObjPaths.Add(entry.FullName);
            else if (entry.Name.StartsWith("AS_ADM_HIERARCHY_2", StringComparison.OrdinalIgnoreCase))
                regionFiles.AdmHierarchyPaths.Add(entry.FullName);
            else if (entry.Name.StartsWith("AS_HOUSES_2", StringComparison.OrdinalIgnoreCase))
                regionFiles.HousesPaths.Add(entry.FullName);
            else if (entry.Name.StartsWith("AS_ADDR_OBJ_PARAMS_2", StringComparison.OrdinalIgnoreCase) ||
                     entry.Name.StartsWith("AS_HOUSES_PARAMS_2", StringComparison.OrdinalIgnoreCase))
                regionFiles.ParamsPaths.Add(entry.FullName);
        }

        return result;
    }

    private static bool TryGetRegionCode(string fullName, out string regionCode)
    {
        var sepIndex = fullName.IndexOfAny(['/', '\\']);
        if (sepIndex > 0)
        {
            var folderSpan = fullName.AsSpan(0, sepIndex);
            if (int.TryParse(folderSpan, out _))
            {
                regionCode = folderSpan.ToString();
                return true;
            }
        }

        regionCode = string.Empty;
        return false;
    }

    public async Task CleanupDatabase(CancellationToken ct)
    {
        await databaseRepository.TruncateTables(ct);
        await databaseRepository.DropIndexes(ct);
    }

    private static async Task ProcessEntriesParallelAsync(
        string zipPath,
        IReadOnlyList<string> entryFullNames,
        Func<Stream, CancellationToken, Task> importFunc,
        ILogger log,
        CancellationToken ct)
    {
        if (entryFullNames.Count == 0)
            return;

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = MaxDegreeOfParallelism,
            CancellationToken = ct
        };

        await Parallel.ForEachAsync(entryFullNames, options, async (fullName, token) =>
        {
            using var archive = ZipFile.OpenRead(zipPath);
            var entry = archive.GetEntry(fullName)
                ?? throw new FileNotFoundException($"Entry '{fullName}' not found in archive.");

            await using var stream = await entry.OpenAsync(token);
            await importFunc(stream, token);
            log.LogInformation($"Processed {fullName}");
        });

    }

    private async Task ImportXmlAsync(
        string copyCommand,
        string itemElementName,
        Stream stream,
        Action<XmlReader, NpgsqlBinaryImporter> writeRow,
        CancellationToken ct = default)
    {
        await using var connection = await dbConnectionFactory.CreateConnectionAsync();
        await using var writer = await connection.BeginBinaryImportAsync(copyCommand, ct);

        var settings = new XmlReaderSettings
        {
            Async = true,
            IgnoreWhitespace = true,
            IgnoreComments = true
        };

        using var reader = XmlReader.Create(stream, settings);

        while (await reader.ReadAsync())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == itemElementName)
            {
                await writer.StartRowAsync(ct);
                writeRow(reader, writer);
            }
        }

        await writer.CompleteAsync(ct);
    }

    public Task ImportAddrObjAsync(Stream stream, CancellationToken ct = default)
    {
        const string sql = """
            COPY gar_staging.addr_obj (
                id, objectid, objectguid, changeid, name, typename, level,
                opertypeid, previd, nextid, updatedate, startdate, enddate, isactual, isactive
            ) FROM STDIN (FORMAT BINARY)
            """;

        return ImportXmlAsync(sql, "OBJECT", stream, (r, w) =>
        {
            WriteInt64(w, r.GetAttribute("ID"));
            WriteInt64(w, r.GetAttribute("OBJECTID"));
            WriteUuid(w, r.GetAttribute("OBJECTGUID"));
            WriteInt64(w, r.GetAttribute("CHANGEID"));
            WriteText(w, r.GetAttribute("NAME"));
            WriteVarchar(w, r.GetAttribute("TYPENAME"));
            WriteInt16(w, r.GetAttribute("LEVEL"));
            WriteInt16(w, r.GetAttribute("OPERTYPEID"));
            WriteInt64(w, r.GetAttribute("PREVID"));
            WriteInt64(w, r.GetAttribute("NEXTID"));
            WriteDate(w, r.GetAttribute("UPDATEDATE"));
            WriteDate(w, r.GetAttribute("STARTDATE"));
            WriteDate(w, r.GetAttribute("ENDDATE"));
            WriteInt16(w, r.GetAttribute("ISACTUAL"));
            WriteInt16(w, r.GetAttribute("ISACTIVE"));
        }, ct);
    }

    public Task ImportAdmHierarchyAsync(Stream stream, CancellationToken ct = default)
    {
        const string sql = """
            COPY gar_staging.adm_hierarchy (
                id, objectid, parentobjid, changeid, regioncode, areacode, citycode,
                placecode, plancode, streetcode, previd, nextid, updatedate, startdate, enddate, isactive, path
            ) FROM STDIN (FORMAT BINARY)
            """;

        return ImportXmlAsync(sql, "ITEM", stream, (r, w) =>
        {
            WriteInt64(w, r.GetAttribute("ID"));
            WriteInt64(w, r.GetAttribute("OBJECTID"));
            WriteInt64(w, r.GetAttribute("PARENTOBJID"));
            WriteInt64(w, r.GetAttribute("CHANGEID"));
            WriteVarchar(w, r.GetAttribute("REGIONCODE"));
            WriteVarchar(w, r.GetAttribute("AREACODE"));
            WriteVarchar(w, r.GetAttribute("CITYCODE"));
            WriteVarchar(w, r.GetAttribute("PLACECODE"));
            WriteVarchar(w, r.GetAttribute("PLANCODE"));
            WriteVarchar(w, r.GetAttribute("STREETCODE"));
            WriteInt64(w, r.GetAttribute("PREVID"));
            WriteInt64(w, r.GetAttribute("NEXTID"));
            WriteDate(w, r.GetAttribute("UPDATEDATE"));
            WriteDate(w, r.GetAttribute("STARTDATE"));
            WriteDate(w, r.GetAttribute("ENDDATE"));
            WriteInt16(w, r.GetAttribute("ISACTIVE"));
            WriteText(w, r.GetAttribute("PATH"));
        }, ct);
    }

    public Task ImportHousesAsync(Stream stream, CancellationToken ct = default)
    {
        const string sql = """
            COPY gar_staging.houses (
                id, objectid, objectguid, changeid, housenum, addnum1, addnum2,
                housetype, addtype1, addtype2, opertypeid, previd, nextid,
                updatedate, startdate, enddate, isactual, isactive
            ) FROM STDIN (FORMAT BINARY)
            """;

        return ImportXmlAsync(sql, "HOUSE", stream, (r, w) =>
        {
            WriteInt64(w, r.GetAttribute("ID"));
            WriteInt64(w, r.GetAttribute("OBJECTID"));
            WriteUuid(w, r.GetAttribute("OBJECTGUID"));
            WriteInt64(w, r.GetAttribute("CHANGEID"));
            WriteVarchar(w, r.GetAttribute("HOUSENUM"));
            WriteVarchar(w, r.GetAttribute("ADDNUM1"));
            WriteVarchar(w, r.GetAttribute("ADDNUM2"));
            WriteInt16(w, r.GetAttribute("HOUSETYPE"));
            WriteInt16(w, r.GetAttribute("ADDTYPE1"));
            WriteInt16(w, r.GetAttribute("ADDTYPE2"));
            WriteInt16(w, r.GetAttribute("OPERTYPEID"));
            WriteInt64(w, r.GetAttribute("PREVID"));
            WriteInt64(w, r.GetAttribute("NEXTID"));
            WriteDate(w, r.GetAttribute("UPDATEDATE"));
            WriteDate(w, r.GetAttribute("STARTDATE"));
            WriteDate(w, r.GetAttribute("ENDDATE"));
            WriteInt16(w, r.GetAttribute("ISACTUAL"));
            WriteInt16(w, r.GetAttribute("ISACTIVE"));
        }, ct);
    }
    public Task ImportParamsAsync(Stream stream, CancellationToken ct = default)
    {
        const string sql = """
            COPY gar_staging.params (
            id, objectid, changeid, changeidend, typeid, value, updatedate, startdate, enddate
            ) FROM STDIN (FORMAT BINARY)
            """;
        return ImportXmlAsync(sql, "PARAM", stream, (r, w) =>
        {
            WriteInt64(w, r.GetAttribute("ID"));
            WriteInt64(w, r.GetAttribute("OBJECTID"));
            WriteInt64(w, r.GetAttribute("CHANGEID"));
            WriteInt64(w, r.GetAttribute("CHANGEIDEND"));
            WriteInt16(w, r.GetAttribute("TYPEID"));
            WriteText(w, r.GetAttribute("VALUE"));
            WriteDate(w, r.GetAttribute("UPDATEDATE"));
            WriteDate(w, r.GetAttribute("STARTDATE"));
            WriteDate(w, r.GetAttribute("ENDDATE"));
        }, ct);
    }
    // --- Вспомогательные методы безопасной записи в бинарный поток ---
    private static void WriteInt64(NpgsqlBinaryImporter w, string? val)
    {
        if (long.TryParse(val, out var res)) w.Write(res, NpgsqlDbType.Bigint);
        else w.WriteNull();
    }
    private static void WriteInt16(NpgsqlBinaryImporter w, string? val)
    {
        if (short.TryParse(val, out var res)) w.Write(res, NpgsqlDbType.Smallint);
        else w.WriteNull();
    }
    private static void WriteUuid(NpgsqlBinaryImporter w, string? val)
    {
        if (Guid.TryParse(val, out var res)) w.Write(res, NpgsqlDbType.Uuid);
        else w.WriteNull();
    }
    private static void WriteDate(NpgsqlBinaryImporter w, string? val)
    {
        if (DateOnly.TryParseExact(val, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var res))
            w.Write(res, NpgsqlDbType.Date);
        else
            w.WriteNull();
    }
    private static void WriteText(NpgsqlBinaryImporter w, string? val)
    {
        if (val is not null) w.Write(val, NpgsqlDbType.Text);
        else w.WriteNull();
    }
    private static void WriteVarchar(NpgsqlBinaryImporter w, string? val)
    {
        if (val is not null) w.Write(val, NpgsqlDbType.Varchar);
        else w.WriteNull();
    }

    public async Task CreateIndexes(CancellationToken ct = default)
    {
        await databaseRepository.CreateIndexes(ct);
        logger.LogInformation("Created indexes");

        await databaseRepository.UpdateStatistics(ct);
        logger.LogInformation("Updated statistics"); 
    }
}