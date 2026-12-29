using System.Text.Json.Serialization;

namespace gar.Models;

public record DaDataAddressSuggestion
{
    /// <summary>
    /// Адрес одной строкой (как показывается в списке подсказок).
    /// </summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    /// <summary>
    /// Адрес одной строкой (полный, с индексом).
    /// </summary>
    [JsonPropertyName("unrestricted_value")]
    public string? UnrestrictedValue { get; set; }

    /// <summary>
    /// Гранулярные данные адреса.
    /// </summary>
    [JsonPropertyName("data")]
    public DaDataAddress? Data { get; set; }
}