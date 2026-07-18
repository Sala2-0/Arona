using Arona.Commands.Autocomplete;
using Arona.Extensions;
using Global.Enums;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using Global.Models.DB;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Leaderboard;

public partial class LeaderboardCommands
{
    [SubSlashCommand("add", "Add a clan to user-defined leaderboard (max 25)")]
    public async Task AddAsync(
        [SlashCommandParameter(
            Name = "clan_tag",
            Description = "The tag of the clan you want to add. For multiple clans separate with space.",
            AutocompleteProviderType = typeof(LeaderboardAddAutocomplete)
        )]
        string input
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));

        var user = userRepo.GetUser(Context.Interaction.User.Id);

        if (user.UserClanLeaderboard.Count >= 25)
        {
            await ModifyResponseAsync(options => options.Content = "Max 25 clans per user reached. >_>");
            return;
        }
        
        var parsedList = ParseInput(input);
        var maxCount = Math.Min(parsedList.Count, 25 - user.UserClanLeaderboard.Count);

        var informationEmbed = await embedCreator.CreateTemplate();
        informationEmbed.WithTitle($"Adding clans... (0 / {maxCount})");

        var clansAdded = 0;
        var failedClans = 0;

        try
        {
            for (var i = 0; i < maxCount; i++)
            {
                var element = parsedList[i];
                
                informationEmbed.WithDescription("Adding " +  element.Tag.ToUpper().DisableMarkdown() + "...");
                await ModifyResponseAsync(options => options.Embeds = [informationEmbed]);
                await Task.Delay(TimeSpan.FromSeconds(0.5));

                EmbedProperties? errorEmbed = null;
                
                try
                {
                    var domain = element.Region.ToDomain();
                    var data = await httpClient.GetAndParseAsync<ClanSearchAutocompleteResult>(
                        $"https://clans.worldofwarships.{domain}/api/search/autocomplete/?search={element.Tag}&type=clans"
                    );

                    var firstClanResult = data.Results.FirstOrDefault();
                    if (firstClanResult is null || user.UserClanLeaderboard.Exists(x => x.ClanId == firstClanResult.Id))
                    {
                        failedClans++;
                    }
                    else
                    {
                        user.UserClanLeaderboard.Add(new UserClanLeaderboardItem(firstClanResult.Id, element.Region));
                        clansAdded++;
                    }
                }
                catch (Exception e)
                {
                    errorEmbed = await embedCreator.CreateErrorEmbed(e);
                    failedClans++;
                }

                informationEmbed.WithTitle($"Adding clans... ({clansAdded + failedClans} / {maxCount})");
                informationEmbed.WithFields([
                    new EmbedFieldProperties().WithName("Clans added: " + clansAdded).WithInline(),
                    new EmbedFieldProperties().WithName("Clans failed to add: " + failedClans).WithInline(),
                ]);
                
                await ModifyResponseAsync(options =>
                {
                    List<EmbedProperties> list = [informationEmbed];
                    if (errorEmbed is not null)
                    {
                        list.Add(errorEmbed);
                    }

                    options.Embeds = list;
                });
            }
            
            userRepo.Upsert(user);

            informationEmbed.WithTitle("Finished")
                .WithDescription(null);
            
            await ModifyResponseAsync(options => options.Embeds = [informationEmbed]);
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
    }

    private record ClanTagObject(string Tag, Region Region);

    private static List<ClanTagObject> ParseInput(string input)
    {
        var list = new List<ClanTagObject>();
        var regionAndClans = input.Split(' ');

        foreach (var element in regionAndClans)
        {
            var region = Region.Europe;
            string tag;

            if (element.Contains(':') && !element.StartsWith(':'))
            {
                var split = element.Split(':');
                region = split[0].RegionStringToEnum();
                tag = split[1];
            }
            else
            {
                tag = element.Replace(':', ' ').Trim();
            }
            
            list.Add(new ClanTagObject(tag, region));
        }
        
        return list;
    }
}