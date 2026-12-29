using System.Text.Json.Serialization;
using gar.Models;

namespace gar.SearchApi.Models;

public class DaDataAddressResponse
{
    [JsonPropertyName("suggestions")]
    public List<DaDataAddressSuggestion> Suggestions { get; set; } = [];
}