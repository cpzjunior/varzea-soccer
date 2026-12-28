| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 1. Architecture

This chapter explains **how the code is organized and why**. Read it first: the others
assume that you know where things live.

## The one rule: Core does not know MonoGame

```mermaid
flowchart TD
    Program --> VarzeaGame
    VarzeaGame -->|creates| Services[GameServices]
    VarzeaGame --> Scenes
    Scenes --> UI
    Scenes --> Rendering
    Scenes --> Input
    Scenes --> Audio
    Scenes --> Localization
    Scenes --> Settings
    Scenes --> Core
    Rendering --> Core
    Settings --> Core
    subgraph Core [Core: pure C#, no MonoGame]
        Match
        CpuSquad
        ChaosDirector
        ChampionshipRun
        CareerProgress
        EventBus
    end
```

Everything in `Core/` is plain C#. It uses `System.Numerics.Vector2`, never MonoGame's types.
The arrows point **into** Core, never out of it.

Why it matters:

- **Testable.** A whole match between two computers runs inside a unit test, without a window
  (`Every_team_size_plays_a_whole_match`).
- **Reusable.** Quick match, championship and career use the same `Match` class. Only the
  `MatchRules` change.
- **Repeatable.** All randomness of a match comes from a seed. The same seed with the same
  commands replays the same match (`The_same_seed_replays_the_same_match`).

## Folder by folder

| Folder | What lives there | Business-app equivalent |
|---|---|---|
| `Core/` | Match, ball, players, grounds, shootout | Domain |
| `Core/Ai/` | How the computer plays, and how your teammates help | Domain services |
| `Core/Chaos/` | The director of the jokes and its creatures | Domain services |
| `Core/Teams/` | Teams, kits, strength and home grounds | Domain (catalog) |
| `Core/Championships/`, `Core/Career/` | Draws, tables, stages, reputation | Domain (other aggregates) |
| `Core/Events/` | The event bus and what happens in a match | Domain events |
| `Scenes/` | One class per screen, narrator and newspaper | Application / controllers |
| `UI/` | The menu and the text box | UI components |
| `Rendering/` | Drawing, sprites, grounds, trophies, themes | Infrastructure (output) |
| `Input/` | Keyboard, mouse, gamepad and touch | Infrastructure (input) |
| `Audio/` | Sounds and music synthesized by code | Infrastructure |
| `Localization/` | Texts from `Content/Lang/*.json` | Infrastructure |
| `Settings/` | Saves in JSON | Infrastructure (persistence) |
| `Platform/` | What changes between systems | Adapters (ports) |
| `VarzeaGame.cs` | Creates and connects everything | Composition root (`Program.cs` of an API) |

There is one game project. Layers are folders and namespaces, not assemblies: enough for a
game this size, and simpler to build.

## The life of a frame

```mermaid
sequenceDiagram
    participant G as VarzeaGame
    participant S as MatchScene
    participant C as ISquadController
    participant M as Match
    participant B as EventBus
    G->>S: Update(1/60 s)
    S->>M: Step(1/60 s)
    M->>C: Decide(...)
    C-->>M: PlayerCommand[]
    M->>B: Publish(GoalScored)
    B-->>S: sound, narrator, camera
    G->>S: Draw(renderer)
```

The loop runs 60 times per second, with a **fixed step**. The physics always receives the same
1/60 s, so a slow computer does not change the result of a kick.

Nobody moves a player directly. The keyboard, the gamepad and the computer fill the same
`PlayerCommand` ("run there, pass now"), and the match applies the same limits to all of them.

## Events: who reacts does not bother who acts

The match does not play sounds. It publishes `GoalScored`, and whoever cares subscribes: the
sound, the narrator, the camera, the fans. A new reaction never touches `Core/Match.cs`.

The bus in `Core/Events/EventBus.cs` is synchronous. When `Publish` returns, everybody has
already reacted.

## Always attacking to the right

In Core, the player's team is always the left one, and it attacks to the right for the whole
match. The teams change ends in the second half **only on the screen**: `MatchScene` mirrors
what a person sees, hears and presses. The physics and the computer never need to know which
half it is.

## What is different from a business application

| Business application | This game | Why |
|---|---|---|
| Requests come and go | A **loop** runs 60 times per second | The world changes even when nobody clicks |
| Async I/O everywhere | A frame is **synchronous** | It must finish in about 16 ms |
| Repositories, ORMs | One JSON file per object (`JsonFileStore<T>`) | Tiny, local data |
| Services call each other | The match **publishes events** | Adding a reaction does not touch the match |
| Dependency injection container | A hand-written **composition root** | Few services: explicit wiring is easier to follow |

## Patterns, and where to find them

| Pattern | Where | In one sentence |
|---|---|---|
| State machine | `Scenes/SceneManager.cs`, `MatchPhase` | One state at a time, with explicit transitions |
| Observer | `Core/Events/EventBus.cs` | Publishers do not know their listeners |
| Strategy | `ISquadController`: `HumanSquad`, `CpuSquad` | The match does not know who is playing |
| Command | `PlayerCommand` | Controllers say what they want; the match decides what happens |
| Composition root | `VarzeaGame.LoadContent` | Services are created in one place |
| Data-driven rules | `Pitch`, `Championship`, `CareerPath`, `TeamCatalog` | Something new is a new line, not new code |
| Ports and adapters | `Platform/IGamePlatform.cs` | Scenes ask "can I quit?", never "is this Windows?" |

There are three adapters: `DesktopPlatform`, `WebPlatform` (`src/VarzeaSoccer.Web`) and
`AndroidPlatform` (`src/VarzeaSoccer.Android`). The last two projects compile the same source files,
because each one needs its own MonoGame package.

## Saves that never break the game

There are four files: `settings.json`, `championship.json`, `career.json` and `teams.json`.
`JsonFileStore<T>` treats a missing or corrupted file as a new one, and every type has a
`Sanitize` that fixes impossible values.

The JSON code is generated at build time (`Settings/GameJson.cs`), because the usual reflection
does not survive the web and Android builds.

## Rules enforced by the build

- **Warnings are errors.**
- **No implicit usings:** every file lists what it uses.
- **Nullable reference types:** the compiler points at a possible `null`.
- **Mandatory XML documentation:** a public member without `/// <summary>` does not compile.

Next: [2. The match](../02-match/README.md)
