using Arona.AppSettings;
using Arona.Commands.Autocomplete;
using Arona.Extensions;
using Arona.Services;
using Global.Extensions;
using Microsoft.Extensions.Options;
using Models.Api.Official;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Activity;

public class ActivityCommand(
    HttpClient httpClient,
    IOptions<WargamingSettings> appSettings,
    EmbedCreator embedCreator,
    InteractionDataCache cache
) : ApplicationCommandModule<ApplicationCommandContext>
{
    private readonly WargamingSettings _wargamingSettings = appSettings.Value ?? throw new ArgumentNullException(nameof(appSettings));
    
    [SlashCommand("activity", "Display a player's clan battle activity in each season")]
    public async Task HandleCommandAsync(
        [SlashCommandParameter(Name = "player", AutocompleteProviderType = typeof(PlayerSearchAutocomplete))]
        PlayerSearchAutocomplete.Metadata metadata
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));

        try
        {
            var response = await httpClient.GetAndParseAsync<ResponseObject<PlayerSeasonStats>>(
                $"https://api.worldofwarships.{metadata.Region.ToDomain()}/wows/clans/seasonstats/?" +
                $"application_id={_wargamingSettings.ApplicationId}&" +
                $"&account_id={metadata.AccountId}"
            );
            var seasonDataResponse = await httpClient.GetAndParseAsync<ResponseObject<SeasonData>>(
                $"https://api.worldofwarships.eu/wows/clans/season/?application_id={_wargamingSettings.ApplicationId}"
            );

            if (!response.Data.TryGetValue(metadata.AccountId.ToString(), out var data))
            {
                await ModifyResponseAsync(o => o.WithContent("The API response was broken."));
                return;
            }

            if (data.Seasons.Count is 0)
            {
                await ModifyResponseAsync(o =>
                    o.WithContent($"Player '**{metadata.Nickname.DisableMarkdown()}**' has not played clan battles."));
                return;
            }

            var list = data.Seasons.ToList();
            list.Sort((a, b) => b.Battles - a.Battles);

            var dictionary = new Dictionary<uint, EmbedProperties>();

            uint page = 0;
            var iteration = 0;
            foreach (var season in list)
            {
                if (!dictionary.ContainsKey(page))
                {
                    var pageEmbed = await embedCreator.CreateTemplate();
                    pageEmbed.WithTitle($"{metadata.Nickname.DisableMarkdown()} ({metadata.Region.ToString()}) - CW activity");
                    dictionary.Add(page, pageEmbed);
                }

                if (iteration++ == 10)
                {
                    page++;
                    iteration = 0;
                    continue;
                }

                dictionary[page]
                    .AddFields(new EmbedFieldProperties()
                    .WithName($"S{season.SeasonId} {seasonDataResponse.Data[season.SeasonId.ToString()].Name}")
                    .WithValue($"`{season.Battles}` BTL -> `{Math.Round((double)season.Wins / season.Battles * 100, 2).ToString(System.Globalization.CultureInfo.InvariantCulture)}%` W/B"));
            }

            var message = await Context.Interaction.GetResponseAsync();
            cache.Store(Context.Interaction.Id, dictionary, TimeSpan.FromSeconds(30), message);

            var button = new ButtonProperties($"activity:{Context.Interaction.Id}:{1}", ">", ButtonStyle.Secondary);

            await ModifyResponseAsync(o =>
            {
                o.Embeds = [dictionary[0]];
                o.Components = [new ActionRowProperties().WithComponents([button])];
            });
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(o => o.Embeds = [errorEmbed]);
        }
    }
}