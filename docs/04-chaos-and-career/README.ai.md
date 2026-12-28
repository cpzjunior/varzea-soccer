# AI Index: Chaos and career

* Director: `Core/Chaos/ChaosDirector.cs` starts a gag when the time since the last one passes a limit drawn between 60% and 100% of `ChaosPlan.SmallGagSeconds`. Levels (`ChaosPlan.Of`: longest quiet time, big gags per match, longest time between thrown things): Serious 0/0/0 (no gags), Calm 30/1/25, Raiz 15/3/8 (default), EndTimes 5/8/3.
* Gag rules: the two most recent gags and the last big one are excluded; big gags are warned 1.6 s before and spread one per slice of the match; creatures never score; every Raiz match has the cat.
* Narrator: `Scenes/Narrator.cs` uses `LineDeck` (a line returns only after the others of its topic), priorities, and stores keys instead of texts so that the language can change on screen.
* Newspaper: `Scenes/Headlines.cs` always chooses a title; penalties, golden goal, 0-0, upset (12 or more points of strength) and thrashing (3 or more goals) are chosen 60% of the time; otherwise a special ground 25% of the time.
* Championships: `Championship` is data (groups, knockout, quotas). `ChampionshipRun` draws groups spreading countries, schedules with the circle method (`Schedule.RoundRobin`) and sends the two teams of a group to opposite halves of the bracket. Other matches come from `ScoreSimulator`. When the player is eliminated, the rest is simulated at once.
* Career: `CareerPath` in `Core/Career/CareerStage.cs` has six stages for each of nine countries: required reputation 0, 50, 150, 400, 800, 1100; multipliers 1, 2, 2, 3, 4, 6; rival levels 0, 0.5, 0.9, 1.3, 1.6, 2. The last stage also needs the title of the fifth.
* Reputation: victory 10, draw 4, defeat 2, clean-sheet victory +5, title +25, times the multiplier; it never goes down.
* Story: keys `chapter.{COUNTRY}.{ChampionshipId}.title/.text` (first time the stage starts), `epilogue.{COUNTRY}.{ChampionshipId}` (first title, in `Scenes/TrophyScene.cs`), `chapter.{COUNTRY}.End.*` (after the world title).
