using gar.DataAccess;
using gar.Models;

namespace gar.SearchApi.Services;

public class SuggestionService(AddressRepository addressRepository) : ISuggestionService
{
    private readonly AddressRepository addressRepository = addressRepository;

    public async Task<IList<Address>> Suggest(string address)
    {
        return await addressRepository.SuggestAsync(address);
    }
}