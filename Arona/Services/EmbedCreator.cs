using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

namespace Arona.Services;

public class EmbedCreator(GatewayClient client)
{
    public enum StatusColor
    {
        Red = 0xf55656,
        Yellow = 0xf5d356,
        Green = 0x3AB27F
    }
    
    public static Color GetColor(StatusColor statusColor) => new((int)statusColor);
    
    public async Task<EmbedProperties> CreateTemplate()
    {
        var embed = new EmbedProperties()
            .WithAuthor(new EmbedAuthorProperties().WithName("Arona").WithIconUrl(await GetBotIcon()))
            .WithFooter(new EmbedFooterProperties().WithText("https://github.com/Sala2-0/Arona"));
        
        return embed;
    }

    public async Task<EmbedProperties> CreateErrorEmbed(Exception ex)
    {
        var embed = await CreateTemplate();
        
        var stackTrace = ex.StackTrace ?? "No stack trace available.";
        if (stackTrace.Length > 1000) 
        {
            stackTrace = $"```csharp\n{stackTrace.Substring(0, 980)}...\n```";
        }
        else 
        {
            stackTrace = $"```csharp\n{stackTrace}\n```";
        }

        embed.WithTitle("Application Error :x:")
            .WithDescription(ex.Message)
            .AddFields(new EmbedFieldProperties().WithName("Stack Trace").WithValue(stackTrace));
        
        return embed;
    }

    private async Task<string> GetBotIcon()
    {
        var botUser = await client.Rest.GetCurrentUserAsync();
        var botIcon = botUser.GetAvatarUrl()!;
        
        return botIcon.ToString();
    }
}