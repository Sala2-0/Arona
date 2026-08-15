using Arona.Extensions.NetCord;
using Arona.Services;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands;

[GlobalSlashCommand("replay", "Minimap render related commands")]
public class RenderCommand(MinimapRenderService renderer, EmbedCreator embedCreator) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SubSlashCommand("render", "Parse a replay into a minimap render format")]
    public async Task HandleCommandAsync(
        Attachment replayFile,
        
        MinimapRenderService.Encoder encoder,
        
        [SlashCommandParameter(Name = "show_ship_config", Description = "Show ship config range circles (detection, main battery, secondary, etc.)")]
        bool showShipConfig = false,
        
        [SlashCommandParameter(Name = "enable_team_roster", Description = "Show team roster (stats panel will be disabled)")]
        bool enableTeamRoster = false,
        
        [SlashCommandParameter(Name = "show_player_names", Description = "Show player names next to their ship icons")]
        bool showPlayerNames = false,
        
        [SlashCommandParameter(Name = "include_pre_battle", Description = "Include pre-battle phase")]
        bool includePreBattle = false
    )
    {
        if (!renderer.IsActive)
        {
            await RespondAsync(InteractionCallback.Message("The binary to render minimaps is currently not available. >_<"));
            return;
        }
        
        var fileInfo = replayFile.FileName.Split('.');
        var fileName = fileInfo.First();
        var fileExtension = fileInfo.Last();
        
        if (fileExtension != "wowsreplay")
        {
            await RespondAsync(InteractionCallback.Message("Not a replay file."));
            return;
        }

        var statusEmbed = await embedCreator.CreateTemplate();
        statusEmbed.WithTitle("Minimap Renderer by landaire")
            .WithColor(EmbedCreator.GetColor(EmbedCreator.StatusColor.Yellow))
            .AddFields(new EmbedFieldProperties().WithName("Status").WithValue("Preparing..."));
        
        await RespondAsync(
            InteractionCallback.Message(new InteractionMessageProperties().AddEmbeds(statusEmbed))
        );
        await Task.Delay(TimeSpan.FromSeconds(1));
        
        renderer.StatusUpdated += async (_, args) =>
        {
            statusEmbed.WithColor(args.Color)
                .WithDescription(args.Description)
                .WithFields(args.Fields);

            try
            {
                await ModifyResponseAsync(options =>
                {
                    options.AddEmbeds(statusEmbed);

                    if (args.FileStream is null)
                    {
                        return;
                    }

                    args.FileStream.Position = 0;
                    options.AddAttachments(new AttachmentProperties($"{fileName}.mp4", args.FileStream));
                });
            }
            catch (RestException e) when ((int)e.StatusCode >= 500)
            {
                Console.WriteLine("[API Unavailable]: " + e.StatusCode);
                Console.WriteLine(e.Message);

                if (args.FileStream is not null)
                {
                    SendDelayedError("Discord API went down! Caused me to not be able to send the replay file... >.<");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);

                if (args.FileStream is not null)
                {
                    SendDelayedError("Error with discord API caused me to not be able to send the replay file... >.<");
                }
            }
            finally
            {
                if (args.FileStream is not null)
                {
                    await args.FileStream.DisposeAsync();
                }
            }
        };

        var optionalParams = "";
        if (showShipConfig)
        {
            optionalParams += "--show-ship-config ";
        }

        if (enableTeamRoster)
        {
            optionalParams += "--team-rosters ";
        }

        if (showPlayerNames)
        {
            optionalParams += "--show-player-names ";
        }

        if (includePreBattle)
        {
            optionalParams += "--include-pre-battle ";
        }
        
        await renderer.Render(replayFile, encoder, optionalParams);
        
        await Task.Delay(TimeSpan.FromSeconds(10));
    }

    private void SendDelayedError(string message)
    {
        try
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(60));
                await FollowupAsync(message);
            });
        }
        catch (Exception e)
        {
            Console.WriteLine("Failed to send error information to user: " + e.Message);
        }
    }
}