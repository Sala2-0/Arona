using System.Text.Json;
using System.Text.Json.Serialization;
using Global.Enums;

namespace Global.Models.Api.ClansDomain;

public record ClanInfo
{
    [JsonPropertyName("clanview")]
    public required ClanView ClanView { get; init; }
}

public record ClanView
{
    [JsonPropertyName("wows_ladder")]
    public required WowsLadder WowsLadder { get; init; }
    
    [JsonPropertyName("clan")]
    public required Clan Clan { get; init; }
}

public record WowsLadder
{
    [JsonPropertyName("public_rating")]
    public required int PublicRating { get; init; }
    
    [JsonPropertyName("total_battles_count")]
    public required int TotalBattlesCount { get; init; }
    
    [JsonPropertyName("season_number")]
    public required int SeasonNumber { get; init; }
    
    [JsonPropertyName("division_rating_max")]
    public required double DivisionRatingMax { get; init; }
    
    [JsonPropertyName("rating_realm")]
    public required int? RatingRealm { get; init; }
    
    [JsonPropertyName("league")]
    public required League League { get; init; }
    
    [JsonPropertyName("division")]
    public required Division Division { get; init; }
    
    [JsonPropertyName("color")]
    public required uint Color { get; init; }
    
    [JsonPropertyName("longest_winning_streak")]
    public required int LongestWinningStreak { get; init; }
    
    [JsonPropertyName("ratings")]
    public required IReadOnlyCollection<Rating> Ratings { get; set; }
    
    [JsonPropertyName("is_banned")]
    public required bool IsBanned { get; init; }
    
    [JsonPropertyName("battles_count")]
    public required int BattlesCount { get; init; }
    
    [JsonPropertyName("leading_team_number")]
    public required Team LeadingTeam { get; init; }
    
    [JsonPropertyName("team_number")]
    public required Team Team { get; init; }
    
    [JsonPropertyName("current_winning_streak")]
    public required int CurrentWinningStreak { get; init; }
    
    [JsonPropertyName("max_public_rating")]
    public required int MaxPublicRating { get; init; }
    
    /// <summary>
    /// Do not use. Use 'Region' instead
    /// </summary>
    [JsonPropertyName("realm")]
    public required string? Realm { get; init; }
    
    [JsonPropertyName("wins_count")]
    public required int WinsCount { get; init; }
    
    [JsonPropertyName("id")]
    public required uint Id { get; init; }
    
    [JsonPropertyName("last_win_at")]
    public required string? LastWinTimeString { get; init; }
    
    [JsonPropertyName("prime_time")]
    public required PrimeTime? PrimeTime { get; init; }
    
    [JsonPropertyName("planned_prime_time")]
    public required PrimeTime? PlannedPrimeTime { get; init; }
    
    [JsonPropertyName("initial_public_rating")]
    public required int InitialPublicRating { get; init; }
    
    [JsonPropertyName("last_battle_at")]
    public required string? LastBattleTimeString { get; init; }
    
    [JsonPropertyName("max_position")]
    public required MaxPosition MaxPosition { get; init; }
    
    [JsonPropertyName("is_disbanded")]
    public required bool IsDisbanded { get; init; }
    
    [JsonPropertyName("is_best_season_rating")]
    public required bool IsBestSeasonRating { get; init; }
    
    [JsonPropertyName("status")]
    public required string StatusString { get; init; }
    
    [JsonPropertyName("division_rating")]
    public required int DivisionRating { get; init; }
    
    [JsonPropertyName("is_qualified")]
    public required bool IsQualified { get; init; }
    
    [JsonPropertyName("members_count")]
    public required int MembersCount { get; init; }
    
    public Region? Region => Realm?.ToLower() switch
    {
        null =>  null,
        "eu" => Enums.Region.Europe,
        "us" => Enums.Region.NorthAmerica,
        "sg" => Enums.Region.Asia,
        _    => throw new JsonException($"Unknown realm string: {Realm}")
    };
}

public record Clan
{
    [JsonPropertyName("id")]
    public required uint Id { get; init; }

    [JsonPropertyName("tag")]
    public required string Tag { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("color")]
    public required string Color { get; init; }
}

public record Rating
{
    [JsonPropertyName("team_number")]
    public required Team Team { get; init; }

    [JsonPropertyName("league")]
    public required League League { get; init; }

    [JsonPropertyName("division")]
    public required Division Division { get; init; }

    [JsonPropertyName("division_rating")]
    public required int DivisionRating { get; init; }

    [JsonPropertyName("stage")]
    public required Stage? Stage { get; init; }

    [JsonPropertyName("season_number")]
    public required int SeasonNumber { get; init; }

    [JsonPropertyName("public_rating")]
    public required int PublicRating { get; init; }

    [JsonPropertyName("battles_count")]
    public required int BattlesCount { get; init; }

    [JsonPropertyName("wins_count")]
    public required int WinsCount { get; init; }
}

public record MaxPosition
{
    [JsonPropertyName("public_rating")]
    public required int PublicRating { get; init; }
    
    [JsonPropertyName("division_rating")]
    public required int DivisionRating { get; init; }
    
    [JsonPropertyName("league")]
    public required League League { get; init; }
    
    [JsonPropertyName("division")]
    public required Division Division { get; init; }
}

public class Stage
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("type")]
    public required StageType Type { get; init; }

    [JsonPropertyName("target_league")]
    public required League TargetLeague { get; init; }

    [JsonPropertyName("target_division")]
    public required Division TargetDivision { get; init; }

    [JsonPropertyName("progress")]
    public required string[] Progress { get; init; }

    [JsonPropertyName("battles")]
    public required int Battles { get; init; }

    [JsonPropertyName("victories_required")]
    public required int VictoriesRequired { get; init; }
}