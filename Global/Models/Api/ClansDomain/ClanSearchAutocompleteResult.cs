using System.Text.Json.Serialization;

namespace Global.Models.Api.ClansDomain;

public record ClanSearchAutocompleteResult
{
    [JsonPropertyName("search_autocomplete_result")]
    public required IReadOnlyCollection<ClanSearchAutocompleteItem> Results { get; init; }
}

public record ClanSearchAutocompleteItem
{
    [JsonPropertyName("id")]
    public required int Id { get; init; }
    
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("tag")]
    public required string Tag { get; init; }
    
    [JsonPropertyName("hex_color")]
    public required string HexColor { get; init; }
}