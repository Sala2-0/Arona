using System.Text.Json.Serialization;
using Global.Enums;

namespace Global.Models.Api.ClansDomain;

public record ClanMembers
{
    [JsonPropertyName("items")]
    public required IReadOnlyCollection<ClanMemberItem> Items { get; init; }
}

public record ClanMemberItem
{
    [JsonPropertyName("id")]
    public required ulong Id { get; init; }
    
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("role")]
    public required Role Role { get; init; }
}

public record Role
{
    [JsonPropertyName("rank")]
    public required int Rank { get; init; }
    
    [JsonPropertyName("name")]
    public required Rank RankName { get; init; }
}