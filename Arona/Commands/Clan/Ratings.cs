using Arona.Commands.Autocomplete;
using Arona.Extensions;
using Global;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Clan;

public partial class ClanCommands
{
    [SubSlashCommand("ratings", "Get information about a clan's clan battle standing in any season")]
    public async Task RatingsAsync(
        [SlashCommandParameter(Name = "clan_tag_or_name", Description = "Clan tag or name", AutocompleteProviderType = typeof(ClanAutocomplete))]
        ClanAutocomplete.Metadata metadata,
        int season = -1
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));
        
        var domain = metadata.Region.ToDomain();

        try
        {
            var data = await httpClient.GetAndParseAsync<ClanInfo>($"https://clans.worldofwarships.{domain}/api/clanbase/{metadata.Id}/claninfo/");
            var clan = data.ClanView.Clan;
            var clanPage = $"https://clans.worldofwarships.{domain}/clan-profile/{metadata.Id}";
            
            var selectedSeason = season == -1
                ? data.ClanView.WowsLadder.SeasonNumber
                : season;

            if (selectedSeason > data.ClanView.WowsLadder.SeasonNumber)
            {
                await SeasonNotFoundAsync(selectedSeason);
                return;
            }
            
            var clanRatingsList = data.ClanView.WowsLadder.Ratings;
            var targetRatings = clanRatingsList.Where(x => x.SeasonNumber == selectedSeason).ToArray();

            if (targetRatings.Length is 0)
            {
                await NoBattlesPlayedAsync(clan.Tag, clan.Name, selectedSeason);
                return;
            }

            var ratingsInfoEmbed = await embedCreator.CreateTemplate();
            ratingsInfoEmbed.WithTitle($"[{clan.Tag.DisableMarkdown()}] {clan.Name.DisableMarkdown()}")
                .WithColor(new Color(clan.Color.ParseHex()))
                .WithDescription("Clan Page: " + clanPage);
            foreach (var rating in targetRatings)
            {
                var embedField = new EmbedFieldProperties().WithName(rating.Team.ToString()).WithInline().WithValue(
                    "League: " + rating.League + '\n' +
                    "Division: " + rating.Division.ToRomanNumeral() + '\n' +
                    "Rating: " + rating.DivisionRating + "\n\n" +
                    
                    "Battles: " + rating.BattlesCount + '\n' +
                    "Win rate: " + ClanUtility.CalculateWinRate(rating.BattlesCount, rating.WinsCount).ToPercentageString() + '\n' +
                    "S/F: " + ClanUtility.CalculateSuccessFactor(rating.PublicRating, rating.BattlesCount, rating.League.GetExponent())
                );
                
                ratingsInfoEmbed.AddFields(embedField);
            }
            
            await ModifyResponseAsync(options => options.Embeds = [ratingsInfoEmbed]);
        }
        catch(Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
    }

    private async Task SeasonNotFoundAsync(int attemptedSeason)
    {
        await ModifyResponseAsync(options =>
        {
            options.Content = $":x: Season '{attemptedSeason}' doesn't exist.";
        });
    }

    private async Task NoBattlesPlayedAsync(string tag, string name, int season)
    {
        await ModifyResponseAsync(options =>
        {
            options.Content = $"Clan **[{tag.DisableMarkdown()}] {name.DisableMarkdown()}** has not played any battles in season '{season}'";
        });
    }
}