using NetCord;
using NetCord.Services.ApplicationCommands;

namespace Arona.Extensions.NetCord;

/// <summary>
/// A subset of <see cref="SlashCommandAttribute"/> that allows the use of slash command everywhere
/// </summary>
public class GlobalSlashCommandAttribute : SlashCommandAttribute
{
    public GlobalSlashCommandAttribute(string name, string description) : base(name, description)
    {
        IntegrationTypes = [ApplicationIntegrationType.UserInstall, ApplicationIntegrationType.GuildInstall];
        Contexts = [InteractionContextType.DMChannel, InteractionContextType.Guild, InteractionContextType.BotDMChannel];
    }
}