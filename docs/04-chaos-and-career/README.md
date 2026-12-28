| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 4. Chaos and career

The game has one rule above the others: if somebody plays for a minute without laughing, it
failed. This chapter shows how the code tries to keep that promise, inside a match and between
matches.

## A director instead of dice

The simplest way to have random jokes is to roll a die in every frame. It does not work: chance
brings three jokes together and then two minutes of nothing.

`ChaosDirector` measures the **time since the last joke**. When the silence is too long, it
starts another one.

| Level | Longest time without a joke | Big jokes per match | Longest time between things thrown |
|---|---|---|---|
| `Serious` | No jokes | 0 | Nothing is thrown |
| `Calm` | 30 s | 1 | 25 s |
| `Raiz` | 15 s | 3 | 8 s |
| `EndTimes` | 5 s | 8 | 3 s |

The real limit is drawn between 60% and 100% of these numbers, so nobody can predict it.

*Raiz* ("root"), the default level, is Brazilian slang for the authentic way of doing things, with no comforts.

## Rules of a good joke

- **It does not repeat.** None of the two most recent jokes can be chosen, nor can the last big
  one.
- **A big one gives a warning.** The narrator announces it 1.6 s before, enough to read and run.
- **Big ones are spread out.** The match is divided into slices, with one in each, at a random
  moment.
- **It never scores a goal.** Creatures take the ball, block it and knock people down. Only
  players put it in the net.

The cat is a guest of honor: every match in *Raiz* has one.

## The narrator

`Scenes/Narrator.cs` comments on everything in complete seriousness. Three ideas keep it funny:

- **A deck of cards.** A line only comes back after all the others of its topic
  (`LineDeck`). The deck survives the match.
- **Priorities.** Small talk does not interrupt a goal.
- **The key, not the text.** The narrator keeps `say.Goal.3`, so changing the language changes
  the line that is already on the screen.

## The newspaper

After the match, `Scenes/Headlines.cs` decides what the news is. A title is always the news.
Penalties, a golden goal, an upset or a thrashing are the news 60% of the time: if they always
were, whoever wins big would read the same four lines forever.

An upset needs a difference of at least 12 points of strength.

## Championships as data

A `Championship` is a line: the groups, whether there is a knockout and the quotas of each
country. `ChampionshipRun` holds one in progress and knows three things:

- **Draw:** in groups, teams of the same country are spread out as much as possible.
- **Schedule:** everybody plays everybody with the **circle method**. One team stays still and
  the others turn around it, one seat per round.
- **Knockout:** the two teams of a group go to opposite halves, so they can only meet again in
  the final.

The matches of the others come from `ScoreSimulator`, which uses the strength of the teams (see
[chapter 2](../02-match/README.md)). If you are eliminated, the rest of the championship happens at once.

## The career ladder

The six stages are the same for the nine countries. Each line has the championship, the
reputation it needs, the multiplier and the level of the rivals:

```csharp
new(first, 0, 1, 0f),
new(cup, 50, 2, 0.5f),
new(league, 150, 2, 0.9f),
new(continentalCup, 400, 3, 1.3f),
new(continentalLeague, 800, 4, 1.6f),
new(ChampionshipId.Mundial, 1100, 6, 2f, NeedsInvitation: true),
```

The level goes from 0 (came for the barbecue) to 2 (almost turned professional), and the
strength of each rival still adds to it or takes away from it.

## Reputation never goes down

| What happened | Points |
|---|---|
| Victory | 10 |
| Draw | 4 |
| Defeat | 2 |
| Victory without conceding a goal | +5 |
| Title | +25 |

The total is multiplied by the stage. **Defeats count too**, on purpose: whoever keeps losing
still moves on, and nobody gets stuck.

The exception is the last stage. The world title needs an invitation, which only comes to the
champion of the fifth one.

`Every_career_reaches_the_end_sooner_or_later` simulates careers of good and bad players to
prove it.

## The story is data too

No text is in the code. The keys follow the country and the championship:

| Key | When it appears |
|---|---|
| `chapter.BR.CopaBrasil.title` and `.text` | The first time that the stage starts |
| `epilogue.BR.CopaBrasil` | The first time you win the title, linking to the next chapter |
| `chapter.BR.End.title` and `.text` | After the world title |

So each country has its own story, with seven chapters, and the code that shows them is one.
`Scenes/TrophyScene.cs` holds the ceremony, for the career and for the other championships.

Next: [5. Art and audio](../05-art-and-audio/README.md)
