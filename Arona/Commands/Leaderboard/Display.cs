using Arona.Extensions;
using Global;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Leaderboard;

public partial class LeaderboardCommands
{
    [SubSlashCommand("display", "Display user-defined leaderboard. For global leaderboard use 'leaderboard latest'")]
    public async Task DisplayAsync()
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));

        var user = userRepo.GetUser(Context.Interaction.User.Id);
        if (user.UserClanLeaderboard.Count is 0)
        {
            await LeaderboardEmptyAsync();
            return;
        }

        var userLeaderboardEmbed = await embedCreator.CreateTemplate();
        userLeaderboardEmbed.WithTitle("User-defined Leaderboard");

        var clanViews = new List<ClanView>();

        try
        {
            // Clan data fetching
            foreach (var element in user.UserClanLeaderboard)
            {
                userLeaderboardEmbed.WithDescription($"Fetching data for clan ID **{element.ClanId}**...");
                EmbedProperties? errorEmbed = null;

                try
                {
                    var data = await httpClient.GetAndParseAsync<ClanInfo>(
                        $"https://clans.worldofwarships.{element.Region.ToDomain()}/api/clanbase/{element.ClanId}/claninfo/"
                    );
                    clanViews.Add(data.ClanView);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                    userLeaderboardEmbed.WithDescription($":x: Failed to fetch data for clan ID **{element.ClanId}**");
                    await Task.Delay(TimeSpan.FromSeconds(1));

                    errorEmbed = await embedCreator.CreateErrorEmbed(e);
                }
                
                await ModifyResponseAsync(options =>
                {
                    List<EmbedProperties> list = [userLeaderboardEmbed];
                    if (errorEmbed is not null)
                    {
                        list.Add(errorEmbed);
                    }

                    options.Embeds = list;
                });
            }
            
            // Clan data sorting
            userLeaderboardEmbed.WithDescription("Sorting data...");
            await ModifyResponseAsync(options => options.Embeds = [userLeaderboardEmbed]);
            
            clanViews = clanViews.OrderByDescending(c => c.WowsLadder.PublicRating).ToList();

            var description = "";
            for (var i = 0; i < clanViews.Count; i++)
            {
                var clan = clanViews[i];
                var successFactor = Math.Round(
                    ClanUtility.CalculateSuccessFactor(
                        clan.WowsLadder.PublicRating,
                        clan.WowsLadder.BattlesCount,
                        clan.WowsLadder.League.GetExponent()
                    ),
                    2
                );

                // Store in variables to reduce code line length
                var league = clan.WowsLadder.League;
                var division = clan.WowsLadder.Division.ToRomanNumeral();
                var rating = clan.WowsLadder.DivisionRating;
                var battlesCount = clan.WowsLadder.BattlesCount;

                description += 
                    $"#{i + 1} `[{clan.Clan.Tag}]` ({league} {division} - {rating}) `BTL: {battlesCount}` `SF: {successFactor}`\n";
            }

            userLeaderboardEmbed.WithDescription(description);
            await ModifyResponseAsync(options => options.Embeds = [userLeaderboardEmbed]);
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
    }

    private async Task LeaderboardEmptyAsync()
    {
        await ModifyResponseAsync(options =>
        {
            options.Content = "Your user-defined leaderboard is empty. >_>";
        });
    }
}