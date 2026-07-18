using Arona.Services;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;

namespace Arona.Commands.Activity;

public class IterateButton(InteractionDataCache cache) : ComponentInteractionModule<ButtonInteractionContext>
{
    [ComponentInteraction("activity")]
    public async Task HandleClickAsync(ulong interactionId, uint page) {
        var cacheEntry = cache.Get(interactionId);

        if (cacheEntry is null)
        {
            await RespondAsync(InteractionCallback.ModifyMessage(o => o.WithContent("")));
            await Context.Interaction.SendFollowupMessageAsync(new InteractionMessageProperties().WithContent("Interaction has expired!!"));
            return;
        }
    
        cacheEntry.ResetTimer();
        var data = (Dictionary<uint, EmbedProperties>)cacheEntry.Data;

        var buttons = new List<ButtonProperties>();
        if (data.ContainsKey(page - 1))
        {
            buttons.Add(new ButtonProperties($"activity:{interactionId}:{page - 1}", "<", ButtonStyle.Secondary));
        }
        if (data.ContainsKey(page + 1))
        {
            buttons.Add(new ButtonProperties($"activity:{interactionId}:{page + 1}", ">", ButtonStyle.Secondary));
        }
        
        await RespondAsync(InteractionCallback.ModifyMessage(o =>
        {
            o.Embeds = [data[page]];
            o.Components =
            [
                new ActionRowProperties().WithComponents(buttons)
            ];
        }));
    }
}