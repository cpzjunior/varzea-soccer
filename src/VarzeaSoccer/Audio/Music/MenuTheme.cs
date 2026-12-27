using System.Collections.Generic;

namespace VarzeaSoccer.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop for the brass band that nobody hired and that
/// comes to every match anyway.
/// </summary>
/// <remarks>
/// How it works:
/// <list type="bullet">
/// <item>Samba feel at 116 BPM: the big drum is stronger on the second beat, and the
/// tambourine fills the sixteenths.</item>
/// <item>The harmony goes around the most common circle of the style: F, D7, Gm, C7.</item>
/// <item>The melody uses only the F major scale and never goes above G5 (784 Hz), so it can
/// repeat for a long time without tiring.</item>
/// <item>The joke is in one instrument: the trumpet arrives late at every note, and does not
/// reach the last one of each part.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the F major scale (F=5, G=7, A=9, Bb=10, C=0, D=2, E=4).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 4, 5, 7, 9, 10 };

    private const int BeatsPerBar = 4;

    // Chords as (tuba root, tuba fifth, cavaquinho notes); MIDI numbers.
    private static readonly (int Root, int Fifth, int[] Notes) F = (41, 36, new[] { 65, 69, 72 });
    private static readonly (int Root, int Fifth, int[] Notes) D7 = (38, 45, new[] { 62, 66, 72 });
    private static readonly (int Root, int Fifth, int[] Notes) Gm = (43, 38, new[] { 62, 67, 70 });
    private static readonly (int Root, int Fifth, int[] Notes) C7 = (36, 43, new[] { 64, 67, 70 });
    private static readonly (int Root, int Fifth, int[] Notes) Bb = (46, 41, new[] { 62, 65, 70 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            F, D7, Gm, C7, // A: the trumpet introduces itself
            F, D7, Gm, F,  // A': and does not reach the end
            Bb, F, Gm, C7, // B: calmer, without tambourine
            F, D7, C7, F,  // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (0, 0.5f), (72, 0.5f), (69, 0.5f), (72, 0.5f), (77, 0.75f), (76, 0.25f), (74, 0.5f), (72, 0.5f) },
            new[] { (69, 0.75f), (70, 0.25f), (69, 0.5f), (67, 0.5f), (69, 1f), (0, 1f) },
            new[] { (0, 0.5f), (74, 0.5f), (70, 0.5f), (74, 0.5f), (79, 0.75f), (77, 0.25f), (76, 0.5f), (74, 0.5f) },
            new[] { (72, 0.75f), (70, 0.25f), (67, 0.5f), (70, 0.5f), (72, 1.5f), (0, 0.5f) },

            new[] { (0, 0.5f), (72, 0.5f), (69, 0.5f), (72, 0.5f), (77, 0.75f), (76, 0.25f), (74, 0.5f), (72, 0.5f) },
            new[] { (74, 0.75f), (72, 0.25f), (70, 0.5f), (69, 0.5f), (74, 1f), (0, 1f) },
            new[] { (70, 0.5f), (74, 0.5f), (79, 0.75f), (77, 0.25f), (74, 0.5f), (70, 0.5f), (67, 0.5f), (76, 0.5f) },
            new[] { (77, 0.5f), (0, 0.5f), (72, 0.5f), (69, 0.5f), (65, 1.5f), (0, 0.5f) },

            new[] { (74, 1.5f), (70, 0.5f), (74, 0.5f), (77, 1f), (74, 0.5f) },
            new[] { (72, 1.5f), (69, 0.5f), (72, 0.5f), (77, 1f), (72, 0.5f) },
            new[] { (70, 1f), (67, 0.5f), (70, 0.5f), (74, 0.5f), (72, 0.5f), (70, 1f) },
            new[] { (72, 0.5f), (72, 0.5f), (0, 0.5f), (72, 0.5f), (76, 0.5f), (79, 1f), (0, 0.5f) },

            new[] { (0, 0.5f), (72, 0.5f), (69, 0.5f), (72, 0.5f), (77, 0.75f), (76, 0.25f), (74, 0.5f), (72, 0.5f) },
            new[] { (69, 0.75f), (70, 0.25f), (69, 0.5f), (67, 0.5f), (74, 1f), (0, 1f) },
            new[] { (70, 0.5f), (72, 0.5f), (74, 0.5f), (76, 0.5f), (79, 0.5f), (0, 0.5f), (76, 0.5f), (72, 0.5f) },
            new[] { (77, 0.5f), (0, 1f), (72, 0.5f), (77, 1.5f), (0, 0.5f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var isCalm = bar is >= 8 and < 12;
            AddTuba(notes, chords[bar].Root, chords[bar].Fifth, start);
            AddCavaquinho(notes, chords[bar].Notes, start);
            AddSurdo(notes, start);
            if (!isCalm)
            {
                AddPandeiro(notes, start);
            }

            var beat = (float)start;
            for (var i = 0; i < melody[bar].Length; i++)
            {
                var (midi, length) = melody[bar][i];
                if (midi > 0)
                {
                    // The last long note of bars 8 and 16 is where the lungs give up.
                    var isTooFar = bar is 7 or 15 && length >= 1.5f;
                    notes.Add(new Note(isTooFar ? Instrument.FlatTrumpet : Instrument.Trumpet, midi, beat, length * 0.92f));
                }

                beat += length;
            }
        }

        return new Song(116f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>Root and fifth on the strong beats, with a small step into the next bar.</summary>
    private static void AddTuba(List<Note> notes, int root, int fifth, int barStart)
    {
        notes.Add(new Note(Instrument.Tuba, root, barStart, 0.7f));
        notes.Add(new Note(Instrument.Tuba, root, barStart + 1.5f, 0.35f));
        notes.Add(new Note(Instrument.Tuba, fifth, barStart + 2f, 0.7f));
        notes.Add(new Note(Instrument.Tuba, fifth, barStart + 3.5f, 0.35f));
    }

    /// <summary>The rhythm of the style: short chords that avoid the beat.</summary>
    private static void AddCavaquinho(List<Note> notes, int[] chord, int barStart)
    {
        foreach (var beat in new[] { 0f, 0.75f, 1.5f, 2.25f, 2.75f, 3.5f })
        {
            for (var i = 0; i < chord.Length; i++)
            {
                // The strings are not struck together: 0.02 beats apart is about 10 ms.
                notes.Add(new Note(Instrument.Cavaquinho, chord[i], barStart + beat + i * 0.02f, 0.2f));
            }
        }
    }

    /// <summary>Light on the first and third beats, strong on the second and fourth.</summary>
    private static void AddSurdo(List<Note> notes, int barStart)
    {
        for (var beat = 0; beat < BeatsPerBar; beat++)
        {
            notes.Add(new Note(Instrument.Surdo, 0, barStart + beat, beat % 2 == 0 ? 0.4f : 1f));
        }
    }

    /// <summary>Sixteen hits per bar, with the accents that make people nod.</summary>
    private static void AddPandeiro(List<Note> notes, int barStart)
    {
        const string accents = "x..x..x.x..x..x.";
        for (var i = 0; i < accents.Length; i++)
        {
            notes.Add(new Note(Instrument.Pandeiro, 0, barStart + i * 0.25f, accents[i] == 'x' ? 0.25f : 0.09f));
        }
    }
}
