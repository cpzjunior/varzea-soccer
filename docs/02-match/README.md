| 🇺🇸 [en](README.md) | 🇪🇸 [es](README.es.md) | 🇮🇹 [it](README.it.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|---|---|

# 2. The match

This chapter is about `Core/Match.cs` and its neighbors: the ball, the passes, the grounds and
the computer.

## Units

Core measures in **pitch units**: each one is a pixel of the 1280x720 screen. The origin is the
top-left corner; X grows to the right and Y down. The dirt pitch is 1100 x 520.
`Rendering/PitchView.cs` converts to the screen.

The ball has a position on the ground **and a height**. That is enough for crosses, headers and
shots over the bar, without a 3D engine.

## The ball never jumps over anything

A strong shot travels more than 14 units per frame, almost the width of the ball. Moving it at
once could make it cross a leg without touching it (*tunneling*).

`MoveLooseBall` cuts the frame into small steps, never longer than 3/4 of the radius, and tests
fences, cows and players in each one. A slow ball needs one step, and a strong shot needs three.

## A pass that arrives

The ground slows the ball down with **exponential drag**: it loses a fraction of its speed per
second. This has a useful consequence: the speed lost depends only on the distance.

> speed at the end = initial speed − drag × distance

So the initial speed that makes a pass arrive well is a single line:

```csharp
private float PassSpeed(float distance) => Math.Clamp(distance * CurrentDrag() + PassArrivalSpeed, 380f, 780f);
```

The teammate is running, so the pass must go to where they **will be**. But the time of flight
depends on the place, and the place on the time. Three rounds of guessing are enough:

```csharp
var target = mate.Position;
for (var i = 0; i < 3; i++)
{
    var distance = Vector2.Distance(Ball.Position, target);
    var flight = distance / ((PassSpeed(distance) + PassArrivalSpeed) / 2f);
    target = Rules.Pitch.Clamp(mate.Position + mate.Velocity * flight, 30f);
}
```

`BestReceiver` chooses who receives it. The best score goes to whoever is in the direction of
the stick, close and unmarked. A rival on the way costs a lot.

## Shots, crosses and headers

- **Shot:** holding the button charges it in about 0.8 s. The charge slows down near the end, and
  above 92% the ball climbs too much and usually goes over the bar: strength without control has a
  price.
- **Aim assist:** near the goal, the vertical part of the stick chooses the corner, and a light tilt
  is enough. It is only off when the player points backwards.
- **Cross:** the time of flight comes first, between 0.95 and 1.4 s. The upward speed is
  `gravity × time ÷ 2`, which brings the ball down at the right moment.
- **Header:** the press opens a window of 0.32 s. If the ball does not come, the player heads
  the wind and falls.

## Winning the ball back

| Action | How it works | Price |
|---|---|---|
| Being close | Steals after 0.42 s | None |
| Marking (hold shoot) | Chases the ball and steals 1.6 times sooner | None |
| Slide tackle | Takes the ball and knocks the rival down | The whole team waits 4 s for the next one; whoever misses spends 1 s on the ground |

There are no fouls.

A cut beats a slide at the right moment. Insisting on cuts without a rest ends on the ground.

## Grounds are data

A ground is a `Pitch`. The rules read these numbers instead of constants:

| Ground | Size | Bounce | Drag | Cows |
|---|---|---|---|---|
| Dirt | 1100 x 520 | 0.78 | 0.85 | 1 |
| Pasture | 1100 x 520 | 0.60 | 1.50 | 3 |
| The cage (`Cage`) | 780 x 400 | 0.96 | 0.70 | 0 |
| Flooded field (`Flood`) | 1100 x 520 | 0.70 | 0.95 | 1 |
| Concrete | 1040 x 490 | 0.92 | 0.50 | 0 |
| Abandoned stadium (`Ruin`) | 1210 x 540 | 0.55 | 1.05 | 1 |

*Bounce* is the speed that the ball keeps after hitting the fence. *Drag* is how much the ground
holds it.

The flooded field also has **puddles**, which are ellipses. In the water, the ball has a drag of
4.5 and people run at 68% of their speed. Whoever arrives running has a 10% chance of falling.

## How the computer thinks

`CpuSquad` plays for a whole team. Each player **thinks** a few times per second and, between
thoughts, keeps running to the last place they chose. That delay is most of the difficulty: a
slow mind follows an old ball.

- **With the ball:** shoot, cross, pass or run at the goal, in this order.
- **Without it:** the closest ones chase it, the next one covers the way to the goal, and the
  others mark or keep the formation, which slides with the ball.
  When the team has it, each one looks around their place for a spot with room, a clear pass and no
  teammate.
- **Goalkeeper:** stays between the ball and the goal, and dives with an error in the guess, which shrinks
  while the ball travels. In the small area there is no time for that: they pick a side. They kick
  to somebody at least 30% of the pitch ahead.

A `CpuProfile` holds the numbers of a level:

| | `Rookie` (easy) | `Regular` (medium) | `Legend` (hard) |
|---|---|---|---|
| Time between thoughts | 0.38 s | 0.20 s | 0.11 s |
| Largest aiming error | 117 | 61 | 40 |
| Players chasing the ball | 1 | 1 | 2 |
| Running speed without the ball | 81% | 94% | 98% |

`CpuProfile.At(1.3f)` mixes the two nearest levels. This is how the career gets harder little by
little.

`HumanSquad` uses the same `CpuSquad` for your teammates, and replaces only the command of the
player you control.

Without the ball, `HumanSquad` chooses who you control by the distance to where the ball **is going**,
and prefers whoever is between it and your goal. Each press goes to the next player. The game also
changes by itself when yours falls, or when another one is much closer, but never right after a press.

## Strength

Each team has a strength from 0 to 100. The average is 60, and `Core/Teams/TeamStrength.cs`
decides what it is worth:

- **Legs and shots:** up to 6% faster or slower. The speed of the passes does not change.
- **Computer:** up to 0.4 of a level smarter or slower. This applies to your teammates too.

The body changes little on purpose: a person must always be able to beat a better team.

The matches that nobody watches are not played. `ScoreSimulator` draws the goals with a
**Poisson distribution**, which describes rare events that may happen at any moment. Two equal
teams average 1.5 goals each. With 20 points of difference, about 2.1 against 1.1. The favorite
usually wins, and sometimes does not.

An option turns the strength off, and then everybody has 60.

Next: [3. How-to recipes](../03-how-to/README.md)
