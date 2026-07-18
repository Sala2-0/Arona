using Arona.AppSettings;
using Arona.Extensions;
using Arona.Utility;
using Microsoft.Extensions.Options;
using Models.Api.Official;
using Global.Enums;
using Global.Extensions;
using NetCord;
using NetCord.Services.ApplicationCommands;
using Choice = NetCord.Rest.ApplicationCommandOptionChoiceProperties;

namespace Arona.Commands.Autocomplete;

public class PlayerSearchAutocomplete(HttpClient httpClient, IOptions<WargamingSettings> appSettings) : IAutocompleteProvider<AutocompleteInteractionContext>
{
    private readonly WargamingSettings _wargamingSettings = appSettings.Value ?? throw new ArgumentNullException(nameof(appSettings));
    
    public async ValueTask<IEnumerable<Choice>?> GetChoicesAsync(
        ApplicationCommandInteractionDataOption option,
        AutocompleteInteractionContext context
    )
    {
        var input = option.Value ?? string.Empty;
        var (domain, search) = InputParser.ParseInput(input);

        if (search is null)
        {
            return GetExamples();
        }

        try
        {
            var data = await httpClient.GetAndParseAsync<ResponseArray<PlayerListItem>>(
                $"https://api.worldofwarships.{domain}/wows/account/list/?" +
                $"application_id={_wargamingSettings.ApplicationId}" +
                $"&search={search}"
            );

            return data.Data.Take(25)
                .Select(x => new Choice(
                    name: $"{x.Nickname} ({domain.DomainToRegion().ToRegionString()})",
                    stringValue: $"{x.AccountId},{domain},{x.Nickname}")
                );
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return [];
        }
    }
    
    private static Choice[] GetExamples() => [new ("Ex: EU Yurizono_Seia_", "557422466,eu,Yurizono_Seia_")];
    
    public record Metadata(ulong AccountId, Region Region, string Nickname);
    
    public class TypeReader<TContext> : SlashCommandTypeReader<TContext> where TContext : IApplicationCommandContext
    {
        public override ApplicationCommandOptionType Type => ApplicationCommandOptionType.String;

        public override ValueTask<SlashCommandTypeReaderResult> ReadAsync(
            string value,
            TContext context,
            SlashCommandParameter<TContext> parameter,
            ApplicationCommandServiceConfiguration<TContext> configuration,
            IServiceProvider? serviceProvider
        )
        {
            try
            {
                var split = value.Split(',');

                return new(
                    SlashCommandTypeReaderResult.Success(new Metadata(
                        AccountId: uint.Parse(split[0]),
                        Region: split[1].DomainToRegion(),
                        Nickname: split[2]
                    ))
                );
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return new (SlashCommandTypeReaderResult.ParseFail(parameter.Name));
            }
        }
    }
}