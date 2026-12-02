using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using YukuePlayer.Audio;
using YukuePlayer.Models;
using YukuePlayer.Services;
using YukuePlayer.Converters;

namespace YukuePlayer;

public partial class MainWindow : Window
{
    private readonly MusicPlayerService _player = new();
    private readonly DownloadService _downloader = new();
    private readonly DiscordRPCService _discord = new();
    private readonly SettingsService _settings;
    private List<Song> _allSongs = new();
    private List<Album> _albums = new();
    private List<Playlist> _playlists = new();
    private Playlist? _selectedPlaylist;
    private readonly List<EqBandViewModel> _eqBandModels = new();
    private bool _isSeeking;
    private string _currentMusicFolder = "";
    private CancellationTokenSource? _sleepCts;

    public MainWindow()
    {
        try
        {
            InitializeComponent();
            _settings = SettingsService.Load();
            LoadSettings();
            SetupPlayer();
            SetupDownloader();
            ScanMusic();
            _player.StartPositionTimer();
            LoadPlaylists();
            LoadEqBands();
        }
        catch (Exception ex)
        {
            File.WriteAllText("crash.log", $"MainWindow: {ex}\n{ex.StackTrace}");
            throw;
        }
    }

    private void SetupPlayer()
    {
        _player.SongChanged += song =>
        {
            Dispatcher.Invoke(() => UpdateNowPlaying(song));
        };
        _player.PlayStateChanged += playing =>
        {
            Dispatcher.Invoke(() => UpdatePlayButton(playing));
        };
        _player.PositionUpdated += (pos, dur) =>
        {
            Dispatcher.Invoke(() => UpdatePosition(pos, dur));
        };
    }

    private void SetupDownloader()
    {
        _downloader.ProgressChanged += progress =>
        {
            Dispatcher.Invoke(() => DownloadProgress.Value = progress);
        };
        _downloader.StatusChanged += status =>
        {
            Dispatcher.Invoke(() => DownloadStatusText.Text = status);
        };
    }

    private void LoadSettings()
    {
        AlbumArtSizeSlider.Value = _settings.AlbumArtSize;
        AlbumArtSizeText.Text = $"{_settings.AlbumArtSize}dp";
        FontSizeSlider.Value = _settings.FontSize;
        FontSizeText.Text = $"{_settings.FontSize:F0}px";
        ButtonScaleSlider.Value = _settings.ButtonScale * 100;
        ButtonScaleText.Text = $"{_settings.ButtonScale * 100:F0}%";
        SleepTimerSlider.Value = _settings.SleepTimerMinutes;
        UpdateSleepTimerText();
        _currentMusicFolder = _settings.MusicFolder ?? "";
        if (!string.IsNullOrEmpty(_currentMusicFolder))
            MusicFolderText.Text = Path.GetFileName(_currentMusicFolder);
        DiscordEnabledCheck.IsChecked = _settings.DiscordEnabled;
    }

    private void LoadEqBands()
    {
        var labels = new[] {
            "25Hz","40Hz","63Hz","100Hz","160Hz","250Hz","400Hz","630Hz",
            "1kHz","1.6kHz","2.5kHz","4kHz","6.3kHz","10kHz","16kHz"
        };
        for (int i = 0; i < 15; i++)
        {
            var gain = _settings.EqBands.ContainsKey(i) ? _settings.EqBands[i] : 0f;
            _eqBandModels.Add(new EqBandViewModel
            {
                Index = i,
                Label = labels[i],
                Gain = gain,
                GainText = $"{gain:F0}dB"
            });
            _player.SetEqBand(i, gain);
        }
        EqBandsPanel.ItemsSource = _eqBandModels;
    }

    private void ScanMusic()
    {
        if (!string.IsNullOrEmpty(_currentMusicFolder))
            _allSongs = MetadataService.ScanFolder(_currentMusicFolder);
        else
            _allSongs = MetadataService.ScanDefaultFolders();

        _allSongs.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        SongsListBox.ItemsSource = _allSongs;
        SongCountText.Text = $"{_allSongs.Count} SONGS";

        BuildAlbums();
    }

    private void BuildAlbums()
    {
        _albums = _allSongs
            .GroupBy(s => (s.Album, s.Artist))
            .Select(g => new Album
            {
                Name = g.Key.Album,
                Artist = g.Key.Artist,
                Songs = g.ToList()
            })
            .OrderBy(a => a.Name)
            .ToList();
        AlbumsListBox.ItemsSource = _albums;
    }

    private void LoadPlaylists()
    {
        _playlists = PlaylistService.Load();
        PlaylistListBox.ItemsSource = _playlists;
    }

    private void SavePlaylists()
    {
        PlaylistService.Save(_playlists);
    }

    // --- Playback Controls ---

    private void PlayPause_Click(object sender, MouseButtonEventArgs e)
    {
        _player.PlayPause();
    }

    private void Next_Click(object sender, MouseButtonEventArgs e)
    {
        _player.Next();
    }

    private void Previous_Click(object sender, MouseButtonEventArgs e)
    {
        _player.Previous();
    }

    private void Shuffle_Click(object sender, MouseButtonEventArgs e)
    {
        _player.IsShuffled = !_player.IsShuffled;
        ShuffleIcon.Opacity = _player.IsShuffled ? 1.0 : 0.5;
    }

    private void Repeat_Click(object sender, MouseButtonEventArgs e)
    {
        _player.Repeat = _player.Repeat switch
        {
            RepeatMode.NONE => RepeatMode.ALL,
            RepeatMode.ALL => RepeatMode.ONE,
            RepeatMode.ONE => RepeatMode.NONE,
            _ => RepeatMode.NONE
        };

        var (icon, opacity, color) = _player.Repeat switch
        {
            RepeatMode.NONE => ("🔁", 0.5, TextMutedBrush),
            RepeatMode.ALL => ("🔁", 1.0, HoloBlueBrush),
            RepeatMode.ONE => ("🔂", 1.0, HoloBlueBrush),
            _ => ("🔁", 0.5, TextMutedBrush)
        };

        RepeatIcon.Text = icon;
        RepeatIcon.Foreground = color;
        RepeatIcon.Opacity = opacity;
        MiniRepeatIcon.Text = icon;
    }

    private void Volume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _player.Volume = (float)(VolumeSlider.Value / 100.0);
        VolumeText.Text = $"{VolumeSlider.Value:F0}%";
    }

    // --- Seek ---

    private void SeekSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isSeeking && _player.CurrentSong != null)
        {
            _player.Seek((long)(e.NewValue * _player.Duration));
        }
    }

    private void SeekSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        _isSeeking = true;
    }

    private void SeekSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        _isSeeking = false;
        if (_player.CurrentSong != null)
        {
            _player.Seek((long)(SeekSlider.Value * _player.Duration));
        }
    }

    private void MiniSeek_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_isSeeking && _player.CurrentSong != null)
            _player.Seek((long)(e.NewValue * _player.Duration));
    }

    private void MiniSeek_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        _isSeeking = true;
    }

    private void MiniSeek_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        _isSeeking = false;
        if (_player.CurrentSong != null)
            _player.Seek((long)(MiniSeekSlider.Value * _player.Duration));
    }

    // --- Now Playing UI Updates ---

    private void UpdateNowPlaying(Song? song)
    {
        if (song == null) return;

        NowPlayingTitle.Text = song.Title.ToUpper();
        NowPlayingArtist.Text = song.Artist.ToUpper();
        NowPlayingAlbum.Text = song.Album.ToUpper();

        MiniTitle.Text = song.Title.ToUpper();
        MiniArtist.Text = song.Artist.ToUpper();

        var art = AlbumArtCache.GetOrLoad(song.FilePath);
        NowPlayingArt.Source = art;
        MiniArt.Source = art;
    }

    private void UpdatePlayButton(bool playing)
    {
        var icon = playing ? "⏸" : "▶";
        PlayPauseIcon.Text = icon;
        MiniPlayIcon.Text = icon;
    }

    private void UpdatePosition(long positionMs, long durationMs)
    {
        if (durationMs <= 0) return;

        CurrentTimeText.Text = Song.FormatTime(positionMs);
        DurationText.Text = Song.FormatTime(durationMs);
        MiniCurrentTime.Text = Song.FormatTime(positionMs);

        if (!_isSeeking)
        {
            var progress = (double)positionMs / durationMs;
            SeekSlider.Value = progress;
            MiniSeekSlider.Value = progress;
        }
    }

    // --- Songs List ---

    private void RefreshSongs_Click(object sender, RoutedEventArgs e)
    {
        ScanMusic();
    }

    private void SongsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SongsListBox.SelectedItem is Song song)
        {
            _player.SetPlaylist(_allSongs, _allSongs.IndexOf(song));
        }
    }

    // --- Albums ---

    private void AlbumsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AlbumsListBox.SelectedItem is Album album && album.Songs.Count > 0)
        {
            _player.SetPlaylist(album.Songs, 0);
        }
    }

    // --- Playlists ---

    private void NewPlaylist_Click(object sender, RoutedEventArgs e)
    {
        var name = Microsoft.VisualBasic.Interaction.InputBox("Playlist name:", "New Playlist", "New Playlist");
        if (string.IsNullOrWhiteSpace(name)) return;

        _playlists.Add(new Playlist { Name = name });
        SavePlaylists();
        PlaylistListBox.Items.Refresh();
    }

    private void SavePlaylist_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPlaylist == null)
        {
            var name = Microsoft.VisualBasic.Interaction.InputBox("Playlist name:", "Save Current Queue", "My Playlist");
            if (string.IsNullOrWhiteSpace(name)) return;
            _selectedPlaylist = new Playlist { Name = name };
            _playlists.Add(_selectedPlaylist);
        }

        _selectedPlaylist.SongPaths = _allSongs.Select(s => s.FilePath).ToList();
        SavePlaylists();
        PlaylistListBox.Items.Refresh();
    }

    private void PlaylistList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlaylistListBox.SelectedItem is Playlist playlist)
        {
            _selectedPlaylist = playlist;
            PlaylistNameText.Text = $"// {playlist.Name} ({playlist.SongPaths.Count} SONGS)";

            var songs = new List<Song>();
            foreach (var path in playlist.SongPaths)
            {
                var song = _allSongs.FirstOrDefault(s => s.FilePath == path);
                if (song != null) songs.Add(song);
            }
            PlaylistSongsList.ItemsSource = songs;
        }
    }

    private void PlaylistSongs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlaylistSongsList.SelectedItem is Song song)
        {
            var songs = (List<Song>)PlaylistSongsList.ItemsSource;
            var idx = songs.IndexOf(song);
            if (idx >= 0)
                _player.SetPlaylist(songs, idx);
        }
    }

    // --- Settings: Folder ---

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        var fbDialog = new System.Windows.Forms.FolderBrowserDialog();
        fbDialog.Description = "Select music folder";
        fbDialog.ShowNewFolderButton = false;

        if (fbDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            _currentMusicFolder = fbDialog.SelectedPath;
            MusicFolderText.Text = Path.GetFileName(_currentMusicFolder);
            _settings.MusicFolder = _currentMusicFolder;
            _settings.Save();
            ScanMusic();
        }
    }

    private void ResetFolder_Click(object sender, RoutedEventArgs e)
    {
        _currentMusicFolder = "";
        MusicFolderText.Text = "DEFAULT (ALL MUSIC)";
        _settings.MusicFolder = null;
        _settings.Save();
        ScanMusic();
    }

    // --- Settings: Sleep Timer ---

    private void SleepTimer_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settings == null) return;
        _settings.SleepTimerMinutes = (int)SleepTimerSlider.Value;
        _settings.Save();
        UpdateSleepTimerText();
        SetupSleepTimer();
    }

    private void UpdateSleepTimerText()
    {
        var min = (int)SleepTimerSlider.Value;
        SleepTimerText.Text = min == 0 ? "OFF" : $"{min}MIN";
    }

    private void SetupSleepTimer()
    {
        _sleepCts?.Cancel();
        var min = (int)SleepTimerSlider.Value;
        if (min <= 0) return;

        _sleepCts = new CancellationTokenSource();
        var token = _sleepCts.Token;
        Task.Delay(TimeSpan.FromMinutes(min), token).ContinueWith(_ =>
        {
            Dispatcher.Invoke(() =>
            {
                _player.PlayPause();
                if (_player.IsPlaying) _player.PlayPause();
            });
        }, token);
    }

    // --- Settings: UI ---

    private void AlbumArtSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settings == null) return;
        var size = (int)AlbumArtSizeSlider.Value;
        AlbumArtSizeText.Text = $"{size}dp";
        _settings.AlbumArtSize = size;
        _settings.Save();
    }

    private void FontSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settings == null) return;
        var size = (float)FontSizeSlider.Value;
        FontSizeText.Text = $"{size:F0}px";
        _settings.FontSize = size;
        _settings.Save();
    }

    private void ButtonScale_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settings == null) return;
        var scale = (float)(ButtonScaleSlider.Value / 100.0);
        ButtonScaleText.Text = $"{ButtonScaleSlider.Value:F0}%";
        _settings.ButtonScale = scale;
        _settings.Save();
    }

    // --- Equalizer ---

    private void EqBand_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (sender is Slider slider && slider.DataContext is EqBandViewModel model)
        {
            model.Gain = (float)slider.Value;
            model.GainText = $"{model.Gain:F0}dB";
            _player.SetEqBand(model.Index, model.Gain);
            _settings.EqBands[model.Index] = model.Gain;
            _settings.Save();
        }
    }

    // --- Discord RPC ---

    private void DiscordEnabled_Changed(object sender, RoutedEventArgs e)
    {
        var enabled = DiscordEnabledCheck.IsChecked == true;
        _settings.DiscordEnabled = enabled;
        _settings.Save();
        _discord.SetEnabled(enabled);
        DiscordStatusText.Text = enabled ? "ON" : "OFF";
    }

    // --- Off-Vocal ---

    private void OffVocal_Changed(object sender, RoutedEventArgs e)
    {
        _player.SetOffVocal(OffVocalCheck.IsChecked == true);
    }

    // --- Download ---

    private async void Download_Click(object sender, RoutedEventArgs e)
    {
        var url = DownloadUrlBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            DownloadStatusText.Text = "EMPTY URL";
            return;
        }

        DownloadProgress.Value = 0;
        DownloadStatusText.Text = "DOWNLOADING...";

        var result = await _downloader.DownloadAsync(url);
        DownloadStatusText.Text = result.Success ? "COMPLETED" : $"ERROR: {result.Error}";

        if (result.Success)
        {
            ScanMusic();
        }
    }

    // --- Window Events ---

    protected override void OnClosed(EventArgs e)
    {
        _player.Dispose();
        _discord.Dispose();
        _sleepCts?.Cancel();
        base.OnClosed(e);
    }

    // --- Brush Properties for XAML ---

    public System.Windows.Media.Brush HoloBlueBrush => (System.Windows.Media.Brush)FindResource("HoloBlueBrush");
    public System.Windows.Media.Brush HoloGreenBrush => (System.Windows.Media.Brush)FindResource("HoloGreenBrush");
    public System.Windows.Media.Brush HoloPurpleBrush => (System.Windows.Media.Brush)FindResource("HoloPurpleBrush");
    public System.Windows.Media.Brush TextMutedBrush => (System.Windows.Media.Brush)FindResource("TextMutedBrush");
}

public class EqBandViewModel
{
    public int Index { get; set; }
    public string Label { get; set; } = "";
    public float Gain { get; set; }
    public string GainText { get; set; } = "0dB";
}
