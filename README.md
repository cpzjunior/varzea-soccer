| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# Varzea Soccer: Inglourious Ballers

A slapstick arcade football game built with MonoGame (C#/.NET). Take a neighborhood team from
the Sunday barbecue to the world title, on a dirt pitch, with a cow in the middle and no
referee in sight.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): the
code is fully documented, and [this table](#learn-from-the-code) shows where to start reading.

## What is várzea?

**Várzea** (VAR-zyah) is the flat land beside a river, the kind that floods when it rains. In
Brazil, neighborhood football grew up on those fields more than a hundred years ago, and the
name stuck. Várzea football is a dirt pitch, a team of friends, Sunday, barbecue, and nobody
responsible for anything.

Every country has its own: *Sunday league* mud in England, the *potrero* in Argentina, the
*campetto* in Italy, the *Bolzplatz* in Germany.

## Features

- **Arcade football:** passes, crosses, headers, charged shots, slide tackles, cuts and
  dummies, with 3 to 7 players per side. There are no fouls: only life lessons.
- **A cow:** she lives there. She blocks shots, and she can be nutmegged.
- **Chaos, in four levels:** a dog that steals the ball, a stampede, a keeper on the phone, a
  mother's flip-flop, bees, a watermelon used as a ball, an ambulance without brakes and more.
- **Six grounds:** dirt, a pasture with three cows, a cage between two houses, a flooded field,
  a concrete court and an abandoned stadium. In championships, each team has its own.
- **203 teams from 24 countries:** each one with its own joke, narrator lines, fan taunts and a
  **strength** from 0 to 100, which can be turned off.
- **Career with a story:** nine countries (Brazil, Argentina, Italy, England, Spain, Portugal,
  France, Germany and the Netherlands), six stages each, from the local barbecue to the world
  title. Earn **reputation** to open the next stage; even defeats count.
- **23 championships:** cups, leagues, groups with knockout, golden goal and penalties. Each
  one has its own trophy, from a blender to a bucket.
- **Team editor:** change the name, kits, strength, description, narrator lines and taunts of any team.
  Longest texts, in characters: name 32, initials 3, description 130, narrator line 75, taunt 28.
- **Favorites:** a favorite team and its usual rival, already chosen when you open a quick match.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch), volumes,
  fullscreen, 4 color themes, and switches for motion effects and for the taunts.
- **No sound files:** effects and menu music are synthesized in code.

The teams are parodies and puns. The game has no connection with any real club.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/stampede.png" alt="Stampede"><br><sub>Stampede</sub></td>
<td align="center"><img src="docs/media/images/drone.png" alt="A drone with a message"><br><sub>A drone with a message</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/keeper-on-the-phone.png" alt="Keeper on the phone"><br><sub>Keeper on the phone</sub></td>
<td align="center"><img src="docs/media/images/goal.png" alt="Goal, and the banner of the fans"><br><sub>Goal, and the banner of the fans</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Match result"><br><sub>Match result</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/career.png" alt="Career"><br><sub>Career</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="Championship"><br><sub>Championship</sub></td>
<td align="center"><img src="docs/media/images/team-editor.png" alt="Team editor"><br><sub>Team editor</sub></td>
</tr>
</table>

## Videos

> **Note:** the videos have no sound. MonoGame does not expose the mixed audio output, so the game's recorder (F3) captures only the picture.

Click an image to open the video.

<table>
<tr>
<td align="center"><a href="docs/media/videos/chaos.mp4"><img src="docs/media/images/video-chaos.png" alt="An ambulance without brakes"></a><br><sub>▶ An ambulance without brakes</sub></td>
<td align="center"><a href="docs/media/videos/goal.mp4"><img src="docs/media/images/video-goal.png" alt="A goal, right on time"></a><br><sub>▶ A goal, right on time</sub></td>
<td align="center"><a href="docs/media/videos/career.mp4"><img src="docs/media/images/video-career.png" alt="Career: chapter 2"></a><br><sub>▶ Career: chapter 2</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/VarzeaSoccer` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/VarzeaSoccer.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/VarzeaSoccer.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

To record video, [ffmpeg](https://ffmpeg.org) must be on the PATH.

## Run

```bash
dotnet run --project src/VarzeaSoccer
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and
builds the fonts.

## How to play

| | Keyboard | Gamepad |
|---|---|---|
| Run | Arrows | Left stick or D-pad |
| Pass / change player | S | A |
| Shoot (hold for power) / header / mark | D | B |
| Cross / slide tackle | A | X |
| Cut | Z | Y |
| Dummy (let the pass go through) | X | LB |
| Menus | Arrows, Enter, Esc, or the mouse | D-pad, A, B |
| Pause | Esc or P | Start |
| Fullscreen | F11 or Alt+Enter | — |
| Screenshot | F2 | — |
| Record video (needs ffmpeg, no sound) | F3 | — |

To nutmeg the cow, press pass while you face her with the ball.

In Debug builds, **F9** wins and **F10** loses the current match, handy for exploring the
later chapters of the career.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | How the code is organized, the life of a frame, events and patterns |
| [2. The match](docs/02-match/README.md) | Ball physics, passes, grounds, how the computer thinks and the strength of the teams |
| [3. How-to recipes](docs/03-how-to/README.md) | Step by step: a team, a championship, a ground, a joke, a language... |
| [4. Chaos and career](docs/04-chaos-and-career/README.md) | The director of the jokes, the narrator, draws, reputation and the story as data |
| [5. Art and audio](docs/05-art-and-audio/README.md) | Sprites, trophies, sounds and music made by code |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference
types and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` (PowerShell 7.4 or newer) runs the tests and builds a self-contained
package per system in `artifacts/release/<version>/`.

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro
(Mark Simonson), both under the SIL Open Font License (see `src/VarzeaSoccer/Content/Fonts`).
Sprites, music and sound effects: original, generated by code.
