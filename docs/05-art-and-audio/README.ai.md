# AI Index: Art and audio

* Sprites: `scripts/build-sprites.py` (Python with numpy and pillow) draws figures as lists of simple shapes at 8 times the size and averages them. Output in `Content/Sprites/`: one PNG and one JSON per sprite. Never edit the output.
* PNG format: three bands, one above the other. Color = band 1 + kit × band2.red + skin × band2.green + hair × band2.blue. Band 3: opacity (red), place of the shirt number (green), boot that may be lost (blue). `Rendering/SpriteLibrary.cs` paints each combination once and caches the texture for the session.
* Kits: `Kit.Clash` compares colors by distance in CIE Lab (less than 45 clashes). The home team keeps its first kit; visitors change only if there is a clash. `In_every_match_the_kits_can_be_told_apart` checks every pair of teams.
* Drawing: figures are sorted by depth; the running animation follows the real speed; the random details of a ground always use the same seed.
* Trophies: 32, as lists of shapes in `Rendering/TrophyArt.cs`, on a shared wooden base.
* Sound effects: `Audio/ToneGenerator.cs` generates sliding tones (square or triangle wave, 4 ms attack) and filtered noise; `Audio/AudioService.cs` joins them into one effect per `SoundCue`, with pitch and pan per call.
* Music: `Audio/Music/MenuTheme.cs` is an original 16-bar loop at 116 BPM in F major, never above G5 (MIDI 79); `SongRenderer` renders it at 22050 Hz and wraps the tail to the start. The trumpet slides into every note and misses the last one of two parts on purpose. `MusicTests` protects these rules.
* Without an audio device, both services stay silent and the game goes on.
