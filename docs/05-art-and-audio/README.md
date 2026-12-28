| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 5. Art and audio

There is no drawing made by hand and no recorded sound in this project. **Everything comes from
code**, and this chapter shows how.

## Sprites drawn by a script

```bash
pip install numpy pillow
python scripts/build-sprites.py
```

`scripts/build-sprites.py` draws every figure as a list of simple shapes (ellipses, capsules and
polygons), from back to front. Each shape gets three details, always measured on the screen:

- an outline;
- a shadow at the bottom right;
- a light at the top left.

So a player who spins in the air is still lit from the same side.

The drawing is made **8 times larger** and then averaged. That is where the smooth edges come
from.

The result goes to `Content/Sprites/`: one PNG with the frames and one JSON that says where they
are. Never edit these files: the next run overwrites them.

## One player, any kit

There are 203 teams, and nobody wants 203 drawings of the same player. The PNG does not store
the final colors. It has three bands, one above the other, and each pixel is a sum:

```text
color   = band 1 + kit * band2.red + skin * band2.green + hair * band2.blue
opacity = band3.red
```

The second band says **how much** kit, skin and hair there is in each pixel. An edge that is half
shirt and half arm gets half of each color, so the edges stay smooth with any kit.

The other channels of the third band hold the place of the shirt number and the boot that may
get lost.

`SpriteLibrary` paints a combination the first time it appears and keeps the texture for the rest
of the session.

## Kits that can be told apart

Red against wine is a bad idea on a small screen. `Kit.Clash` measures the distance between two
colors in **CIE Lab**, a color space made to match what the eye sees. In RGB, two colors with the
same distance may look very close or very different.

The home team plays with its first kit. The visitors only change if the colors clash. A test
checks every possible match.

## Movement

- **The legs follow the speed.** The animation speeds up with the player, so nobody skates.
- **Depth is order.** Figures are drawn from the farthest to the closest one.
- **The ground does not change.** Its stains and grass are random, but always with the same seed:
  a ground is a place, and places do not change overnight.

## Trophies

The 32 trophies in `Rendering/TrophyArt.cs` are not images. Each one is a list of boxes, ovals
and rings on the same wooden base, which is what makes a blender look like a trophy. The recipe is
in [chapter 3](../03-how-to/README.md).

## Sound effects

`Audio/ToneGenerator.cs` makes two things:

- **Tones** that slide from one pitch to another, with a square wave (arcade) or a triangle wave
  (soft).
- **Filtered noise:** a bang when short, a crowd when long.

Everything else is a combination. This is the cat, which goes up and then down:

```csharp
Add(SoundCue.Meow, Join(
    ToneGenerator.Generate(620f, 980f, 0.16f, Waveform.Triangle, 0.5f), ToneGenerator.Generate(980f, 560f, 0.42f, Waveform.Triangle, 0.5f)));
```

The attack lasts 4 ms instead of 0. Without it, each sound would start with a click.

Pitch and stereo position change in each call: the same effect sounds different on the left side
of the pitch and on the right.

## The band that nobody hired

The menu music is a loop of 16 bars, written note by note in `Audio/Music/MenuTheme.cs`:

- **Samba feel, 116 beats per minute.** The big drum is stronger on the second beat.
- **Harmony:** F, D7, Gm, C7, one of the most common sequences of the style.
- **Melody:** only notes of the F major scale, never above G5, so it does not tire.
- **The joke is in one instrument.** The trumpet slides late into every note and does not reach
  the last one of two parts.

`SongRenderer` turns the notes into samples. What is still ringing at the end of the loop wraps
around to the start, so the seam cannot be heard.

`MusicTests` protects the jokes and the ears: every bar is complete, the melody stays in the scale
and **only** the two planned notes are out of tune.

## Without a sound card

If there is no audio device, `AudioService` and `MusicService` stay silent and the game goes on.
Sound is never a reason to close.

Back to the [README](../../README.md)
