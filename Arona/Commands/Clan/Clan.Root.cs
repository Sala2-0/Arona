using Arona.Extensions.NetCord;
using Arona.Services;
using Global.Interfaces;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands.Clan;

[GlobalSlashCommand("clan", "Collection of commands for clan information")]
public partial class ClanCommands(
    HttpClient httpClient,
    EmbedCreator embedCreator,
    IClanDataRepository clanDataRepo
) : ApplicationCommandModule<ApplicationCommandContext>;