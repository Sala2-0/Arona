using Global.Models.Api.ClansDomain;
using Global.Enums;
using Global.Extensions;

namespace Global.Models.DB;

public class ClanData
{
    public required uint Id { get; init; }
    public required Region Region { get; init; }
    public string? LastPolledAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow).ToInvariantCultureDateString();
    public Dictionary<int, ClanSnapshotItem> Snapshots { get; init; } = [];
}

public record ClanSnapshotItem(string Date, ClanInfo ClanInfo, IReadOnlyCollection<Member> Members, int? GlobalRank, int? RegionRank, double SuccessFactor);
    
public record Member(ulong Id, string Username, Rank Rank);