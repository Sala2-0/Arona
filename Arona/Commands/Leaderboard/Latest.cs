using System.ComponentModel;
using System.Globalization;
using Arona.Extensions;
using Global;
using Global.Enums;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Leaderboard;

public partial class LeaderboardCommands
{
    [SubSlashCommand("latest", "Latest clan battles season leaderboard. Default: Hurricane I (Global) [Ratings]")]
    public async Task LatestAsync(
        [SlashCommandParameter(Name = "league", Description = "League")]
        League league = League.Hurricane,

        [SlashCommandParameter(Name = "division", Description = "Division")]
        DivisionChoice division = DivisionChoice.Group1,

        [SlashCommandParameter(Name = "region", Description = "Region")]
        LeaderboardRealmChoice leaderboardRealm = LeaderboardRealmChoice.Global,

        [SlashCommandParameter(Name = "type", Description = "The clan parameter rankings will base on")]
        LeaderboardTypeChoice leaderboardTypeChoice = LeaderboardTypeChoice.Ratings
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));

        if (league == League.Hurricane && division is DivisionChoice.Group2 or DivisionChoice.Group3)
        {
            await WrongHurricaneDivisionAsync(division);
            return;
        }

        try
        {
            Region? region = leaderboardRealm == LeaderboardRealmChoice.Global
                ? null
                : Enum.Parse<Region>(leaderboardRealm.ToString(), ignoreCase: true);
            var data = await GetLeaderboardAsync(league, Enum.Parse<Division>(division.ToString()), region);

            if (data.Count == 0)
            {
                await NoLeagueDataAsync();
                return;
            }

            var leagueExponent = league.GetExponent();
            var leagueColor = league.GetColor();
            var successFactorList = new List<ClanSuccessFactor>();

            var leaderboardEmbed = await embedCreator.CreateTemplate();
            leaderboardEmbed.WithColor(new Color(leagueColor));
            
            var fields = new List<EmbedFieldProperties>();

            switch (leaderboardTypeChoice)
            {
                case LeaderboardTypeChoice.Ratings:
                {
                    leaderboardEmbed.WithTitle(
                        $"Leaderboard - {league.ToString()} {Enum.Parse<Division>(((int)division).ToString()).ToRomanNumeral()} ({ConvertRealmChoice(leaderboardRealm)}) [Ratings]"
                    );

                    foreach (var clan in data)
                    {
                        var successFactor = ClanUtility.CalculateSuccessFactor(clan.PublicRating, clan.BattlesCount, leagueExponent)
                            .ToString("0.##", CultureInfo.InvariantCulture);

                        fields.Add(new EmbedFieldProperties()
                            .WithName(
                                $"**#{clan.Rank}** ({clan.Realm.RealmToRegion().ToRegionString()}) `[{clan.Tag}]` ({clan.DivisionRating}) `BTL: {clan.BattlesCount}` `S/F: {successFactor}`"));
                    }
                    
                    break;
                }
                case LeaderboardTypeChoice.SuccessFactor:
                {
                    foreach (var clan in data)
                    {
                        successFactorList.Add(new ClanSuccessFactor(clan,  Math.Round(
                            ClanUtility.CalculateSuccessFactor(clan.PublicRating, clan.BattlesCount, leagueExponent),
                            2
                        )));
                    }

                    leaderboardEmbed.WithTitle(
                        $"Leaderboard - {league} {Enum.Parse<Division>(((int)division).ToString()).ToRomanNumeral()} ({ConvertRealmChoice(leaderboardRealm)}) [S/F]"
                    );

                    var sorted = successFactorList.OrderByDescending(s => s.SuccessFactor).ToList();

                    for (var i = 0; i < sorted.Count; i++)
                    {
                        var clan = sorted[i].Clan;
                        var sf = sorted[i].SuccessFactor.ToString(CultureInfo.InvariantCulture);

                        fields.Add(
                            new EmbedFieldProperties().WithName(
                                $"**#{i + 1}** ({clan.Realm.RealmToRegion().ToRegionString()}) `[{clan.Tag}]` ({clan.DivisionRating}) `S/F: {sf}` `BTL: {clan.BattlesCount}`"
                            )
                        );
                    }
                    
                    break;
                }
                default:
                {
                    throw new InvalidEnumArgumentException("Invalid leaderboard type");
                }
            }
            
            leaderboardEmbed.WithFields(fields);
            await ModifyResponseAsync(options => options.Embeds = [leaderboardEmbed]);
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
    }

    public enum LeaderboardRealmChoice
    {
        [SlashCommandChoice(Name = "Global")]
        Global,
        
        [SlashCommandChoice(Name = "EU")]
        Europe,
        
        [SlashCommandChoice(Name = "NA")]
        NorthAmerica,
        
        [SlashCommandChoice(Name = "ASIA")]
        Asia
    }

    public enum LeaderboardTypeChoice
    {
        [SlashCommandChoice(Name = "Ratings")]
        Ratings,
        
        [SlashCommandChoice(Name = "S/F")]
        SuccessFactor
    }

    public enum DivisionChoice
    {
        [SlashCommandChoice(Name = "I")]
        Group1   = 1,
        
        [SlashCommandChoice(Name = "II")]
        Group2   = 2,
        
        [SlashCommandChoice(Name = "III")]
        Group3   = 3
    }
    
    private record ClanSuccessFactor(LadderStructureItem Clan, double SuccessFactor);

    private async Task WrongHurricaneDivisionAsync(DivisionChoice attemptedDivision)
    {
        await ModifyResponseAsync(options =>
        {
            options.Content = $"❌ Hurricane {attemptedDivision} doesn't exist.";
        });
    }

    private async Task NoLeagueDataAsync()
    {
        await ModifyResponseAsync(options =>
        {
            options.Content = "❌ No data found for the specified league and division.";
        });
    }

    private static string ConvertRealmChoice(LeaderboardRealmChoice choice) => choice switch
    {
        LeaderboardRealmChoice.Europe             => "EU",
        LeaderboardRealmChoice.NorthAmerica       => "NA",
        LeaderboardRealmChoice.Asia               => "ASIA",
        LeaderboardRealmChoice.Global             => "Global",
        _                                         => "Undefined"
    };

    private async Task<IReadOnlyCollection<LadderStructureItem>> GetLeaderboardAsync(
        League league = League.Hurricane,
        Division division = Division.Group1,
        Region? region = null,
        int? seasonNumber = null
    )
    {
        var realmParam = region is not null ? region.ToRealm() : "global";
        var seasonParam = seasonNumber is not null ? seasonNumber.ToString()! : "";
        var finalUrl = $"https://clans.worldofwarships.eu/api/ladder/structure/?league={(int)league}&division={(int)division}&realm={realmParam}&season={seasonParam}";
        
        return await httpClient.GetAndParseAsync<IReadOnlyCollection<LadderStructureItem>>(finalUrl);
    }
}