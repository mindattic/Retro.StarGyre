# The obstacle kit

Solid obstacles for the campaign's stages (RSG-T121), in `Assets/Scripts/Play/Kit/`. Take a part from `Obstacles`, give it
the stage's `ObstacleLook`, and put it on a `HazardStep`. Anything solid kills, mid-roll included, and stops shots.

## Example

```csharp
LevelDef l = StageKit.Open(4);
ObstacleLook iron = ObstacleLook.Of(4);                       // the stage's rock and accent, as girders
ObstacleLook stone = ObstacleLook.Of(4, Skin.Stone);
float down = -Mathf.PI * 0.5f;                                // 6 o'clock
l.Add(new HazardStep()
    .Add(0f,   g => Obstacles.Span(g.HazardRoot, iron, 34f, 0f, -0.95f))                    // low bridge
    .Add(1.6f, g => Obstacles.Span(g.HazardRoot, iron, 34f, 0f, 0.95f))                     // high bridge
    .Add(2.4f, g => Obstacles.Block(g.HazardRoot, stone, 34f, g.Player.Angle))              // half ring, on you: roll
    .Add(2.6f, g => Obstacles.Pendulum(g.HazardRoot, iron, 32f, down, phase: 0f)));
StageKit.Breather(l, "Clear air");
StageKit.BossFight(l, 4, "The Spanlayer");
```

## Parts

Common to all: `parent` is `g.HazardRoot`; `speed` is depth a second (26 slow, 34 usual, 42 fast); angles are radians from
3 o'clock; distances are in ring radii, with the ship at 1. `phase` (0 to 1) is where a moving part is in its beat **as it
reaches the ring**, so you choose what the player meets.

| Part | What it is | Good for |
|---|---|---|
| `Span` | A straight chord, optionally turning or with a lane missing | bridges, girders, wires |
| `Crossed` | Two beams in a shallow X | guy wires, scissoring beams |
| `Pendulum` | A weighted beam hung from the wall | bells, lamps, chains |
| `Arm` | Stands clear, then falls across | barriers, masts, pillars, snapped cables |
| `Jaws` | Two faces closing on a groove that never shuts | rock jaws, lavafalls, bands |
| `Press` | Half the tunnel at a time, in turn | coin presses, broadsides |
| `Shutters` | A ring of doors, half always open | coral, springy caps, petals |
| `Gate` | A wall with one gap: still, turning, or ticking | bone gates, vertebrae, clocks |
| `Wheel` | Panes and a hub, some panes missing | glass wheels, punched cards |
| `Pulse` | A solid ring swelling outward, with one break | sound rings, calls |
| `Crossing` | A file of blocks or balls crossing on a line | wagons, crates, barges, trams, moons |
| `Circling` | Bodies circling the ring with one empty slot | queues, buoys, racers |
| `Columns` | Thrust from the wall one a beat, in the order given | tunes, shelves, tanks |
| `Block` | A half ring, or a slice | drifts, slabs, wreckage |
| `Patch.Slow`, `Patch.Slick` | The ring itself crawls, or slides on. Never kills | slow time, oil, ice |

Added to any `Obstacle`: `.Stay(seconds)` halts it in the ring, still moving; `.Blink(period)` makes it solid only part of
the beat, its edges showing where it will be; `.Breakable(hits)` lets shots break its parts; `.Dress((part, i) => ...)`
hangs your own models on each part (`bare: true` drops the plain body); `.From(z)` starts it at a thing in sight that threw
it. For a shape that isn't here, `Obstacle.Create(...)` takes your own `Bar`, `Slice` and `Ball` parts, each with a motion.

## Rules

- **Colours.** `Edge` means "this kills": keep it hot, and unlike anything harmless nearby. Lamps go from `Calm` to `Alarm`
  before a part moves or arrives.
- **A way through.** In a self-test each obstacle logs its widest gap on arrival, and an error if no ship fits. That is one
  obstacle alone: with several in flight, leave time between them. The roll takes 2.2 s to recharge, so don't demand two
  within that.
- **A beat shared by several.** Send them whole periods apart, with the same phase, and they move together.
- **Nothing pops in.** Everything starts at z 120, behind the veil. Use `.From` only for something thrown by what is already
  in sight.
- **Try it.** `-autoplay N -god` logs every death the autopilot would have had; add `-blind` to check that sitting still
  really is fatal.
