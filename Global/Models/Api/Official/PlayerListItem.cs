using System.Text.Json.Serialization;

namespace Models.Api.Official;

public class PlayerListItem
{
    [JsonPropertyName("nickname")]
    public required string Nickname { get; init; }
    
    [JsonPropertyName("account_id")]
    public required ulong AccountId { get; init; }
}