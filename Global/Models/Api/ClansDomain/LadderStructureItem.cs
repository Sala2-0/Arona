using System.Text.Json.Serialization;

namespace Global.Models.Api.ClansDomain;

public record LadderStructureItem
{
    [JsonPropertyName("id")]
    public required int Id { get; init; }
    
    [JsonPropertyName("tag")]
    public required string Tag { get; init; }
    
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("rank")]
    public required int Rank { get; init; }
    
    [JsonPropertyName("division_rating")]
    public required int DivisionRating { get; init; }
    
    [JsonPropertyName("realm")]
    public required string Realm { get; init; }
    
    [JsonPropertyName("public_rating")]
    public required int PublicRating { get; init; }
    
    [JsonPropertyName("battles_count")]
    public required int BattlesCount { get; init; }
}