# Building a boss from the kit

A campaign boss is one class of 60 to 150 lines that inherits `KitBoss`. This page is enough to build a good one
without reading the kit. Finished ones to copy from: `Assets/Scripts/Bosses/Act01.cs` (Turnstile, Spanlayer, Plough).

## Steps
1. Read only your stage in `Assets/Resources/Story/campaign.json` (a short Python script; never the whole file):
   `body`, `signature`, `weakPoint` and `death` are the brief. Name and subtitle are shown for you.
2. Write the class in `Assets/Scripts/Bosses/ActNN.cs` (one file an act; `sealed`, one class a boss).
3. Register it in `Flow/ActNNA.cs` (stages 1-5 of the act) or `ActNNB.cs` (6-10), inside `RegisterBosses()`:
   `BossCatalog.Add<Turnstile>(2, "bar arms that ratchet round the ring in quarter turns");`
   The words are its signature. No two bosses may share them.
4. Build, fight it, look at it, tune it (last sections).

What every boss owes the player: a body recognised from its outline, with moving parts; one signature attack nobody
else has; a weak point that is plainly lit when it can be hurt; a change at half health; its own death.

## The space
- The ship flies the ring: radius 8 at z = 0. The boss sits at `Z` = 17, the camera at -16; the player looks along +Z,
  so the front of a thing is at negative z.
- Angles are radians, anticlockwise, 0 to the right, up is `PI / 2`. "Out" runs 0 (centre) to 1 (in line with the ring).
- `R` is the cone of fire's radius at the boss (6.6 units). Build the body in multiples of it: 0.8 R nearly fills the ring.
- `G.Player.Angle` is the ship. It flies at 4.6 rad/s; a barrel roll takes it to the far side in 0.6 s, then needs
  2.2 s to recharge. `RollGap` (3.1 s) is the least time between two attacks that each need a roll.

## What you write
| Member | Use |
|---|---|
| `Build()` | Shape, weak points, locks. **There must be a `Heart`**: only its death ends the fight. |
| `IEnumerator Round()` | One turn of the pattern, repeated until it dies. Read `Halved` here for harder numbers. |
| `IEnumerator Die()` | An ending below, or your own. Shots and hazards are already cleared. |
| `OnHalved()` | Once, on the hit that takes it to half: relight, recolour. |
| `IEnumerator HalfTime()` | Once, after the round it was halved in: a change to be watched. |
| `Pose(float dt)` | Every frame, dying included: turn gears, swing legs, slide plates. |
| `OnLit(Part, bool)` | A weak point opened or shut: sound, plate. |
| `OnPartDestroyed(Part)` | A rim weak point is gone: usually `CoreOpen = true`. |
| `Uptime`, `Grade` | Fight length; see Tuning. |
| `BodyDepth`, `Touches` | Half its thickness, and its true outline, when it flies through the ring. |

## Body parts (`on` is `Hull` or any node; all return Transforms you may move)
`Hull` turns with `Spin` (radians; `SpinSpeed` turns it for you), as do the weak points. `NewNode("Engine")` stays upright.

| Call | Makes |
|---|---|
| `Drum(on, sides, radius, depth, color, z, turn)` | many-sided disc |
| `Band(on, inner, outer, depth, color, glow, z, start, sweep)` | ring or part of one |
| `Slab(on, size, at, color, degrees, glow)` | box: the workhorse |
| `Ball(on, radius, at, color, glow, lumpy, seed)` | ball, or rock when lumpy |
| `Spokes(on, count, from, to, width, color, z, first, glow)` | bars from the centre |
| `Spikes(on, count, radius, length, thick, color, z, first)` | thorns, teeth (negative length points in) |
| `Studs(on, count, radius, size, color, z, glow)` | small lights in a circle |
| `Petals(on, count, radius, depth, color, z)`, `Fold(petals, radius, open)` | armour leaves and opening them |
| `Lamp(on, mesh, at)` | dark while its weak point is shut, bright while open |
| `WeakPoint(name, angle, half, share, color, outward, z, size)` | rim weak point |
| `Heart(name, share, color, radius, z)` | the core, with its lamp |
| `AddPiece(name, angle, outward, radius)`, `Mount(part, piece)` | a solid lump that can come away, and a weak point on it |

`Body.Radius` (world units) is what stops shots; it starts at 0.85 R. For any other mesh use `MeshKit.Child(on, name, mesh,
Look.Lit(color) or Look.Glow(color, strength), position, degrees)`. Joints: a bare `GameObject` with slabs under it.

## Locks: the weak-point rule
`Guard(lock, part, ...)` puts parts (the `Core` too) under a lock; keep the lock in a field. `Unguard(part)` removes it.

| Lock | Rule |
|---|---|
| `new Timed(open, shut)` / `new Timed(open)` then `.Show(s)`, `.Hide()` | on a clock / when an attack says so |
| `new Sequence(done)` | one part at a time in order; `done` runs after the last |
| `new Reflect()` with `ThrowOrb(lock, part, ShareFor(secondsBetween), angle)` | only its own orb, shot back, hurts it |
| `new Bait(window, reach)`, attack calls `.Land(angle, this)` | opens where its own blow lands |
| `new FarSide(window, half)`; turn the shield to `.Facing` | a guard that faces you; roll to get behind it |

A new rule is a nested `sealed class X : Lock`: `Open(part)` lights the lamp, `Accepts(part, angle, boss)` says which
angles count, `StandAt` tells the autopilot where to go. The Plough's `ThroughNotch` is five lines.
`Strike(part, share)` hurts a part by script.

## Moves (yield on them, or `StartCoroutine` beside an attack)
| Move | Use |
|---|---|
| `Glide(seconds, angle, outward, depth)`, `Home()` | slide somewhere; back to the middle |
| `OrbitRim(rate, seconds, outward)` | circle at its depth, reached from one side only |
| `Retreat(depth, seconds, hold)` | back off down the tunnel |
| `Charge(angle, outward, warn, seconds)` | straight through the ring: out 0 up the middle, 1 at a side |
| `RollRound(direction, turns, seconds)` | round the ring like a wheel |
| `Split(outward, seconds, stagger, swirl)`, `Join(seconds)` | pieces apart and together |
| `Wait(s)`, `Until(attack)`, `Warn()` | time, the end of an attack, the warning sound |

## Attacks (each warns, strikes and clears up by itself; several may overlap)
**Solid: kills even in a roll.**

| Call | What |
|---|---|
| `LayChord(angle, offset, color, warn, hold)` | girder across the ring; stops rolls into or out of the slice it cuts off |
| `LayChords(count, step, offset, color, every, keep)` | several, further round each time |
| `Walls(count, first, color, warn, hold, rate, half, hp, inner)` | standing or turning spokes; hp makes them breakable |
| `Cell(centre, halfRoom, rate, color, hold, warn, hp)` | two walls that march you round |
| `Clamp(at, color, halfJaw, close, warn, hold)` | jaws that shut on you: roll out |
| `Iris(groove, color, close, hold, grooves)` | shuts from outside; sit in a groove. Rolling into a `Cell`, `Clamp` or `Iris` is not yet proved in play |
| `BladeWall(notchHalf, speed, color, spin, notches)`, `Net(angle, hole, speed, color, spin)` | a wall thrown at you with a way through |
| `Column(angle, half, color, warn, hold, solid: true)` | a pillar down one slice |
| `Hurl(angle, color, radius, speed, rate, seconds, hp)` | tumbling lump; with a rate it rolls round the ring |
| `ThrowChords(angle, speed, spin, offsets)` | thrown girders. Not yet proved in play: check it if you use it |
| **Energy: a roll goes through** | |
| `Cone(from, half, rate, hold, color)`, `Slices(half, color, warn, hold, angles)` | swept light; slices that strike together |
| `Column(angle, half, color)` | beam down one slice |
| `Wire(a, b, alongRing, color)`, `WireThrough(color, warn, hold, points)` | lightning between marked posts |
| `Wave(color, travel, windUp, gapHalf, gaps)`, `Waves(count, every, color, gapAt, gapHalf)` | crown of shards; without gaps, roll in time |
| `PlantCharges(half, color, fuse, every, angles)` | mines that blow in order |
| `Seek(from, color, speed, turn, hp)`, `Hound(color, speed, seconds)` | homing shot that locks; fire that runs you down |
| `Minions(count, color, seconds, every, rate, hp, shotSpeed)`, `Brood(kind, count, every, spread)` | guards that wink, then fire; diving enemies |
| `AimedBurst(from, count, interval, speed)`, `RingVolley(count, gapDegrees, speed)`, `SpiralStream(shots, step, interval, speed)`, `SweepBeam(start, speed, telegraph, duration, half)` | plain fire |

**Harmless alone:** `Drag(rate, seconds, color)` and `Lean(low, rate, seconds, color)` push the ship into something else.

Mix two or three for filler, but the signature should be more than one call with new numbers: chain them (Spanlayer),
make the body itself the attack (Plough), or write a `Standing` (Turnstile's `RatchetArms`). A `Standing` needs `Covers(place,
hull, time)`, true where it is deadly (places in ring radii), and `Draw(dt)`; warning, killing and the autopilot follow
from those. Make it with `New<T>(parent, name, warn, hold, solid)` and hand it to `G.AddHazard`.

## Endings
`GoDark()` lights out one by one; `Implode()` sucked into the middle; `FallAway()` tips and drops; `FlyApart()` spins to
bits; `Shatter()` freezes and cracks; `Blast(size)` the last bang, to finish your own. Lead in with something of its own:
the Spanlayer steps back to admire its bridge before `FallAway`.

## Worked example
```csharp
/// <summary>Stage 2, cut down: arms march round the ring; after each turn the lantern lights and the plate opens.</summary>
public sealed class TollPost : KitBoss
{
    static readonly Color Iron = new Color(0.46f, 0.54f, 0.68f), Copper = new Color(1f, 0.42f, 0.12f), Go = new Color(0.05f, 0.9f, 0.2f);
    Transform gear, plate;
    Timed open;
    float slid;

    protected override float Uptime => 0.3f;       // open 4 s in about 12

    protected override void Build()
    {
        Slab(Hull, new Vector3(2f, R * 2f, 1.5f), new Vector3(0f, 0f, 0.6f), Iron);       // the post
        gear = NewNode("Gear");
        Drum(gear, 16, R * 0.34f, 1f, Iron, -0.4f);
        Spokes(gear, 4, R * 0.3f, R, 0.9f, Copper, -0.4f);
        Heart("Lock", 100, Go, R * 0.17f, -1.5f);
        Lamp(Core.T, MeshKit.Ico(0.75f, 1), new Vector3(0f, R + 1f, 1.7f));             // the lantern: a second lamp
        plate = Slab(Hull, new Vector3(R * 0.42f, R * 0.44f, 0.4f), Vector3.zero, Iron);
        Guard(open = new Timed(4f), Core);                                               // opens only on Show
    }

    protected override IEnumerator Round()
    {
        // Solid spokes, clockwise. Keep in your quarter. They come quicker once it is halved.
        yield return Until(Walls(4, G.Player.Angle + Mathf.PI / 4f, Copper, 1.2f, 5f, Halved ? -1.6f : -1f, inner: 0.8f));
        open.Show(4f);
        yield return Wait(0.7f);
        yield return AimedBurst(() => CentrePos, Halved ? 5 : 3, 0.15f, 15f);           // so you can't just sit there
        yield return Wait(3f);
    }

    protected override void OnHalved() => Studs(gear, 8, R * 0.28f, 0.3f, Look.Danger, -1f);

    protected override void Pose(float dt)
    {
        if (State == St.Dying) return;
        CoreOpen = open.Open(Core);
        gear.Rotate(0f, 0f, -40f * dt);
        slid = Mathf.MoveTowards(slid, CoreOpen ? 1f : 0f, dt * 4f);
        plate.localPosition = new Vector3(R * 0.45f * slid, 0f, -2.7f);
    }

    protected override IEnumerator Die() => FlyApart();
}
```

## Fairness
- Solid things warn for about a second or more (the kit holds its own calls to 0.95 s); your own `Standing` must as well.
- Always leave an answer: a place to be, or a roll that is certain to be charged. Never two rolls within `RollGap`.
- Never shut a ship in a slice behind chords and then strike all of that slice: it can't roll out.
- Nothing solid moves round the ring faster than about 3 rad/s, and it must give a sign before it starts.
- What is lit can be hurt, and nothing else is lit in the weak point's colour.
- Nothing pops in, no ring is drawn on the screen, and nothing shows where a roll will land.

## Tuning
Health in `Build` is only shares; the kit sets the total from the stage. Plasma (`-power 3`) should win in 25-45 s at stage 1,
rising to 40-75 s at stage 100. `Uptime` is the share of the fight in which hits land. Guess it from the pattern, run
one fight, read `boss down: NAME in 33.7s`, then set `new Uptime = old Uptime x wanted seconds / measured seconds`. A boss
with few openings moves in jumps of a whole round, so aim for the middle. `Grade` (0 to 1) places it in its range.

## Checking
`Build/Windows/StarGyre.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -bossOf N -god -logFile LOG` plus:

| Flags | Shows |
|---|---|
| `-power 3 -shots DIR -shotEvery 0.7 -quitAfter 62` | fight time and pictures: body, warning, attack, opening, half, death |
| `-power 1 -blind -quitAfter 34` | a pilot that doesn't dodge: the signature must log `would have died` |
| `-rollEvery 3` | rolls at bad moments |
| `-bossCheck` (alone, without `-bossOf`) | bosses and signatures used twice, stages with none |

`-god` spares the ship and logs `would have died: crash from X`; the dodging pilot should log none from your signature. X for a
ram is `BossRam`, for walls, chords and light `Standing`. Also look for `Exception`.

## Pitfalls
- **Keep `CoreOpen` equal to what the lock says**, as the example does. Always true, the health bar reads "core exposed" all fight.
- **Lit colours come out dark, glows come out white.** Body colours want a channel near 0.5 to 1; for a glow keep the weak
  channels near 0 (green `0.05, 0.9, 0.2`) and the strength under 2, or it washes out.
- **A weak point's node is turned to face the centre**: its +Y points inward, so build the housing toward -Y.
- **The heart's node doesn't turn** with `Spin`. Turn `Core.T` in `Pose` if it should. Put it in front of the body (z below the
  body's front face), or nobody sees it light.
- **A heart at the centre can be shot from anywhere.** To make where you stand matter, use a rim `WeakPoint` or a lock with `Accepts`.
- **The autopilot doesn't see plain shots** (`AimedBurst` and such), so those deaths in the log are not your signature's.
- **The blind pilot still flies to an open weak point.** If that is also the safe place, give one pass with nothing open.
- **An attack that sweeps the whole ring** leaves the autopilot nowhere to go: override `LaneAt` to give the moving safe place,
  and shorten `Threatens` (see `RatchetArms`).
- **A body that isn't round** needs `Touches`. If it turns as it charges, answer for the moment it arrives, not for now, and
  set `BodyDepth` to cover how far back its shape runs at the ring.
- **`Charge` takes about half its run again to get behind the camera.** Don't fold or shrink the body until then.
- **`Pose` also runs while it dies.** Return early if your ending moves the same parts.
