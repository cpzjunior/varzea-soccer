# AI Index: The match

The rules and physics of a match are in `Core/Match.cs`. Units are pitch units, equal to pixels of the 1280x720 virtual screen, with the origin at the top-left corner; `Rendering/PitchView.cs` converts to the screen. The ball has a ground position and a separate height.

* Ball movement: `MoveLooseBall` splits a frame into steps no longer than 3/4 of the ball radius to avoid tunneling, testing fences, cows and players in each one.
* Pass: drag is exponential, so the speed lost equals drag × distance; `PassSpeed` = distance × drag + 310, clamped to 380–780. `Meet` predicts the position of a running teammate with three iterations. `BestReceiver` scores alignment with the stick, distance and rivals on the way.
* Shot: charge up to 0.75 s; above 92% it climbs too much. Header window: 0.32 s. Cross: flight of 0.95–1.4 s, upward speed = gravity × time / 2.
* Stealing: 0.42 s of proximity, 1.6 times faster while marking; a slide makes the whole team wait 4 s for the next one and a missed one costs 1 s on the ground. There are no fouls.
* Grounds: records in `Core/Pitch.cs` with size, goal width (always 176), bounce, drag, cows and puddles. In a puddle, ball drag is 4.5, running speed is 68% and a runner has a 10% chance of slipping.
* Computer: `CpuSquad` decides per player every `ThinkSeconds` and keeps the last target in between. With the ball: shoot, cross, pass, run. Without it: chase, cover, mark, formation (`Core/Formation.cs`). `CpuProfile` has Rookie (level 0), Regular (1) and Legend (2); `CpuProfile.At(level)` interpolates and accepts up to 0.4 beyond the ends.
* Human: `HumanSquad` runs a `CpuSquad` for the teammates and replaces the command of the selected player.
* Strength: `Core/Teams/TeamStrength.cs`, 0–100, average 60. `Body` changes running, shots and headers by up to 6% (not passes); `Skill` adds up to ±0.4 to the level of the computer, teammates included. The option off makes every team 60.
* Matches of the others: `ScoreSimulator` draws goals with a Poisson distribution, 1.5 on average for equal teams, scaled by exp(gap / 60), with the gap limited to 40 points; a drawn knockout is won by the home team with probability 0.5 + gap / 200. Ground and home advantage are not considered.
