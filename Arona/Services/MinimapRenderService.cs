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

    private string? _tempReplayFile;
    private string? _outputFile;
    
    private Encoder _encoder;
    private Status _renderStatus = Status.Preparing;
    private string? _player;
    private string _description = string.Empty;
    private int? _totalFrames;
    private int? _currentFrames;
    private FileStream? _fileStream;
    
    public event EventHandler<StatusEventArgs>? StatusUpdated;
    
    public bool IsActive { get; }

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

    public async Task Render(Attachment file, Encoder encoder, string optionalParams)
    {
        var fileName = file.FileName.Split('.').First();
        _outputFile =  Path.Combine(ReplaysPath, fileName + ".mp4");

        _tempReplayFile = Path.Combine(ReplaysPath, $"{fileName}.wowsreplay");
        await File.WriteAllBytesAsync(_tempReplayFile, await _httpClient.GetByteArrayAsync(file.Url));
        
        _encoder = encoder;

        // Rendering section
        var psi = new ProcessStartInfo
        {
            FileName = BinaryPath,
            Arguments = $"--cpu " +
                        $"--recreate-game-params " +
                        $"--no-progress " +
                        $"--codec {_encoder.ToString().ToLower()} " +
                        $"--extracted-dir {_replayDataPath} {optionalParams} " +
                        $"--output {_outputFile} {_tempReplayFile} ",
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
                _renderStatus = Status.Failed;
                _totalFrames = null;
                _currentFrames = null;
                _fileStream = null;
                _description = "Unsupported version";
                
                StatusUpdated?.Invoke(this, new StatusEventArgs
                {
                    Fields = GetFields(),
                    Color = EmbedCreator.GetColor(EmbedCreator.StatusColor.Red),
                    Description = _description
                });
                
                return;
            }
                
            // Filter the string data to get rid of any ANSI escape sequences
            var filteredString = Regex.Replace(e.Data, @"\x1B\[[0-9;]*[a-zA-Z]", string.Empty);
            
            var playerMatch = Regex.Match(filteredString, PlayerNamePattern);
            if (playerMatch.Success)
            {
                var playerName = playerMatch.Groups["name"].Value;
                _player = playerName;
            }
            
            if (_renderStatus == Status.Preparing && filteredString.Contains("Rendering"))
            {
                _renderStatus = Status.Encoding;
            }
            else if (_renderStatus == Status.Encoding && filteredString.Contains("stage=Encoding"))
            {
                var match = Regex.Match(filteredString, TotalFramesPattern);
                var totalFrames = match.Groups["total"].Value;
                _totalFrames = int.Parse(totalFrames);
                
                match = Regex.Match(filteredString, CurrentFramesPattern);
                var currentFramesCount = int.Parse(match.Groups["frame"].Value);
                _currentFrames = currentFramesCount;
            }
            else if (_renderStatus != Status.Muxing && filteredString.Contains("stage=Muxing"))
            {
                _currentFrames = _totalFrames;
                _renderStatus = Status.Muxing;
            }
            else if (_renderStatus != Status.Completed && filteredString.Contains("INFO Done"))
            {
                _renderStatus = Status.Completed;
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

        if (_renderStatus == Status.Failed)
        {
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(1));

        _totalFrames = null;
        _currentFrames = null;
        
        if (!File.Exists(_outputFile))
        {
            _renderStatus = Status.Failed;
            _description = "Internal Error";
        }
        else
        {
            var outFile = new FileStream(_outputFile, FileMode.Open);
            if (outFile.Length > 25 * 1024 * 1024)
            {
                _renderStatus = Status.Failed;
                _description = "Replay size is too large >_>";
            }
            else
            {
                _renderStatus = Status.Completed;
                _fileStream = outFile;
            }
        }
        
        StatusUpdated?.Invoke(this, new StatusEventArgs
        {
            Fields = GetFields(),
            Color = EmbedCreator.GetColor(_renderStatus == Status.Completed ? EmbedCreator.StatusColor.Green : EmbedCreator.StatusColor.Red),
            Description = _description,
            FileStream = _fileStream,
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
            new EmbedFieldProperties().WithName("Status").WithValue(_renderStatus.ToString()).WithInline(),
            new EmbedFieldProperties().WithName("Encoder").WithValue(_encoder.ToString()).WithInline()
        ];

        if (_totalFrames is not null && _currentFrames is not null)
        {
            list.Add(new EmbedFieldProperties().WithName("Progress").WithValue($"{_currentFrames} / {_totalFrames}").WithInline());
        }
        
        if (!string.IsNullOrEmpty(_player))
        {
            list.Add(new EmbedFieldProperties().WithName("Player").WithValue(_player));
        }
        
        return list;
    }

    public class StatusEventArgs : EventArgs
    {
        public required List<EmbedFieldProperties> Fields { get; init; }
        public required Color Color { get; init; }
        public string Description { get; init; } = string.Empty;
        public FileStream? FileStream { get; init; }
    }

    public enum Encoder
    {
        // ReSharper disable InconsistentNaming
        AV1,
        H264
    }
    
    private enum Status
    {
        Preparing,
        Encoding,
        Muxing,
        Completed,
        Failed
    }
}