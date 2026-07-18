using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Arona.AppSettings;
using Microsoft.Extensions.Options;
using NetCord.Rest;
using NetCord;

namespace Arona.Services;

public class MinimapRenderService : IDisposable
{
    private static readonly string BinaryName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) 
        ? "minimap_renderer.exe" 
        : "minimap_renderer";
    private static readonly string ResourcesPath = Path.Combine(AppContext.BaseDirectory, "resources");
    private static readonly string BinaryPath = Path.Combine(AppContext.BaseDirectory, "resources", BinaryName);
    private static readonly string ReplaysPath = Path.Combine(AppContext.BaseDirectory, "replays");
    
    private const string PlayerNamePattern = @"player=(?<name>\S+)";
    private const string TotalFramesPattern = @"total=(?<total>\d+)";
    private const string CurrentFramesPattern = @"frame=(?<frame>\d+)";

    private readonly HttpClient _httpClient;
    private readonly string _replayDataPath;
    
    public event EventHandler<StatusEventArgs>? StatusUpdated;
    
    public bool IsActive { get; }

    private string? _tempReplayFile;
    private string? _outputFile;
    
    private Status RenderStatus { get; set; } = Status.Preparing;
    private string? Player { get; set; }
    private string Description { get; set; } = string.Empty;
    private int? TotalFrames { get; set; }
    private int? CurrentFrames { get; set; }
    private FileStream? FileStream { get; set; }

    public MinimapRenderService(HttpClient httpClient, IOptions<MinimapRendererSettings> appSettings)
    {
        _httpClient = httpClient;
        _replayDataPath = appSettings.Value.ReplayDataPath ?? ResourcesPath;
        
        if (!File.Exists(BinaryPath))
        {
            Console.WriteLine("[WARNING]: 'minimap_renderer' executable not found. Commands requiring it will not work.");
            return;
        }

        Directory.CreateDirectory(ReplaysPath);
        
        IsActive = true;
    }

    public async Task Render(Attachment file, string optionalParams)
    {
        var fileName = file.FileName.Split('.').First();
        _outputFile =  Path.Combine(ReplaysPath, fileName + ".mp4");

        _tempReplayFile = Path.Combine(ReplaysPath, $"{fileName}.wowsreplay");
        await File.WriteAllBytesAsync(_tempReplayFile, await _httpClient.GetByteArrayAsync(file.Url));

        // Rendering section
        var psi = new ProcessStartInfo
        {
            FileName = BinaryPath,
            Arguments = $"--cpu --recreate-game-params --no-progress --extracted-dir {_replayDataPath} {optionalParams} --output {_outputFile} {_tempReplayFile}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        using var process = new Process();
        process.StartInfo = psi;
        
        process.ErrorDataReceived += (_, e) =>
        {
            Console.WriteLine($"[RENDERER LOG]: {e.Data}");
                
            if (string.IsNullOrEmpty(e.Data))
            {
                return;
            }

            if (e.Data.Contains("No extracted data matches replay build"))
            {
                RenderStatus = Status.Failed;
                TotalFrames = null;
                CurrentFrames = null;
                FileStream = null;
                Description = "Unsupported version";
                
                StatusUpdated?.Invoke(this, new StatusEventArgs
                {
                    Fields = GetFields(),
                    Color = EmbedCreator.GetColor(EmbedCreator.StatusColor.Red),
                    Description = Description
                });
                
                return;
            }
                
            // Filter the string data to get rid of any ANSI escape sequences
            var filteredString = Regex.Replace(e.Data, @"\x1B\[[0-9;]*[a-zA-Z]", string.Empty);
            
            var playerMatch = Regex.Match(filteredString, PlayerNamePattern);
            if (playerMatch.Success)
            {
                var playerName = playerMatch.Groups["name"].Value;
                Player = playerName;
            }
            
            if (RenderStatus == Status.Preparing && filteredString.Contains("Rendering"))
            {
                RenderStatus = Status.Encoding;
            }
            else if (RenderStatus == Status.Encoding && filteredString.Contains("stage=Encoding"))
            {
                var match = Regex.Match(filteredString, TotalFramesPattern);
                var totalFrames = match.Groups["total"].Value;
                TotalFrames = int.Parse(totalFrames);
                
                match = Regex.Match(filteredString, CurrentFramesPattern);
                var currentFramesCount = int.Parse(match.Groups["frame"].Value);
                CurrentFrames = currentFramesCount;
            }
            else if (RenderStatus != Status.Muxing && filteredString.Contains("stage=Muxing"))
            {
                CurrentFrames = TotalFrames;
                RenderStatus = Status.Muxing;
            }
            else if (RenderStatus != Status.Completed && filteredString.Contains("INFO Done"))
            {
                RenderStatus = Status.Completed;
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        while (!process.HasExited)
        {
            StatusUpdated?.Invoke(this, new StatusEventArgs
            {
                Fields = GetFields(),
                Color = EmbedCreator.GetColor(EmbedCreator.StatusColor.Yellow),
            });
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        if (RenderStatus == Status.Failed)
        {
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(1));

        TotalFrames = null;
        CurrentFrames = null;
        
        if (!File.Exists(_outputFile))
        {
            RenderStatus = Status.Failed;
            Description = "Internal Error";
        }
        else
        {
            var outFile = new FileStream(_outputFile, FileMode.Open);
            if (outFile.Length > 25 * 1024 * 1024)
            {
                RenderStatus = Status.Failed;
                Description = "Replay size is too large >_>";
            }
            else
            {
                RenderStatus = Status.Completed;
                FileStream = outFile;
            }
        }
        
        StatusUpdated?.Invoke(this, new StatusEventArgs
        {
            Fields = GetFields(),
            Color = EmbedCreator.GetColor(RenderStatus == Status.Completed ? EmbedCreator.StatusColor.Green : EmbedCreator.StatusColor.Red),
            Description = Description,
            FileStream = FileStream,
        });
    }
    
    public void Dispose()
    {
        try
        {
            if (File.Exists(_tempReplayFile))
            {
                File.Delete(_tempReplayFile);
            }

            if (File.Exists(_outputFile))
            {
                File.Delete(_outputFile);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
        
        GC.SuppressFinalize(this);
    }

    private List<EmbedFieldProperties> GetFields()
    {
        List<EmbedFieldProperties> list = [
            new EmbedFieldProperties().WithName("Status").WithValue(RenderStatus.ToString()).WithInline()
        ];
        
        if (!string.IsNullOrEmpty(Player))
        {
            list.Add(new EmbedFieldProperties().WithName("Player").WithValue(Player).WithInline());
        }

        if (TotalFrames is not null && CurrentFrames is not null)
        {
            list.Add(new EmbedFieldProperties().WithName("Progress").WithValue($"{CurrentFrames} / {TotalFrames}"));
        }
        
        return list;
    }

    public class StatusEventArgs : EventArgs
    {
        public required List<EmbedFieldProperties> Fields { get; init; }
        public required Color Color { get; init; }
        public string Description { get; set; } = string.Empty;
        public FileStream? FileStream { get; set; }
    }

    public enum Status
    {
        Preparing,
        Encoding,
        Muxing,
        Completed,
        Failed
    }
}