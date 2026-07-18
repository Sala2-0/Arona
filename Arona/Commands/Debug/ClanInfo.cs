using Arona.Commands.Autocomplete;
using Global.Extensions;
using Arona.Extensions.NetCord;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Debug;

public class ClanInfo : ApplicationCommandModule<ApplicationCommandContext>
{
    [GlobalSlashCommand("claninfo", "Get link to clan's claninfo data")]
    public static InteractionCallbackProperties HandleCommandAsync(
        [SlashCommandParameter(Name = "clan_tag_or_name", AutocompleteProviderType = typeof(ClanAutocomplete))]
        ClanAutocomplete.Metadata metadata
    ) => InteractionCallback.Message(new InteractionMessageProperties()
        .WithContent($"https://clans.worldofwarships.{metadata.Region.ToDomain()}/api/clanbase/{metadata.Id}/claninfo/")
        .WithFlags(MessageFlags.Ephemeral));
}