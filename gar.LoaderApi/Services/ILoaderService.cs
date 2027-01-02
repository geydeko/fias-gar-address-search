using gar.LoaderApi.Models;

namespace gar.LoaderApi.Services;

public interface ILoaderService
{
    Task CreateDatabase(CancellationToken ct = default);
    Task CreateIndexes(CancellationToken ct = default);
    Task CleanupDatabase(CancellationToken ct = default);
    Task LoadFullArchive(InitialLoadRequest initialLoadRequest, CancellationToken ct = default);
    Task Update(UploadRequest uploadRequest, CancellationToken ct = default);
}