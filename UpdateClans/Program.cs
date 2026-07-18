using LiteDB;
using Global.Models.DB;
using Global.Models.Api.ClansDomain;
using Global.Enums;
using Global;
using Global.Extensions;

if (args.Length is 0)
{
    Console.WriteLine("No database file path provided.");
    return;
}

var filePathArg = args[0];
if (!File.Exists(filePathArg))
{
    Console.WriteLine($"File {filePathArg} not found");
    return;
}

var db = new LiteDatabase($"Filename={filePathArg}; Connection=shared");
var collection = db.GetCollection<ClanData>("ClanSnapshots");
var httpClient = new HttpClient();

var today = DateOnly.FromDateTime(DateTime.UtcNow);

if (collection.Count() == 0)
{
    Console.WriteLine("[LOG]: Collection is empty.");
    return;
}

var clansToUpdate = collection.FindAll()
    .Where(snapshot => snapshot is not null && !snapshot.Snapshots.ContainsKey(today.DayNumber))
    .ToList();

if (clansToUpdate.Count == 0)
{
    Console.WriteLine("[LOG]: No clans need updating today.");
    return;
}

foreach (var clanData in clansToUpdate)
{
    DateOnly? lastPolledDate = clanData.LastPolledAt != null
        ? DateOnly.Parse(clanData.LastPolledAt)
        : null;
    
    // Stop snapshotting the clan since it hasn't been polled for 2 weeks
    if (lastPolledDate is null || lastPolledDate < today.AddDays(-14))
    {
        clanData.LastPolledAt = null;
        continue;
    }

    // Erase data older than 90 days
    clanData.Snapshots.Remove(today.AddDays(-91).DayNumber);
    
    var domain = clanData.Region.ToDomain();
    var id = clanData.Id;
    
    var clanInfo = await httpClient.GetAndParseAsync<ClanInfo>($"https://clans.worldofwarships.{domain}/api/clanbase/{id}/claninfo/");
    var membersData = await httpClient.GetAndParseAsync<ClanMembers>($"https://clans.worldofwarships.{domain}/api/members/{id}/");
    var globalRank = await GetClanLeaderboardPositionAsync(id);
    var regionRank = await GetClanLeaderboardPositionAsync(id, clanData.Region);

    var wowsLadder = clanInfo.ClanView.WowsLadder;
    clanInfo.ClanView.WowsLadder.Ratings = wowsLadder.Ratings
        .Where(x => x.SeasonNumber == wowsLadder.SeasonNumber).ToList();

    clanData.Snapshots[today.DayNumber] = new ClanSnapshotItem(
        Date: today.ToInvariantCultureDateString(),
        ClanInfo: clanInfo,
        Members: membersData.Items
            .Select(x => new Member(Id: x.Id, Username: x.Name, Rank: x.Role.RankName))
            .ToList(),
        GlobalRank: globalRank,
        RegionRank: regionRank,
        SuccessFactor: ClanUtility.CalculateSuccessFactor(wowsLadder.PublicRating, wowsLadder.BattlesCount, wowsLadder.League.GetExponent())
    );

    var updated = collection.Update(clanData);
    if (updated)
    {
        Console.WriteLine("[LOG]: Updated clan " + id + $" ({clanData.Region})");
    }
    else
    {
        Console.WriteLine("[LOG]: Failed to update clan " + id + $" ({clanData.Region})");
    }
}

Console.WriteLine("[LOG]: Finished");

return;

async Task<int?> GetClanLeaderboardPositionAsync(uint clanId, Region? region = null)
{
    var realm = region == null ? "global" : region.ToRealm();
    var url = $"https://clans.worldofwarships.eu/api/ladder/structure/?clan_id={clanId}&realm={realm}";
    var data = await httpClient.GetAndParseAsync<IReadOnlyCollection<LadderStructureItem>>(url);

    var target = data.FirstOrDefault(x => x.Id == clanId);
    return target?.Rank;
}