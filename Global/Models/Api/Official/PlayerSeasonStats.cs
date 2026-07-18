using System.Text.Json.Serialization;

namespace Models.Api.Official;

public class PlayerSeasonStats
{
    [JsonPropertyName("seasons")]
    public required IReadOnlyCollection<Season> Seasons { get; set; }
}

public class Season
{
    [JsonPropertyName("season_id")]
    public required int SeasonId { get; set; }

    [JsonPropertyName("battles")]
    public required int Battles { get; set; }

    [JsonPropertyName("wins")]
    public required int Wins { get; set; }

    [JsonPropertyName("losses")]
    public required int Losses { get; set; }

    [JsonPropertyName("draws")]
    public required int Draws { get; set; }

    [JsonPropertyName("damage_dealt")]
    public required int DamageDealt { get; set; }

    [JsonPropertyName("frags")]
    public required int Kills { get; set; }
}