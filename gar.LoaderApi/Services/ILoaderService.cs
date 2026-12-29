using gar.LoaderApi.Models;

namespace gar.LoaderApi.Services;

public interface ILoaderService
{
    Task CreateDatabase(CancellationToken ct = default);
    Task CreateIndexes(CancellationToken ct = default);
    Task LoadFullArchive(string zipPath, CancellationToken ct = default);
    Task Update(UploadRequest uploadRequest, CancellationToken ct = default);
}