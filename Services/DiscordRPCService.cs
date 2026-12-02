using DiscordRPC;
using DiscordRPC.Logging;

namespace YukuePlayer.Services;

public class DiscordRPCService : IDisposable
{
    private DiscordRpcClient? _client;
    private bool _enabled;
    private string _currentTitle = "";
    private string _currentArtist = "";
    private bool _isPlaying;
    private const string AppId = "1339130195758026752";

    public bool IsConnected => _client?.IsInitialized ?? false;
    public string? LastError { get; private set; }
    public event Action<string>? OnError;

    public void SetEnabled(bool enabled)
    {
        if (_enabled == enabled) return;
        _enabled = enabled;

        if (enabled)
            Initialize();
        else
            Deinitialize();
    }

    public void Update(string title, string artist, bool playing)
    {
        _currentTitle = title;
        _currentArtist = artist;
        _isPlaying = playing;

        if (!_enabled || _client == null || !_client.IsInitialized) return;
        UpdatePresence();
    }

    private void Initialize()
    {
        try
        {
            _client = new DiscordRpcClient(AppId)
            {
                Logger = new ConsoleLogger { Level = LogLevel.Warning }
            };

            _client.OnError += (_, args) =>
            {
                LastError = args.Message;
                OnError?.Invoke(args.Message);
            };

            _client.OnConnectionEstablished += (_, _) => { LastError = null; };

            _client.OnConnectionFailed += (_, args) =>
            {
                LastError = $"Connection failed on pipe {args.FailedPipe}";
                OnError?.Invoke(LastError);
            };

            _client.Initialize();
            UpdatePresence();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            OnError?.Invoke(ex.Message);
        }
    }

    private void Deinitialize()
    {
        _client?.ClearPresence();
        _client?.Deinitialize();
        _client?.Dispose();
        _client = null;
    }

    private void UpdatePresence()
    {
        if (_client == null || !_client.IsInitialized) return;

        if (_isPlaying && !string.IsNullOrEmpty(_currentTitle))
        {
            _client.SetPresence(new RichPresence
            {
                Details = _currentTitle,
                State = string.IsNullOrEmpty(_currentArtist) ? "ユクエの音楽プレーヤー" : _currentArtist,
                Assets = new Assets
                {
                    LargeImageKey = "music",
                    LargeImageText = "YukuePlayer"
                }
            });
        }
        else
        {
            _client.ClearPresence();
        }
    }

    public void Dispose()
    {
        Deinitialize();
    }
}
