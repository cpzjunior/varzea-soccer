using System;

namespace VarzeaSoccer.Audio.Music;

/// <summary>
/// Turns a <see cref="Song"/> into audio samples ("rendering"), like a tiny synthesizer.
/// The result loops seamlessly: sound that rings past the end wraps around to the start.
/// </summary>
public static class SongRenderer
{
    /// <summary>
    /// Samples per second. Half of CD quality is plenty for soft chiptune and halves the memory.
    /// </summary>
    public const int SampleRate = 22050;

    /// <summary>Loudest sample of the final mix (leaves headroom so nothing ever distorts).</summary>
    public const float PeakLevel = 0.55f;

    /// <summary>Frequency above which the final mix is softened, to keep the sound mellow.</summary>
    private const float LowPassCutoffHz = 2500f;

    private const float ReleaseSeconds = 0.12f;

    /// <summary>Renders the song as samples between -1 and 1.</summary>
    /// <param name="song">The song.</param>
    public static float[] RenderSamples(Song song)
    {
        var total = (int)(song.DurationSeconds * SampleRate);
        var mix = new float[total];

        foreach (var note in song.Notes)
        {
            RenderNote(mix, note, song.SecondsPerBeat);
        }

        LowPass(mix);
        Normalize(mix);
        return mix;
    }

    /// <summary>Renders the song as 16-bit mono PCM, ready for MonoGame.</summary>
    /// <param name="song">The song.</param>
    public static byte[] RenderPcm16(Song song) => ToneGenerator.ToPcm16(RenderSamples(song));

    /// <summary>Adds one note to the mix, with the envelope and timbre of its instrument.</summary>
    private static void RenderNote(float[] mix, Note note, float secondsPerBeat)
    {
        var start = (int)(note.StartBeat * secondsPerBeat * SampleRate);
        var heldSeconds = note.LengthBeats * secondsPerBeat;
        var totalSeconds = heldSeconds + ReleaseSeconds;
        var count = (int)(totalSeconds * SampleRate);
        var phase = 0.0;

        // Seeded by the position of the note: the same song always renders the same samples.
        var noise = new Random(start);

        for (var i = 0; i < count; i++)
        {
            var time = (float)i / SampleRate;
            var value = note.Instrument switch
            {
                Instrument.Trumpet => Trumpet(note.Frequency, time, 0f, ref phase) * Envelope(time, heldSeconds, 0.025f, 0.75f) * 0.17f,
                Instrument.FlatTrumpet => Trumpet(note.Frequency, time, 0.045f, ref phase) * Envelope(time, heldSeconds, 0.04f, 0.85f) * 0.17f,
                Instrument.Cavaquinho => Triangle(note.Frequency, ref phase) * MathF.Exp(-time * 16f) * 0.075f,
                Instrument.Tuba => Tuba(note.Frequency, ref phase) * Envelope(time, heldSeconds, 0.02f, 0.6f) * 0.24f,
                Instrument.Surdo => Surdo(time, ref phase) * MathF.Min(1f, note.LengthBeats) * 0.32f,
                Instrument.Pandeiro => ((float)noise.NextDouble() * 2f - 1f) * MathF.Exp(-time * 45f) * note.LengthBeats * 0.7f,
                _ => 0f,
            };

            // Wrap around so notes ringing past the end are heard at the start of the next loop.
            mix[(start + i) % mix.Length] += value;
        }
    }

    /// <summary>
    /// A brassy wave: the first harmonics, each a little weaker. Every note starts low and slides
    /// up to the pitch, and a wide vibrato keeps it from ever being quite right.
    /// </summary>
    /// <param name="frequency">Written pitch.</param>
    /// <param name="time">Seconds since the note started.</param>
    /// <param name="flatness">Fraction of the pitch that is missing: the note sags as it goes on.</param>
    /// <param name="phase">Oscillator position.</param>
    private static float Trumpet(float frequency, float time, float flatness, ref double phase)
    {
        var slide = 1f - 0.05f * MathF.Exp(-time * 28f) - flatness * MathF.Min(1f, time * 2.2f);
        var vibrato = 1f + 0.007f * MathF.Min(1f, time * 3f) * MathF.Sin(2f * MathF.PI * 5.5f * time);
        phase += frequency * slide * vibrato / SampleRate;
        phase -= Math.Floor(phase);
        var angle = 2f * MathF.PI * (float)phase;
        return (MathF.Sin(angle) + 0.6f * MathF.Sin(2f * angle) + 0.42f * MathF.Sin(3f * angle) + 0.2f * MathF.Sin(4f * angle)) * 0.55f;
    }

    /// <summary>A fundamental with a little second harmonic, so small speakers can play it too.</summary>
    private static float Tuba(float frequency, ref double phase)
    {
        phase += frequency / SampleRate;
        phase -= Math.Floor(phase);
        var angle = 2f * MathF.PI * (float)phase;
        return (MathF.Sin(angle) + 0.45f * MathF.Sin(2f * angle)) * 0.75f;
    }

    /// <summary>A sine whose pitch drops from 110 Hz to 45 Hz: the skin of a large drum.</summary>
    private static float Surdo(float time, ref double phase)
    {
        const float duration = 0.3f;
        if (time > duration)
        {
            return 0f;
        }

        var frequency = 45f + 65f * (1f - time / duration);
        phase += frequency / SampleRate;
        return MathF.Sin(2f * MathF.PI * (float)phase) * (1f - time / duration);
    }

    /// <summary>Advances the oscillator and returns the next triangle sample.</summary>
    private static float Triangle(float frequency, ref double phase)
    {
        phase += frequency / SampleRate;
        phase -= Math.Floor(phase);
        return ToneGenerator.Oscillator(Waveform.Triangle, phase);
    }

    /// <summary>
    /// Volume shape of a note: quick rise (attack), settle to a sustain level, then fade out
    /// after the note is released. Smooth edges avoid clicks.
    /// </summary>
    private static float Envelope(float time, float heldSeconds, float attack, float sustain)
    {
        const float decay = 0.15f;

        float level;
        if (time < attack)
        {
            level = time / attack;
        }
        else if (time < attack + decay)
        {
            level = 1f - (1f - sustain) * ((time - attack) / decay);
        }
        else
        {
            level = sustain;
        }

        if (time > heldSeconds)
        {
            level *= MathF.Max(0f, 1f - (time - heldSeconds) / ReleaseSeconds);
        }

        return level;
    }

    /// <summary>One-pole low-pass filter: blends each sample with the previous output, removing harshness.</summary>
    private static void LowPass(float[] samples)
    {
        var rc = 1f / (2f * MathF.PI * LowPassCutoffHz);
        var dt = 1f / SampleRate;
        var alpha = dt / (rc + dt);
        var previous = 0f;

        for (var i = 0; i < samples.Length; i++)
        {
            previous += alpha * (samples[i] - previous);
            samples[i] = previous;
        }
    }

    /// <summary>Scales the mix so its loudest sample equals <see cref="PeakLevel"/>.</summary>
    private static void Normalize(float[] samples)
    {
        var peak = 0f;
        foreach (var sample in samples)
        {
            peak = MathF.Max(peak, MathF.Abs(sample));
        }

        if (peak <= 0f)
        {
            return;
        }

        var gain = PeakLevel / peak;
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] *= gain;
        }
    }
}
