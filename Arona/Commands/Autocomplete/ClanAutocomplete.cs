using NetCord;
using NetCord.Services.ApplicationCommands;
using Arona.Extensions;
using Arona.Utility;
using Global.Enums;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using Choice = NetCord.Rest.ApplicationCommandOptionChoiceProperties;

namespace Arona.Commands.Autocomplete;

public class ClanAutocomplete(HttpClient httpClient): IAutocompleteProvider<AutocompleteInteractionContext>
{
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
            var data = await httpClient.GetAndParseAsync<ClanSearchAutocompleteResult>(
                $"https://clans.worldofwarships.{domain}/api/search/autocomplete/?" +
                $"search={search}" +
                $"&type=clans"
            );
            
            var choices = data.Results
                .Take(8)
                .Select(x =>
                    new Choice($"[{x.Tag}] {x.Name} ({domain.DomainToRegion().ToRegionString()})", $"{x.Id},{domain},{x.Tag},{x.Name}")
                );

            return choices;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return [];
        }
    }
    
    
    private static Choice[] GetExamples() => [
        new ("Ex: NTT", "500205591,eu"),
        new ("Ex: NA RESIN", "1000048416,com"),
        new ("Ex: EU SEIA", "500256050,eu")
    ];
    
    public record Metadata(uint Id, Region Region);
    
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
                        Id: uint.Parse(split[0]),
                        Region: split[1].DomainToRegion()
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