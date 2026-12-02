using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using YukuePlayer.Audio;
using YukuePlayer.Models;

namespace YukuePlayer.Services;

public class MusicPlayerService : IDisposable
{
    private readonly List<EqualizerBand> _eqBands;
    private EqualizerProvider? _eqProvider;
    private OffVocalProcessor? _offVocal;
    private AudioFileReader? _reader;
    private WaveOutEvent? _output;
    private ISampleProvider? _chain;

    private Song? _currentSong;
    private List<Song> _playlist = new();
    private int _currentIndex = -1;
    private RepeatMode _repeatMode = RepeatMode.NONE;
    private bool _isShuffled;
    private readonly Random _rng = new();
    private List<int> _shuffleOrder = new();
    private int _shuffleIndex = 0;
    private float _volume = 0.8f;

    public event Action<Song?>? SongChanged;
    public event Action<bool>? PlayStateChanged;
    public event Action<long, long>? PositionUpdated;

    public Song? CurrentSong => _currentSong;
    public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;
    public RepeatMode Repeat { get => _repeatMode; set { _repeatMode = value; } }
    public bool IsShuffled { get => _isShuffled; set { _isShuffled = value; BuildShuffleOrder(); } }
    public float Volume { get => _volume; set { _volume = Math.Clamp(value, 0f, 1f); if (_output != null) _output.Volume = _volume; } }
    public long CurrentPosition => _reader != null ? (long)_reader.CurrentTime.TotalMilliseconds : 0;
    public long Duration => _currentSong?.DurationMs ?? 0;
    public List<EqualizerBand> EqBands => _eqBands;

    public MusicPlayerService()
    {
        _eqBands = new List<EqualizerBand>
        {
            new() { Frequency = 25, Gain = 0 }, new() { Frequency = 40, Gain = 0 },
            new() { Frequency = 63, Gain = 0 }, new() { Frequency = 100, Gain = 0 },
            new() { Frequency = 160, Gain = 0 }, new() { Frequency = 250, Gain = 0 },
            new() { Frequency = 400, Gain = 0 }, new() { Frequency = 630, Gain = 0 },
            new() { Frequency = 1000, Gain = 0 }, new() { Frequency = 1600, Gain = 0 },
            new() { Frequency = 2500, Gain = 0 }, new() { Frequency = 4000, Gain = 0 },
            new() { Frequency = 6300, Gain = 0 }, new() { Frequency = 10000, Gain = 0 },
            new() { Frequency = 16000, Gain = 0 },
        };
    }

    public void SetPlaylist(List<Song> songs, int startIndex = 0)
    {
        _playlist = songs;
        _currentIndex = startIndex >= 0 && startIndex < songs.Count ? startIndex : 0;
        BuildShuffleOrder();
        PlaySong(_currentIndex);
    }

    public void PlaySong(int index)
    {
        if (index < 0 || index >= _playlist.Count) return;
        _currentIndex = index;
        _currentSong = _playlist[index];
        StopInternal();
        PlayInternal();
        SongChanged?.Invoke(_currentSong);
    }

    public void PlaySong(Song song)
    {
        var idx = _playlist.IndexOf(song);
        if (idx >= 0) PlaySong(idx);
    }

    public void PlayPause()
    {
        if (_output == null && _currentSong != null)
        {
            PlayInternal();
            return;
        }

        if (_output?.PlaybackState == PlaybackState.Playing)
        {
            _output?.Pause();
            PlayStateChanged?.Invoke(false);
        }
        else
        {
            _output?.Play();
            PlayStateChanged?.Invoke(true);
        }
    }

    public void Next()
    {
        if (_playlist.Count == 0) return;
        if (_isShuffled)
        {
            _shuffleIndex++;
            if (_shuffleIndex >= _shuffleOrder.Count)
            {
                if (_repeatMode == RepeatMode.ALL)
                {
                    BuildShuffleOrder();
                    _shuffleIndex = 0;
                }
                else return;
            }
            PlaySong(_shuffleOrder[_shuffleIndex]);
        }
        else
        {
            var next = _currentIndex + 1;
            if (next >= _playlist.Count)
            {
                if (_repeatMode == RepeatMode.ALL) next = 0;
                else return;
            }
            PlaySong(next);
        }
    }

    public void Previous()
    {
        if (_playlist.Count == 0) return;

        if (_reader != null && _reader.CurrentTime.TotalSeconds > 3)
        {
            Seek(0);
            return;
        }

        if (_isShuffled)
        {
            _shuffleIndex--;
            if (_shuffleIndex < 0) _shuffleIndex = 0;
            PlaySong(_shuffleOrder[_shuffleIndex]);
        }
        else
        {
            var prev = _currentIndex - 1;
            if (prev < 0)
            {
                if (_repeatMode == RepeatMode.ALL) prev = _playlist.Count - 1;
                else return;
            }
            PlaySong(prev);
        }
    }

    public void Seek(long positionMs)
    {
        if (_reader != null)
        {
            _reader.CurrentTime = TimeSpan.FromMilliseconds(positionMs);
        }
    }

    public void SetOffVocal(bool enabled)
    {
        if (_offVocal != null)
            _offVocal.Enabled = enabled;
    }

    public void SetEqBand(int index, float gain)
    {
        if (index >= 0 && index < _eqBands.Count)
        {
            _eqBands[index].Gain = gain;
            _eqProvider?.NotifyBandsChanged();
        }
    }

    private void PlayInternal()
    {
        if (_currentSong == null || !File.Exists(_currentSong.FilePath)) return;

        try
        {
            _reader = new AudioFileReader(_currentSong.FilePath);

            _chain = _reader;

            _offVocal = new OffVocalProcessor(_chain);
            _chain = _offVocal;

            _eqProvider = new EqualizerProvider(_chain, _eqBands);
            _eqProvider.NotifyBandsChanged();
            _chain = _eqProvider;

            _output = new WaveOutEvent();
            _output.Init(_chain);
            _output.Volume = _volume;
            _output.PlaybackStopped += OnPlaybackStopped;
            _output.Play();

            PlayStateChanged?.Invoke(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Playback error: {ex.Message}");
        }
    }

    private void StopInternal()
    {
        if (_output != null)
        {
            _output.PlaybackStopped -= OnPlaybackStopped;
            _output.Stop();
            _output.Dispose();
            _output = null;
        }
        _reader?.Dispose();
        _reader = null;
        _offVocal = null;
        _eqProvider = null;
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null) return;

        if (_output?.PlaybackState == PlaybackState.Stopped)
        {
            PlayStateChanged?.Invoke(false);
            if (_repeatMode == RepeatMode.ONE)
            {
                Seek(0);
                _output?.Play();
                PlayStateChanged?.Invoke(true);
            }
            else
            {
                Next();
            }
        }
    }

    private void BuildShuffleOrder()
    {
        _shuffleOrder = Enumerable.Range(0, _playlist.Count).OrderBy(_ => _rng.Next()).ToList();
        _shuffleIndex = 0;
    }

    public void Dispose()
    {
        StopInternal();
    }

    public void StartPositionTimer()
    {
        var timer = new System.Timers.Timer(250);
        timer.Elapsed += (_, _) =>
        {
            if (IsPlaying && _currentSong != null)
            {
                PositionUpdated?.Invoke(CurrentPosition, Duration);
            }
        };
        timer.AutoReset = true;
        timer.Start();
    }
}
