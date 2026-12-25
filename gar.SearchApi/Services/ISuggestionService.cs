using gar.Models;

namespace gar.SearchApi.Services;

public interface ISuggestionService
{
    Task<IList<Address>> Suggest(string address);    
}