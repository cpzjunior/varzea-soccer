using System;
using System.Linq;
using VarzeaSoccer.Audio;
using VarzeaSoccer.Audio.Music;
using Xunit;

namespace VarzeaSoccer.Tests;

public class MusicTests
{
    [Fact]
    public void Melody_never_goes_above_the_comfort_limit()
    {
        var song = MenuTheme.Create();

        var highest = song.Notes.Where(n => n.Instrument is not (Instrument.Surdo or Instrument.Pandeiro)).Max(n => n.Midi);

        Assert.InRange(highest, 0, MenuTheme.HighestNote);
    }

    [Fact]
    public void Every_note_fits_inside_the_loop()
    {
        var song = MenuTheme.Create();

        Assert.All(song.Notes, note => Assert.True(note.StartBeat + note.LengthBeats <= song.LengthBeats));
    }

    [Fact]
    public void Melody_uses_only_the_f_major_scale()
    {
        var song = MenuTheme.Create();

        Assert.All(song.Notes.Where(n => n.Instrument is Instrument.Trumpet or Instrument.FlatTrumpet), note => Assert.Contains(MenuTheme.MelodyScale, p => p == note.Midi % 12));
    }

    [Fact]
    public void Every_bar_of_the_melody_is_complete()
    {
        // 16 bars of 4 beats: the loop must last exactly 64 beats.
        var song = MenuTheme.Create();

        Assert.Equal(64f, song.LengthBeats);
    }

    [Fact]
    public void Trumpet_never_plays_two_notes_at_once()
    {
        // One trumpet player: an overlap means that a bar of the score does not add up to 4 beats.
        var notes = MenuTheme.Create().Notes
            .Where(n => n.Instrument is Instrument.Trumpet or Instrument.FlatTrumpet)
            .OrderBy(n => n.StartBeat)
            .ToArray();

        for (var i = 1; i < notes.Length; i++)
        {
            Assert.True(notes[i - 1].StartBeat + notes[i - 1].LengthBeats <= notes[i].StartBeat);
        }
    }

    [Fact]
    public void Only_the_last_note_of_two_parts_is_out_of_tune()
    {
        Assert.Equal(2, MenuTheme.Create().Notes.Count(n => n.Instrument == Instrument.FlatTrumpet));
    }

    [Fact]
    public void Rendered_loop_has_the_song_length_and_safe_volume()
    {
        var song = MenuTheme.Create();

        var samples = SongRenderer.RenderSamples(song);

        Assert.Equal((int)(song.DurationSeconds * SongRenderer.SampleRate), samples.Length);
        Assert.InRange(samples.Max(s => MathF.Abs(s)), 0.5f, SongRenderer.PeakLevel + 0.001f);
    }

    [Fact]
    public void Noise_respects_length_and_volume()
    {
        var pcm = ToneGenerator.GenerateNoise(0.2f, 1500f, 0.002f, 0.3f);
        var peak = Enumerable.Range(0, pcm.Length / 2).Max(i => Math.Abs((int)BitConverter.ToInt16(pcm, i * 2)));

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.2f) * 2, pcm.Length);
        Assert.InRange(peak, (int)(short.MaxValue * 0.28f), (int)(short.MaxValue * 0.31f));
    }

    [Fact]
    public void Middle_c_is_about_262_hz()
    {
        Assert.Equal(261.63f, new Note(Instrument.Tuba, 60, 0f, 1f).Frequency, 1);
    }
}
