using System.Text.Json.Serialization;

namespace gar.SearchApi.Models;

public class DaDataSuggestionRequest
{
    [JsonPropertyName("query")]
    public required string Query { get; set; }
}