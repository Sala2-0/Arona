using System.Text.Json.Serialization;

namespace Models.Api.Official;

/// <summary>
/// Response deserialization model for API endpoint /wows/clans/list/ which returns a list of clans based on a search query.
/// </summary>
internal record ClanListItem
{
    /// <summary>
    /// Total number of members in the clan.
    /// </summary>
    [JsonPropertyName("members_count")]
    public required int MemberCount { get; set; }

    /// <summary>
    /// Clan creation date as a Unix timestamp.
    /// </summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; set; }

    [JsonPropertyName("clan_id")]
    public required int ClanId { get; set; }

    [JsonPropertyName("tag")]
    public required string Tag { get; set; }

    [JsonPropertyName("name")]
    public required string Name { get; set; }
}