using gar.Models;
using gar.SearchApi.Models;

namespace gar.SearchApi.Services;

public interface ISuggestionService
{
    Task<DaDataAddressResponse> Suggest(string address, int count = 10, CancellationToken ct = default);
}