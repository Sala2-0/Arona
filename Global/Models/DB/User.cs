using Global.Enums;

namespace Global.Models.DB;

public class User
{
    public required ulong Id { get; init; }

    public List<UserClanLeaderboardItem> UserClanLeaderboard { get; set; } = [];
}

public record UserClanLeaderboardItem(int ClanId, Region Region = Region.Europe);