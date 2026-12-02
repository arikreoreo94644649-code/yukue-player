using NAudio.Wave;

namespace YukuePlayer.Audio;

public class EqualizerProvider : ISampleProvider
{
    private readonly ISampleProvider _source;
    private readonly List<EqualizerBand> _bands;
    private bool _bandsChanged = true;
    private float[]? _workBuffer;

    public WaveFormat WaveFormat => _source.WaveFormat;

    public EqualizerProvider(ISampleProvider source, List<EqualizerBand> bands)
    {
        _source = source;
        _bands = bands;
    }

    public void NotifyBandsChanged()
    {
        _bandsChanged = true;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var samplesRead = _source.Read(buffer, offset, count);
        if (samplesRead <= 0) return samplesRead;

        if (_bandsChanged)
        {
            foreach (var band in _bands)
                band.UpdateFilter(WaveFormat.SampleRate);
            _bandsChanged = false;
        }

        if (_bands.Count == 0) return samplesRead;

        if (_workBuffer == null || _workBuffer.Length < samplesRead)
            _workBuffer = new float[samplesRead];

        Array.Copy(buffer, offset, _workBuffer, 0, samplesRead);

        for (int i = 0; i < samplesRead; i++)
        {
            double sample = _workBuffer[i];
            foreach (var band in _bands)
                sample = band.Process((float)sample);
            buffer[offset + i] = (float)Math.Clamp(sample, -1f, 1f);
        }

        return samplesRead;
    }
}
