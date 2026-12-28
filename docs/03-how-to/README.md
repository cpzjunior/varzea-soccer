| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 3. How-to recipes

Step-by-step guides for the most common changes. Two rules apply to all of them:

- A new text goes into **every** file in `Content/Lang/`: `en`, `pt-BR`, `es`, `it` and `de`.
- Run `dotnet test` at the end. It lists the texts that are missing, so you can start by adding
  the data and let the tests tell you the rest.

## Add a team

1. Add a line in `Core/Teams/TeamCatalog.cs`, next to the others of the same country: tag, name,
   country, first kit, second kit and strength.

```csharp
new("PIN", "Pinscher EC", "BR", KitColor.Blue, KitColor.White, 73),
```

2. Add its texts: `team.TAG.about` (up to 130 characters), `say.team.TAG.0` to `.2` for the
   narrator (up to 75) and `taunt.TAG.0` to `.2` for the fans (up to 28).
3. If it does not play on dirt, add the tag in `Core/Teams/HomeGrounds.cs`.
4. Update the numbers in `There_are_203_teams_and_the_ones_of_a_country_are_together`.

The tag has three letters and never changes, because the saves use it. The name follows the
[rules about humor](../../CONTRIBUTING.md): no real clubs.

## Add a country

1. Add the text `country.XX`, with the two-letter code.
2. Add its teams, together in the catalog.
3. Put the code in the quotas of `Core/Championships/Championship.cs`, or its teams will only
   play quick matches.

## Add a championship

1. Add a value to `ChampionshipId` and a line to `Championship.All`: name, number of groups,
   whether it ends in knockout rounds, and who enters.

```csharp
new(ChampionshipId.CopaBrasil, "Copa Várzea do Brasil", 0, true, new Quota(16, "BR")),
new(ChampionshipId.Brasileiro, "Campeonato de Várzea Brasileiro", 1, false, new Quota(20, "BR")),
```

2. Add `champ.X.about` and `trophy.X`, and draw the trophy (next recipe).
3. Add its size to `Every_championship_has_the_agreed_size`.

The sizes that work are 4, 8, 16 or 32 teams for a knockout, and an even number of teams per group. If a
group stage leads to a knockout, use 2, 4 or 8 groups: two teams of each one go on.

## Add a trophy

In `Rendering/TrophyArt.cs`, a trophy is a list of shapes, drawn from back to front. Y = 0 is
the top of the wooden base, and negative Y goes up, to −180 at most. This is a dinner plate:

```csharp
[ChampionshipId.Grigliata] = new[]
{
    Oval(0, -66, 78, 62, White), Oval(0, -66, 54, 42, new Color(222, 226, 226), 0f, false), Oval(0, -66, 50, 38, White, 0f, false),
    Box(0, -8, 60, 14, Wood), Shine(-34, -92, 14, 7),
},
```

`Box`, `Turned`, `Oval`, `Ring`, `Half`, `Arch` and `Shine` cover almost everything.

## Add a career

1. The country needs 20 teams: its league has 20.
2. Create three championships: the opening one with 8 teams (`IsCareerOnly = true`), the cup and
   the league.
3. Add a line to `CareerPath` in `Core/Career/CareerStage.cs`.
4. Write the story: seven chapters (`chapter.XX.{Championship}.title` and `.text`, plus
   `chapter.XX.End`) and five epilogues (`epilogue.XX.{Championship}`).

## Add a ground

1. Add a value to `PitchId` and an entry to `Pitch.All`, in the **same order**.

```csharp
new Pitch(780f, 400f, 176f, 0.96f, 0.7f, 0) { Id = PitchId.Cage },
```

2. Choose its colors in `GroundLook.Of` (`Rendering/PitchView.cs`).
3. Add `pitch.X` and `pitch.X.about`.
4. Give it four narrator lines: a value in `Topic`, its place in `Narrator.KickoffOn`, its number of lines in
   `Narrator.LinesOf`
   and the texts.

Keep the goal 176 units wide, which is the size of the drawing. `PitchTests` plays matches on
every ground and checks that it fits on the screen.

## Add a joke to the match

1. Add a value to `GagKind` (`Core/Chaos/ChaosLevel.cs`) and to `SmallGags` or `BigGags` in
   `ChaosDirector`.
2. Start it in `ChaosDirector.Start` and move it in `MoveCreatures`.
3. In `MatchScene.OnGagStarted`, choose its narrator topic and its sound.
4. Add the value to `Topic` and its lines (`say.X.0`, `say.X.1`...).
5. Draw it with a sprite (see [chapter 5](../05-art-and-audio/README.md)).
6. Test it in `MatchTests`, including the golden rule: a joke never scores a goal.

## Add a narrator line

1. Add `say.X.N`, with the next number, in every language.
2. Increase the count of the topic in `Narrator.LinesOf`. A line that no count reaches fails the
   tests.

For a headline, do the same with `headline.X.N` and `Headlines.LinesOf`.

## Add a language

1. Copy `Content/Lang/en.json` to `Content/Lang/{code}.json` and translate the values.
2. Register it in `Localization/LanguageCatalog.cs` (`All` and `FromCulture`).
3. The fonts have Latin-1 characters only. For others, add a `CharacterRegion` to the
   `.spritefont` files in `Content/Fonts/` and use a font that contains them.

## Add an option

1. Add the property to `Settings/GameSettings.cs`. If it has limits, apply them in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` or `ButtonItem`) and its
   text.

## Add a screen

Create a class derived from `Scene` and open it with
`Services.Scenes.Switch(new MyScene(Services, this))`.

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Screen to return to.</param>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

## Build the browser and Android versions

Both compile the same source files as the desktop game; each project only adds an entry point
and one platform class. They are not in the solution, because they need extra tools and the
desktop game does not.

### Browser

**Uses:** the project `src/VarzeaSoccer.Web`, .NET compiled to WebAssembly, and a preview of
MonoGame, the first with web support.

**Install**, only once (`dotnet-serve` is a small web server for testing):

```bash
dotnet workload restore src/VarzeaSoccer.Web/VarzeaSoccer.Web.csproj
dotnet tool install -g dotnet-serve
```

**Build and test:**

```bash
dotnet publish src/VarzeaSoccer.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Open `http://localhost:8080`. Opening `index.html` from the disk does not work. To publish, send
the content of `artifacts/web/wwwroot` to itch.io or GitHub Pages as it is. Saves stay in the
player's browser.

### Android

**Uses:** the project `src/VarzeaSoccer.Android`, the stable MonoGame, the Android SDK and a JDK.
Visual Studio is not required.

**Install**, only once. The second command downloads the Android SDK and the JDK to `C:\android`
and accepts the Android licenses; the last two tell the build where they are. On Linux and macOS,
change the folders and set the two variables in your shell.

```powershell
dotnet workload install android
dotnet build src/VarzeaSoccer.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Open a new terminal afterwards. If you use Visual Studio, its ".NET Multi-platform App UI
development" workload replaces this step.

**Build and test**, with a phone connected (USB debugging on) or an emulator open:

```bash
dotnet build src/VarzeaSoccer.Android -t:Run
```

To get an `.apk` to copy to the phone, use `./scripts/publish.ps1 -Android`
([Publish a release](#publish-a-release)).

To support another system, implement `Platform/IGamePlatform.cs` in a new project like these.

## Publish a release

Write the same version in `<Version>` (`VarzeaSoccer.csproj`) and in `GameInfo.Version`, and run this
at the root of the repository (PowerShell 7.4 or newer):

```powershell
./scripts/publish.ps1 -Web -Android
```

The script runs the tests and leaves the packages in `artifacts/release/<version>/`. Without `-Web`
and `-Android`, it only builds the desktop ones. The `.apk` has the signature of this computer:
enough to install by hand, but not for the Play Store.

## See the end without playing everything

In Debug builds, **F9** wins and **F10** loses the current match.

Next: [4. Chaos and career](../04-chaos-and-career/README.md)
