using Arona.Commands.Autocomplete;
using Arona.Extensions;
using Global.Extensions;
using Global.Models.Api.ClansDomain;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Clan;

public partial class ClanCommands
{
    [SubSlashCommand("members", "List all members in a clan")]
    public async Task MembersAsync(
        [SlashCommandParameter(Name = "clan_tag_or_name", Description = "Clan tag or name", AutocompleteProviderType = typeof(ClanAutocomplete))]
        ClanAutocomplete.Metadata metadata
    )
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        await Task.Delay(TimeSpan.FromSeconds(1));
        
        var domain = metadata.Region.ToDomain();
        
        try
        {
            var membersData = await httpClient.GetAndParseAsync<ClanMembers>($"https://clans.worldofwarships.{domain}/api/members/{metadata.Id}/");
            var clanData = await httpClient.GetAndParseAsync<ClanInfo>($"https://clans.worldofwarships.{domain}/api/clanbase/{metadata.Id}/claninfo/");

            var clan = clanData.ClanView.Clan;
            var members = membersData.Items.OrderByDescending(x => x.Role.Rank).ToArray();

            var membersEmbed = await embedCreator.CreateTemplate();
            membersEmbed.WithTitle($"[{clan.Tag.DisableMarkdown()}] {clan.Name.DisableMarkdown()}")
                .WithColor(new Color(clan.Color.ParseHex()));

            foreach (var member in members)
            {
                membersEmbed.Description += member.Name.DisableMarkdown() + '\n';
            }

            await ModifyResponseAsync(options => options.Embeds = [membersEmbed]);
        }
        catch (Exception e)
        {
            var errorEmbed = await embedCreator.CreateErrorEmbed(e);
            await ModifyResponseAsync(options => options.Embeds = [errorEmbed]);
        }
    }
}