using System.Text.Json.Serialization;

namespace Models.Api.Official;

public class SeasonData
{
    [JsonPropertyName("season_id")]
    public required int SeasonId { get; init; }
    
    [JsonPropertyName("name")]
    public required string Name { get; set; }
}