using NAudio.Wave;
using System;

namespace YukuePlayer.Audio;

public class OffVocalProcessor : ISampleProvider
{
    private readonly ISampleProvider _source;
    private bool _enabled;
    private const double MidAttenuation = 0.12;
    private const double MakeupGain = 1.8;

    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public OffVocalProcessor(ISampleProvider source)
    {
        _source = source;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var samplesRead = _source.Read(buffer, offset, count);

        if (!_enabled || _source.WaveFormat.Channels < 2)
            return samplesRead;

        var sampleCount = samplesRead / 2;
        for (int i = 0; i < sampleCount; i++)
        {
            var idx = offset + i * 2;
            var left = buffer[idx];
            var right = buffer[idx + 1];

            var mid = (left + right) / 2f;
            var side = (left - right) / 2f;

            var attenuatedMid = (float)(mid * MidAttenuation);
            var newL = (float)((attenuatedMid + side) * MakeupGain);
            var newR = (float)((attenuatedMid - side) * MakeupGain);

            buffer[idx] = Math.Clamp(newL, -1f, 1f);
            buffer[idx + 1] = Math.Clamp(newR, -1f, 1f);
        }

        return samplesRead;
    }
}
