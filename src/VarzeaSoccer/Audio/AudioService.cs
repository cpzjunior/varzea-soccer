using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Audio;
using VarzeaSoccer.Settings;

namespace VarzeaSoccer.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>A gentle kick.</summary>
    Pass,

    /// <summary>A hard kick.</summary>
    Shot,

    /// <summary>The ball hits the fence.</summary>
    Bounce,

    /// <summary>The goalkeeper stops the ball.</summary>
    Save,

    /// <summary>Somebody goes flying: a cartoon slide whistle.</summary>
    Fall,

    /// <summary>The referee, wherever he is.</summary>
    Whistle,

    /// <summary>A goal.</summary>
    Goal,

    /// <summary>The cow dribble.</summary>
    CowDribble,

    /// <summary>A cow with an opinion.</summary>
    Moo,

    /// <summary>The dog.</summary>
    Bark,

    /// <summary>Something flies by.</summary>
    Whoosh,

    /// <summary>The phone of the goalkeeper.</summary>
    Phone,

    /// <summary>The bell of the ice cream cart.</summary>
    Bell,

    /// <summary>A watermelon meets a boot.</summary>
    Splat,

    /// <summary>A ball that will never bounce again.</summary>
    Pop,

    /// <summary>Something big is coming.</summary>
    Warning,

    /// <summary>An ambulance in a hurry.</summary>
    Siren,

    /// <summary>A siren and an engine giving up together.</summary>
    Breakdown,

    /// <summary>A laser finds a face.</summary>
    Laser,

    /// <summary>A hen, offended.</summary>
    Cluck,

    /// <summary>Bees, or a drone: from far away it is the same problem.</summary>
    Buzz,

    /// <summary>A cat, late for something.</summary>
    Meow,

    /// <summary>A rocket goes up.</summary>
    Rocket,

    /// <summary>A firework or a firecracker.</summary>
    Bang,

    /// <summary>The fans who scored.</summary>
    Cheer,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.Pass, ToneGenerator.Generate(420f, 300f, 0.05f, Waveform.Triangle, 0.5f));
            Add(SoundCue.Shot, ToneGenerator.Generate(300f, 90f, 0.12f, Waveform.Square, 0.3f));
            Add(SoundCue.Bounce, ToneGenerator.Generate(520f, 430f, 0.05f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Save, ToneGenerator.Generate(200f, 320f, 0.09f, Waveform.Triangle, 0.6f));
            Add(SoundCue.Fall, ToneGenerator.Generate(1100f, 240f, 0.38f, Waveform.Triangle, 0.38f));
            Add(SoundCue.Whistle, ToneGenerator.Generate(2100f, 2250f, 0.42f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Goal, ToneGenerator.Generate(392f, 1175f, 0.7f, Waveform.Square, 0.24f));
            Add(SoundCue.CowDribble, ToneGenerator.Generate(523f, 1568f, 0.5f, Waveform.Square, 0.2f));
            Add(SoundCue.Moo, ToneGenerator.Generate(170f, 105f, 0.75f, Waveform.Square, 0.24f));
            Add(SoundCue.Bark, ToneGenerator.Generate(520f, 250f, 0.09f, Waveform.Square, 0.26f));
            Add(SoundCue.Whoosh, ToneGenerator.Generate(260f, 900f, 0.22f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Phone, ToneGenerator.Generate(1480f, 1480f, 0.28f, Waveform.Square, 0.13f));
            Add(SoundCue.Bell, ToneGenerator.Generate(1760f, 1720f, 0.5f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Splat, ToneGenerator.GenerateNoise(0.55f, 480f, 0.01f, 0.5f));
            Add(SoundCue.Pop, ToneGenerator.Generate(900f, 60f, 0.11f, Waveform.Square, 0.4f));
            Add(SoundCue.Warning, ToneGenerator.Generate(150f, 120f, 0.8f, Waveform.Square, 0.2f));
            Add(SoundCue.Siren, Join(
                ToneGenerator.Generate(740f, 740f, 0.26f, Waveform.Square, 0.17f), ToneGenerator.Generate(560f, 560f, 0.26f, Waveform.Square, 0.17f),
                ToneGenerator.Generate(740f, 740f, 0.26f, Waveform.Square, 0.17f), ToneGenerator.Generate(560f, 560f, 0.26f, Waveform.Square, 0.17f)));
            Add(SoundCue.Breakdown, Join(
                ToneGenerator.Generate(700f, 90f, 0.9f, Waveform.Square, 0.17f),
                ToneGenerator.GenerateNoise(0.14f, 500f, 0.004f, 0.5f), ToneGenerator.Generate(95f, 60f, 0.12f, Waveform.Square, 0.24f),
                ToneGenerator.GenerateNoise(0.14f, 420f, 0.004f, 0.5f), ToneGenerator.Generate(80f, 45f, 0.2f, Waveform.Square, 0.24f),
                ToneGenerator.GenerateNoise(0.6f, 1500f, 0.02f, 0.22f)));
            Add(SoundCue.Laser, Join(
                ToneGenerator.Generate(2400f, 900f, 0.13f, Waveform.Square, 0.1f), ToneGenerator.Generate(2400f, 900f, 0.13f, Waveform.Square, 0.1f)));
            Add(SoundCue.Cluck, Join(
                ToneGenerator.Generate(620f, 820f, 0.07f, Waveform.Square, 0.18f), ToneGenerator.Generate(600f, 800f, 0.07f, Waveform.Square, 0.18f),
                ToneGenerator.Generate(620f, 820f, 0.07f, Waveform.Square, 0.18f), ToneGenerator.Generate(780f, 1350f, 0.26f, Waveform.Square, 0.2f)));
            Add(SoundCue.Buzz, Join(
                ToneGenerator.Generate(205f, 235f, 0.3f, Waveform.Square, 0.15f), ToneGenerator.Generate(235f, 200f, 0.3f, Waveform.Square, 0.15f),
                ToneGenerator.Generate(210f, 245f, 0.5f, Waveform.Square, 0.15f)));
            Add(SoundCue.Meow, Join(
                ToneGenerator.Generate(620f, 980f, 0.16f, Waveform.Triangle, 0.5f), ToneGenerator.Generate(980f, 560f, 0.42f, Waveform.Triangle, 0.5f)));
            Add(SoundCue.Rocket, ToneGenerator.Generate(700f, 2100f, 0.5f, Waveform.Triangle, 0.1f));
            Add(SoundCue.Bang, ToneGenerator.GenerateNoise(0.32f, 1800f, 0.002f, 0.3f));
            Add(SoundCue.Cheer, ToneGenerator.GenerateNoise(3f, 1100f, 0.35f, 0.34f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Puts sounds one after the other.</summary>
    private static byte[] Join(params byte[][] parts) => parts.SelectMany(part => part).ToArray();

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
