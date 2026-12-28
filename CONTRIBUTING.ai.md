Contribute only changes that improve Varzea Soccer's humor, gameplay, correctness, clarity, accessibility or value as a didactic codebase.

Preserve the project's purpose: a small, fully documented slapstick football game in MonoGame that people learn from by reading its code.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly, and keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English that explain why, not only what.
* Keep physics in `Core/Match.cs` and `Core/Ball.cs` and cover changes with `MatchTests`.
* Add every new UI text key to all five files in `src/VarzeaSoccer/Content/Lang/` (en, pt-BR, es, it, de), using Latin-1 characters only and short strings that fit fixed-width rows.
* Respect the team text limits: description 130 characters, narrator line 75, taunt 28. No braces in team texts.
* Never use names, crests or brands of real clubs, players or companies, in code, texts, tests, documentation or commits.
* Aim jokes at situations, teams and the cow, never at who a person is; adapt jokes to each language instead of translating them literally, and explain a foreign pun in the team description.
* Name clubs and national championships in the language of their country; continental and world championships stay in Portuguese.
* Keep documentation in sync across `.md`, `.es.md`, `.it.md`, `.pt-BR.md` and `.ai.md`; if a translation is not possible, update English and state it in the pull request.
* Back balance changes with simulation results rather than intuition.
* Add no images, sounds, music or fonts without redistribution rights; change sprites through `scripts/build-sprites.py`, never the generated files; audio stays synthesized by code.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal when preparing a release (`scripts/publish.ps1` checks this).

For significant changes (new modes, championships or architecture changes), open an issue first.

Contributions are distributed under the MIT License. The maintainer has final editorial authority.
