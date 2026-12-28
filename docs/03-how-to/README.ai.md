# AI Index: How-to recipes

Files touched by each common change. Every new text key must exist in all of `Content/Lang/{en,pt-BR,es,it,de}.json` (Latin-1 only); `dotnet test` lists missing and unused keys.

* Team: line in `Core/Teams/TeamCatalog.cs` (tag, name, country, kits, strength), next to the others of its country; keys `team.TAG.about` (130 characters), `say.team.TAG.0-2` (75), `taunt.TAG.0-2` (28); optional entry in `HomeGrounds.cs`; update the counts in `TeamTests`. The tag never changes: saves use it. No real clubs.
* Country: key `country.XX`, teams together in the catalog, code in the quotas of `Championship.cs`.
* Championship: value in `ChampionshipId`, line in `Championship.All`, keys `champ.X.about` and `trophy.X`, trophy in `TrophyArt.cs`, size in `Every_championship_has_the_agreed_size`. Knockouts need 4, 8, 16 or 32 teams; groups need an even number of teams, and 2, 4 or 8 groups if a knockout follows.
* Trophy: list of shapes in `Rendering/TrophyArt.cs`, back to front, Y = 0 at the top of the base, negative Y up, at most 180 high.
* Career: 20 teams, three national championships (the opening one with `IsCareerOnly = true`), line in `CareerPath`, seven chapters `chapter.XX.{ChampionshipId|End}.title/.text`, five `epilogue.XX.{ChampionshipId}`.
* Ground: value in `PitchId` and entry in `Pitch.All` in the same order, colors in `GroundLook.Of`, keys `pitch.X` and `pitch.X.about`, value in `Topic` mapped in `Narrator.KickoffOn` with four lines. Keep the goal 176 wide.
* Gag: value in `GagKind`, list `SmallGags` or `BigGags`, `ChaosDirector.Start` and `MoveCreatures`, `MatchScene.OnGagStarted` (topic and sound; `OnGagWarned` too for a big one), `Topic` with lines, sprite, test in `MatchTests`. A gag never scores a goal.
* Narrator line: key `say.X.N` and the count in `Narrator.LinesOf`. Headline: `headline.X.N` and `Headlines.LinesOf`.
* Language: JSON file plus `LanguageCatalog.All` and `FromCulture`; characters beyond Latin-1 need a `CharacterRegion` and a font.
* Option: property in `GameSettings`, limits in `Sanitize`, method in `GameServices`, row in `OptionsScene`.
* Screen: class derived from `Scene`, opened with `Services.Scenes.Switch(...)`.
* Build the browser version (`src/VarzeaSoccer.Web`, WebAssembly, MonoGame WebGL2 3.8.7-preview.1) with `dotnet workload restore src/VarzeaSoccer.Web/VarzeaSoccer.Web.csproj` and `dotnet publish src/VarzeaSoccer.Web -c Release -o artifacts/web`; the site in `artifacts/web/wwwroot` needs a web server (`dotnet tool install -g dotnet-serve`, then `dotnet serve -d artifacts/web/wwwroot -p 8080`). For the Android version (`src/VarzeaSoccer.Android`, MonoGame Android 3.8.6.1, Android 9+), install `dotnet workload install android` and the Android SDK and JDK with `dotnet build src/VarzeaSoccer.Android -t:InstallAndroidDependencies -f net10.0-android` plus `-p:AndroidSdkDirectory`, `-p:JavaSdkDirectory` and `-p:AcceptAndroidSDKLicenses=True`, point `ANDROID_HOME` and `JAVA_HOME` to them (no Visual Studio needed; error XA5300 means they were not found), then run `dotnet build src/VarzeaSoccer.Android -t:Run` with a phone or emulator. A new system is a new project with its own `IGamePlatform`.
* Release: `./scripts/publish.ps1 -Web -Android` (PowerShell 7.4+) from the repository root; `<Version>` and `GameInfo.Version` must be equal. Packages go to `artifacts/release/<version>/`; the `.apk` is signed with the debug key of the computer.
* Debug builds: F9 wins and F10 loses the current match.
