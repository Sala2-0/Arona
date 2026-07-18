using NetCord;
using NetCord.Services.ApplicationCommands;
using Choice = NetCord.Rest.ApplicationCommandOptionChoiceProperties;

namespace Arona.Commands.Autocomplete;

/// <summary>
/// Serves as an example generator for when input is empty
/// </summary>
public class LeaderboardAddAutocomplete : IAutocompleteProvider<AutocompleteInteractionContext>
{
    public ValueTask<IEnumerable<Choice>?> GetChoicesAsync(
        ApplicationCommandInteractionDataOption option,
        AutocompleteInteractionContext context
    ) => ValueTask.FromResult<IEnumerable<Choice>?>(
        [ new Choice("Ex: -TWA- NA:RESIN ASIA:AYAYA", "-TWA- NA:RESIN ASIA:AYAYA") ]
    );
}