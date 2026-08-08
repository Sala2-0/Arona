using Arona.Commands.Autocomplete;
using Arona.Extensions;
using Global;
using Global.Enums;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using Global.Models.DB;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using Team = Global.Enums.Team;

namespace Arona.Commands.Clan;

public partial class ClanCommands
{
    [SubSlashCommand("recent", "Receive any new statistics a clan has gotten since last usage of this command")]
    public async Task RecentAsync(
        [SlashCommandParameter(Name = "clan_tag_or_name", Description = "Clan tag or name", AutocompleteProviderType = typeof(ClanAutocomplete))]
        ClanAutocomplete.Metadata metadata,
        
        [SlashCommandParameter(Name = "days", Description = "Last 1 - 30 days of stats, default = 1")]
        int daysCount = 1
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));
        
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var clanData = clanDataRepo.Get(metadata.Id);

        try
        {
            var membersQuery = await GetMembersAsync(metadata.Id, metadata.Region);
            var newClanData = await GetClanInfoAsync(metadata.Id, metadata.Region);
            var globalRank = await GetClanLeaderboardPositionAsync(metadata.Id);
            var regionRank = await GetClanLeaderboardPositionAsync(metadata.Id, metadata.Region);

            var clan = newClanData.ClanView.Clan;
            var clanFullName = $"[{clan.Tag.DisableMarkdown()}] {clan.Name.DisableMarkdown()}";
            var wowsLadder = newClanData.ClanView.WowsLadder;
            var newMembersData = membersQuery.Items
                .Select(x => new Member(Id: x.Id, Username: x.Name, Rank: x.Role.RankName))
                .ToList();
            var successFactor = ClanUtility.CalculateSuccessFactor(wowsLadder.PublicRating, wowsLadder.BattlesCount, wowsLadder.League.GetExponent());

            if (clanData == null)
            {
                newClanData.ClanView.WowsLadder.Ratings = wowsLadder.Ratings
                    .Where(x => x.SeasonNumber == wowsLadder.SeasonNumber).ToList();
                
                clanData = clanDataRepo.New(metadata.Id, metadata.Region);
                clanData.Snapshots[today.DayNumber] = new ClanSnapshotItem(
                    Date: today.ToInvariantCultureDateString(),
                    ClanInfo: newClanData,
                    Members: newMembersData,
                    GlobalRank: globalRank,
                    RegionRank: regionRank,
                    SuccessFactor: successFactor
                );
            
                // Upsert happens in finally block
            
                await NotInDatabaseAsync(clanFullName);
                return;
            }
        
            if (!clanData.Snapshots.TryGetValue(today.AddDays(-(daysCount - 1)).DayNumber, out var snapshot))
            {
                await NoUpdatesAsync(clanFullName, daysCount);
                return;
            }
            
            // Filter and convert straight into dictionaries keyed by Team
            var currentTeams = wowsLadder.Ratings
                .Where(x => x.SeasonNumber == wowsLadder.SeasonNumber)
                .ToDictionary(x => x.Team);

            var previousTeams = snapshot.ClanInfo.ClanView.WowsLadder.Ratings
                .Where(x => x.SeasonNumber == wowsLadder.SeasonNumber)
                .ToDictionary(x => x.Team);

            var previousWowsLadder = snapshot.ClanInfo.ClanView.WowsLadder;
            var fields = new List<EmbedFieldProperties?>();

            var onSeasonDifference = previousWowsLadder.SeasonNumber != wowsLadder.SeasonNumber;
            if (onSeasonDifference)
            {
                fields.Add(new EmbedFieldProperties()
                    .WithName("Warning")
                    .WithValue("This snapshot contains clan battle data from a different season"));
            }
            else
            {
                fields.AddRange(
                [
                    GetTeamField(previousTeams.GetValueOrDefault(Team.Alpha), currentTeams.GetValueOrDefault(Team.Alpha)),
                    GetTeamField(previousTeams.GetValueOrDefault(Team.Bravo), currentTeams.GetValueOrDefault(Team.Bravo)),
                ]);
            }
            fields.Add(GetMemberUpdatesField(snapshot.Members.ToList(), newMembersData));

            if (fields.All(x => x == null))
            {
                await NoUpdatesAsync(clanFullName, daysCount);
                return;
            }
            
            if (!onSeasonDifference)
            {
                fields.Insert(0, new EmbedFieldProperties
                {
                    Name = "Leaderboard Rankings",
                    Value = $"#{snapshot.GlobalRank} Global ⟹ #{globalRank} Global\n" +
                            $"#{snapshot.RegionRank} {metadata.Region.ToRegionString()} ⟹ #{regionRank} {metadata.Region.ToRegionString()}\n" +
                            $"{snapshot.SuccessFactor} S/F ⟹ {successFactor} S/F"
                });
            }
            
            var embed = await embedCreator.CreateTemplate();
            embed
                .WithTitle(
                    $"[{clan.Tag.DisableMarkdown()}] {clan.Name.DisableMarkdown()} - " +
                    $"Recent statistics ({daysCount} {StringExtensions.GetPlural("day", "days", daysCount)})"
                )
                .AddFields(fields.OfType<EmbedFieldProperties>());

            if (!onSeasonDifference)
            {
                embed.WithColor(new Color((int)wowsLadder.Color));
            }

            await ModifyResponseAsync(options => options.Embeds = [embed]);
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
        finally
        {
            if (clanData is not null)
            {
                clanData.LastPolledAt = today.ToInvariantCultureDateString();
                clanDataRepo.Upsert(clanData);
            }
        }
    }

    private async Task NotInDatabaseAsync(string fullName)
    {
        await ModifyResponseAsync(options => options.WithContent($"Clan **{fullName}** Wasn't in the database. Wait for them to play a clan battle and try again. ^^"));
    }

    private async Task NoUpdatesAsync(string fullName, int attemptedDays)
    {
        await ModifyResponseAsync(options => options.WithContent($"Clan **{fullName}** hasn't had any updates in the last **{attemptedDays}** day(s)."));
    }

    private async Task<ClanMembers> GetMembersAsync(uint clanId, Region region) =>
        await httpClient.GetAndParseAsync<ClanMembers>($"https://clans.worldofwarships.{region.ToDomain()}/api/members/{clanId}/");
    
    private async Task<ClanInfo> GetClanInfoAsync(uint clanId, Region region) =>
        await httpClient.GetAndParseAsync<ClanInfo>($"https://clans.worldofwarships.{region.ToDomain()}/api/clanbase/{clanId}/claninfo/");
    
    private async Task<int?> GetClanLeaderboardPositionAsync(uint clanId, Region? region = null)
    {
        var realm = region == null ? "global" : region.ToRealm();
        var url = $"https://clans.worldofwarships.eu/api/ladder/structure/?clan_id={clanId}&realm={realm}";
        var data = await httpClient.GetAndParseAsync<IReadOnlyCollection<LadderStructureItem>>(url);

        var target = data.FirstOrDefault(x => x.Id == clanId);
        return target?.Rank;
    }

    private static EmbedFieldProperties? GetTeamField(Rating? previous, Rating? current)
    {
        var field = new EmbedFieldProperties();

        if (current is null)
        {
            return null;
        }
        previous ??= ClanUtility.GetDefaultRating(current.Team, current.SeasonNumber);

        if (current.Team != previous.Team)
        {
            throw new ArgumentException("Current team should be the same as the previous team.");
        }
        
        var battlesPlayed = current.BattlesCount - previous.BattlesCount;
        if (battlesPlayed <= 0)
        {
            return null;
        }
        
        var battlesWon = current.WinsCount - previous.WinsCount;
        var winRate = battlesWon / (double)battlesPlayed;
        var pointsDelta = current.PublicRating - previous.PublicRating;

        field.WithName(current.Team + " Team")
            .WithInline()
            .WithValue(
                $"Battles played: {battlesPlayed}\n" +
                $"Win rate: {winRate.ToPercentageString()}\n" +
                $"Total points gained: {pointsDelta}\n\n" +
                
                $"{previous.League} {previous.Division.ToRomanNumeral()} ({previous.DivisionRating}) ⟹ " +
                $"{current.League} {current.Division.ToRomanNumeral()} ({current.DivisionRating})"
            );
        
        return field;
    }

    private static EmbedFieldProperties? GetMemberUpdatesField(List<Member> previous, List<Member> current)
    {
        var field = new EmbedFieldProperties();
        
        var joinedCount = 0;
        var leftCount = 0;
        
        var newMembers = current.Where(member => !previous.Exists(p => p.Id == member.Id));
        var removedMembers = previous.Where(member => !current.Exists(p => p.Id == member.Id));
        
        foreach (var newMember in newMembers)
        {
            joinedCount++;
            field.Value += $"{newMember.Username.DisableMarkdown()} (Joined)\n";
        }

        foreach (var removedMember in removedMembers)
        {
            leftCount++;
            field.Value += $"{removedMember.Username.DisableMarkdown()} (Left)\n";
        }

        if (joinedCount == 0 && leftCount == 0)
        {
            return null;
        }

        foreach (var member in current)
        {
            var previousSnapshot = previous.FirstOrDefault(p => p.Id == member.Id);
            if (previousSnapshot is null)
            {
                continue;
            }

            if (member.Username != previousSnapshot.Username)
            {
                field.Value += $"{previousSnapshot.Username} ⟹ {member.Username}";
            }
        }

        var joinedStr = StringExtensions.GetPlural("player", "players", joinedCount);
        var leftStr = StringExtensions.GetPlural("player", "players", leftCount);
        field.WithName($"{joinedCount} {joinedStr} joined, {leftCount} {leftStr} left");

        return field;
    }
}