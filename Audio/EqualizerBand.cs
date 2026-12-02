using NAudio.Dsp;

namespace YukuePlayer.Audio;

public class EqualizerBand
{
    public float Frequency { get; set; }
    public float Gain { get; set; }
    public float Bandwidth { get; set; } = 1f;

    private BiQuadFilter? _filter;
    private int _sampleRate;

    public void UpdateFilter(int sampleRate)
    {
        if (_sampleRate == sampleRate && _filter != null)
            return;

        _sampleRate = sampleRate;
        _filter = BiQuadFilter.PeakingEQ(sampleRate, Frequency, Bandwidth, Gain);
    }

    public float Process(float sample)
    {
        return _filter?.Transform(sample) ?? sample;
    }
}
