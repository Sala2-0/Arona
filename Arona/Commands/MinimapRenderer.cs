using System.Diagnostics;
using System.Text.RegularExpressions;
using Arona.Services;
using Arona.Services.Message;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace Arona.Commands;

public class MinimapRenderer(ErrorService errorService) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("render", "Render a WoWs replay file into a minimap video")]
    public async Task RenderAsync(Attachment replayFile, string outputName = "replay")
    {
        var fileExtension = replayFile.FileName.Split('.').Last();
        if (fileExtension != "wowsreplay")
        {
            await Context.Interaction.SendResponseAsync(InteractionCallback.Message("Not a replay file."));
        }
        
        var deferredMessage = await DeferredMessage.CreateAsync(Context.Interaction);
        
        var tempDir = Path.GetTempPath();
        var tempFile = Path.Combine(tempDir, $"{Guid.NewGuid()}.wowsreplay");
        
        await File.WriteAllBytesAsync(tempFile, await GetReplayByteData(replayFile.Url));
        var renderTask = RenderAsync(tempFile);

        var timer = Stopwatch.StartNew();
        while (!renderTask.IsCompleted)
        {
            await deferredMessage.EditAsync(new MessageProperties()
                .WithContent($"**Rendering...** ({Math.Round(timer.Elapsed.TotalSeconds, 1)} s)"));
            
            await Task.WhenAny(renderTask, Task.Delay(500));
        }

        try
        {
            using var renderResult = await renderTask;
            switch (renderResult.Code)
            {
                case ResultCode.Success:
                    await deferredMessage.EditAsync(new MessageProperties()
                        .WithContent($"**Done!** :white_check_mark:\n" +
                                     $"Time elapsed: {Math.Round(timer.Elapsed.TotalSeconds, 1)} s")
                        .WithAttachments([new AttachmentProperties($"{outputName}.mp4", renderResult.File!)]));
                    break;
                case ResultCode.Error:
                    await deferredMessage.EditAsync(new MessageProperties()
                        .WithContent($"**Error** :x:\n{renderResult.Message}"));
                    break;
                case ResultCode.ReplayTooLarge:
                    await deferredMessage.EditAsync(new MessageProperties()
                        .WithContent(
                            ":x: Unfortunately the minimap render file size is too large so I cannot send >.>\n" +
                            "Perhaps try again later?"));
                    break;
                default:
                    await deferredMessage.EditAsync(new MessageProperties()
                        .WithContent($"**Error** :x:\nUnknown enum value"));
                    break;
            }
        }
        catch (Exception e)
        {
            await errorService.NotifyUserOfErrorAsync(interaction: Context.Interaction, ex: e, deferredMode: true);
            await errorService.PrintErrorAsync(e);
        }
        
        // For now, the file that actually appeared in directory will still be called Replay.mp4
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "Replay.mp4")))
        {
            File.Delete(Path.Combine(AppContext.BaseDirectory, "Replay.mp4"));
        }
    }
    
    private enum ResultCode
    {
        Success, 
        Error,
        ReplayTooLarge
    }

    private struct RenderResult : IDisposable
    {
        public ResultCode Code { get; set; }
        public FileStream? File { get; set; }
        public string? Message { get; set; }

        public void Dispose()
        {
            File?.Dispose();
        }
    }

    private static async Task<RenderResult> RenderAsync(string filePath)
    {
        var result = new RenderResult { File = null };
        
        try
        {
            var gameVersionsPath = Debugger.IsAttached
                ? Path.Combine(AppContext.BaseDirectory, "GameVersions")
                : Config.GameVersionsPath;
            
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(AppContext.BaseDirectory, "minimap_renderer"),
                Arguments = $"--cpu --extracted-dir {gameVersionsPath} --output Replay.mp4 {filePath}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            
            using var process = new Process();
            process.StartInfo = psi;
            process.Start();
            await process.WaitForExitAsync();

            if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "Replay.mp4")))
            {
                result.Code = ResultCode.Error;
                
                var errorOutput = await process.StandardError.ReadToEndAsync();
                const string pattern = "\"([^\"]*)\"";
                
                var match = Regex.Match(errorOutput, pattern);

                result.Message = match.Success
                    ? match.Groups[1].Value
                    : "Internal Error";
            }
            else
            {
                await Task.Delay(500);
            
                var outFile = new FileStream(Path.Combine(AppContext.BaseDirectory, "Replay.mp4"), FileMode.Open);
                if (outFile.Length > 25 * 1024 * 1024)
                {
                    result.Code = ResultCode.ReplayTooLarge;
                }
                else
                {
                    result.Code = ResultCode.Success;
                    result.File = outFile;
                }
            }
            
            return result;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            
            result.Code = ResultCode.Error;
            result.Message = e.Message;
        }
        finally
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        
        return result;
    }

    private static async Task<byte[]> GetReplayByteData(string replayUrl)
    {
        using var httpClient = new HttpClient();
        
        return await httpClient.GetByteArrayAsync(replayUrl);
    }
}