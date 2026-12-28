| 🇺🇸 [en](CONTRIBUTING.md) | 🇪🇸 [es](CONTRIBUTING.es.md) | 🇮🇹 [it](CONTRIBUTING.it.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|---|---|

# Contributing

Contributions to Varzea Soccer are welcome.

This is a didactic game, so the code is meant to be read as much as played. Contributions may
include bug fixes, jokes, gameplay ideas, balance adjustments, teams, translations,
documentation improvements and clearer code.

## Issues

Use issues to report bugs, propose ideas or discuss significant changes.

For a bug, provide when possible:

* Game version (shown on the main menu) and operating system
* Control used (keyboard or gamepad)
* Steps to reproduce, what happened and what you expected

For an idea, explain the motivation and how it changes the way the game is played.

## Pull Requests

Keep pull requests focused and explain what was changed and why.

For significant changes (new modes, new championships, architecture changes), open an issue
first to discuss the proposal.

Before opening a pull request:

* Run `dotnet build` and `dotnet test`. Warnings are errors, so the build must be clean.
* Play the change at least once: tests do not show whether something is funny.

## Code Guidelines

Contributions should:

* Keep `Core/` free of MonoGame: game rules stay testable without a window.
* Communicate through events (`EventBus`) instead of direct calls between systems.
* Document every public member with `/// <summary>`; the build fails without it.
* Write every `using` explicitly (implicit usings are off).
* Add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English and explain why, not only what: people learn from them.
* Keep physics changes inside `Core/Match.cs` and `Core/Ball.cs`, and cover them with tests in
  `MatchTests`.
* Back balance changes with numbers, for example a simulation of many matches.

## Humor

* The joke is on the situation, the team or the cow, never on who a person is. No jokes about
  race, religion, gender, sexual orientation, disability or tragedies.
* Do not use names, crests or brands of real clubs, players or companies. Puns must stand on
  their own.
* A team has to be funny for its own country and for somebody who has never heard of it: if
  the pun needs it, the description explains the word.

## Translations

The game and its documentation are available in English, Spanish, Italian, Brazilian
Portuguese and German (game only).

* A new text needs its key in every file in `src/VarzeaSoccer/Content/Lang/`.
* Texts must use Latin-1 characters only (the range included in the fonts) and stay short,
  because menu rows have fixed widths.
* The limits for teams are 130 characters for the description, 75 for each narrator line and
  28 for each taunt.
* Adapt jokes instead of translating them word for word.
* A documentation change should reach every language. If you cannot translate it, change
  the English version and say so in the pull request.
* Native speakers are especially welcome to review existing translations.

## Assets

Sprites are drawn by `scripts/build-sprites.py`, and all sound and music are synthesized by
code. Change the script, never the generated files. Do not add images, sounds, music or fonts
you do not have the right to share. New fonts must use a license that allows redistribution,
such as the SIL Open Font License.

## Discussions

Different perspectives are welcome. Critique ideas and code rather than individuals, and
keep discussions constructive.

## License

By contributing, you agree that your contributions may be distributed under the project's
[MIT License](LICENSE).
