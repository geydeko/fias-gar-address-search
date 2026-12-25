using System.Globalization;
using System.IO.Compression;
using System.Threading.Tasks.Dataflow;
using System.Xml;
using gar.DataAccess;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;


public class FileLoaderService(ILogger<FileLoaderService> logger,
    IDbConnectionFactory dbConnectionFactory) : IFIleLoaderService
{
    private readonly ILogger<FileLoaderService> logger = logger;
    private readonly IDbConnectionFactory dbConnectionFactory = dbConnectionFactory;

    public async Task LoadFiles()
    {
        var zipFiles = Directory.GetFileSystemEntries("/home/alexgeydeko/Downloads/").Where(f=>f.EndsWith("zip"));
 
               
        foreach(var zipFile in zipFiles)
        {
           using ZipArchive archive = ZipFile.OpenRead(zipFile);

           var entries = archive.Entries.Where(e=>e.FullName.StartsWith("50"));


           var addObjEntries = entries.Where(e => e.Name.StartsWith("AS_ADDR_OBJ_2"));
           await Parallel.ForEachAsync(addObjEntries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (file, ct) =>
           {
                await ImportAddrObjAsync(await file.OpenAsync(), ct);
           });

           var hierarchEntries = entries.Where(e => e.Name.StartsWith("AS_ADM_HIERARCHY_2"));
           await Parallel.ForEachAsync(hierarchEntries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (file, ct) =>
           {
                await ImportAdmHierarchyAsync(await file.OpenAsync(), ct);
           });

           var housesEntries = entries.Where(e => e.Name.StartsWith("AS_HOUSES_2"));
           await Parallel.ForEachAsync(housesEntries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (file, ct) =>
           {
                await ImportHousesAsync(await file.OpenAsync(), ct);
           });

           var admParamsEntries = entries.Where(e => e.Name.StartsWith("AS_ADDR_OBJ_PARAMS_2"));
           await Parallel.ForEachAsync(admParamsEntries, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (file, ct) =>
           {
                await ImportParamsAsync(await file.OpenAsync(), ct);
           });
        }
    }

    private async Task ImportXmlAsync(
        string copyCommand,
        string itemElementName,
        Stream stream, 
        Action<XmlReader, NpgsqlBinaryImporter> writeRow,
        CancellationToken ct = default)
    {
        using var connection = await dbConnectionFactory.CreateConnectionAsync();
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

        return ImportXmlAsync(sql, "ITEM",  stream, (r, w) =>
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

    public Task ImportParamsAsync(Stream stram, CancellationToken ct = default)
    {
        const string sql = """
            COPY gar_staging.params (
                id, objectid, changeid, changeidend, typeid, value, updatedate, startdate, enddate
            ) FROM STDIN (FORMAT BINARY)
            """;

        return ImportXmlAsync(sql, "PARAM", stram, (r, w) =>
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
}



