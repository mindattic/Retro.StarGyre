# Building a boss from the kit

A campaign boss is one class that inherits `KitBoss`. This page is enough to build a good one without reading the kit. **The one to copy is
`Plough` in `Assets/Scripts/Bosses/Act01.cs`** (stage 8). Older bosses, the Turnstile and Spanlayer beside it included, were made to a
lower bar: take their attacks as examples, not their bodies.

## The bar (owner's rule, 24 December 2026)
1. **It reads as what it is in one still frame**, with no name on screen. If a stranger would say "some boxes" or "a ball with sticks", it fails.
2. **Many segments in a real hierarchy**: big forms, then plates, ribs, housings and ducts on them, then bolts, teeth and lamps. No bare
   box, ball, cylinder or cone as a main form. The Plough is some 250 pieces after joining.
3. **Pieced together from existing meshes** (`Kitbash`, 295 parts in [BOSS_PARTS.md](BOSS_PARTS.md); `Fleet` for whole warships), with the one or
   two forms that name it made to measure (`Foundry`): the Plough's V, its blades.
4. **Jointed throughout**: everything that moves turns on a pivot where a joint would be, and something visible drives it.
5. **Moved like a professional would**: weight, anticipation, follow-through, overlap, an idle that is never still, a flinch when hit,
   damage that changes how it moves, a staged death. `Skeleton` does the springs; you choose the poses.

## Steps
1. Read only your stage in `Assets/Resources/Story/campaign.json` (a short Python script; never the whole file):
   `body`, `signature`, `weakPoint` and `death` are the brief. Name and subtitle are shown for you.
2. Decide the outline first: which real thing is it, and which three shapes make people see that? Then pick parts from BOSS_PARTS.md.
3. Write the class in `Assets/Scripts/Bosses/ActNN.cs` (one file an act; `sealed`, one class a boss).
4. Register it in `Flow/ActNNA.cs` (stages 1-5 of the act) or `ActNNB.cs` (6-10), inside `RegisterBosses()`:
   `BossCatalog.Add<Turnstile>(2, "bar arms that ratchet round the ring in quarter turns");`
   The words are its signature. No two bosses may share them.
5. Build, look at it in the viewer (below) until it meets the bar, then fight it and tune it (last sections).

What every boss owes the player: one signature attack nobody else has; a weak point that is plainly lit when it can be hurt; a change at
half health; its own death.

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
| `Build()` | Shape, joints, weak points, locks. **There must be a `Heart`**: only its death ends the fight. |
| `IEnumerator Round()` | One turn of the pattern, repeated until it dies. Read `Halved` here for harder numbers. |
| `IEnumerator Die()` | An ending below, or your own. Shots and hazards are already cleared. |
| `OnHalved()` | Once, on the hit that takes it to half: relight, recolour. |
| `IEnumerator HalfTime()` | Once, after the round it was halved in: a change to be watched. |
| `Pose(float dt)` | Every frame, dying included: say where each joint should be. |
| `OnHurt(float share)` | It lost this share of its health; its joints have jolted already. |
| `OnLit(Part, bool)` | A weak point opened or shut: sound, plate. |
| `OnPartDestroyed(Part)` | A rim weak point is gone: usually `CoreOpen = true`. |
| `Uptime`, `Grade` | Fight length; see Tuning. |
| `BodyDepth`, `Touches` | Half its thickness, and its true outline, when it flies through the ring. |

## Making the body

### Parts: `Kitbash`
```csharp
Kitbash.Of("Bridge_Cockpit")            // a name from BOSS_PARTS.md
    .Fill(5f, 2.5f, 3f)                 // or Fit(longest), Wide(x), Tall(y), Deep(z), which keep its proportions; Pull stretches first
    .Pivot(0f, -1f, 0f)                 // its origin: -1 to 1 across its box. Put it where the joint is
    .Mirror(left)                       // left hand for right
    .Cut(Vector3.up, 0f)                // keep what is beyond a plane, wound closed; twice at most
    .Paint(Livery.Grey, tint, 0f)       // its own paint, tinted; last number lights its windows. Or .Coat(anyMaterial)
    .Put(on, at, degrees);              // makes it; unscaled, so more can be hung on it
```
- `Kitbash.Loose(name, on, length, livery, tint)` takes a part to bits where its mesh isn't joined (an insect's wings and legs, the grabs'
  fingers): the body comes first, the others hang on it with their origins where they meet it, ready for `Bones.Bend`.
- `Kitbash.Join(node, keep...)` welds what never moves against a node into one mesh a material. Do it last, on each moving body.
- Parts are painted to a high shine of detail: turn their own lights off (0) unless the colour suits yours, or a cab grows blue eyes.

### Made to measure: `Foundry`
`Sheet` (bent plate from a function of u and v: blades, shells, jaws, wing cases), `Hull` (a body with cut corners over a row of ribs), `Lathe` (turned
round z: wheels, nozzles, knuckles), `Rod` (bent bar; end 0 makes a claw or horn), `Merge` (several as one). The first argument is a key: one key, one
shape. Cover them with `Skins.Of(Surface..., colour, tile)`; start at 0.3 to 0.6 of the colour you want, pale steel at 0.27.

### Small stuff and weak points
`Hull` turns with `Spin` (radians; `SpinSpeed` turns it for you), as do the weak points. `NewNode("Engine")` stays upright. The old one-call shapes are for
detail only: `Drum`, `Band`, `Slab`, `Ball`, `Spokes`, `Spikes`, `Studs`, `Petals` and `Fold`.

| Call | Makes |
|---|---|
| `Heart(name, share, color, radius, z)` | the core, with its lamp. **There must be one** |
| `WeakPoint(name, angle, half, share, color, outward, z, size)` | a weak point on the rim |
| `Lamp(on, mesh, at)` | dark while its weak point is shut, bright while open; it must be under the weak point's `T` |
| `AddPiece(name, angle, outward, radius)`, `Mount(part, piece)` | a solid lump that can come away, and a weak point on it |
| `Ride(part, node)`, `Ride(piece, node)` | from now on it is wherever that joint is: an eye in a moving head, a fist that stops shots |

`Body.Radius` (world units) is what stops shots; it starts at 0.85 R. **What is seen must match what kills and what stops shots**: size `Body.Radius` to the
middle, put a riding piece on every limb thick enough to hide behind, and override `Touches` if it flies through the ring in any shape but round.

## Making it move: `Bones`

Make joints in `Build`, say where they should be in `Pose`; springs do the rest, after `Pose`. Bones and barrels run along their node's +z. Degrees, and
`hz` is how fast it answers (0.6 a crane, 2 an arm, 6 a latch), `damp` how soon it settles (0.2 rattles, 0.5 heavy metal, 1 never overshoots).

| Joint | Make | Drive |
|---|---|---|
| Body that wallows | `Bones.Hang(node, hz, damp)` | `Shift`, `Lean`, `Kick`; `Breath` and `Roll` are its idle |
| Hinge: lid, jaw, flap, blade | `Bones.Bend(node, axis, min, max, hz, damp)` | `Aim`, `Kick`; bangs against its stops |
| Neck, tail, tentacle | `Bones.String(links, hz, damp, drag)` | `Bend` (curl), `Swim`/`Beats`/`Waves` (a wave), `Reach(place, how)`, `Crack` |
| Arm or leg | `Bones.Arm(upper, lower, hand)` | `Reach` (where the hand goes, in the shoulder's parent's space), `Elbow`, `Wrist` |
| Gun, lamp, eye | `Bones.Gun(mount, barrel, yaw, up, down, rate)` | `Track(world)`, `Fire(kick)`, `Rest()`, `OnMark` |
| Hydraulic ram | `Bones.Push(barrel, rod)` | nothing: the two always point at each other. Add them last |

- **A blow** is a `Skeleton.Beat(windUp, strike, hold, recover)`: `Go()`, `Tick(dt)`, then pose every joint in it from `beat.Mix(rest, drawn, struck)`. It draws back
  slowly, goes in a tenth of a second and overshoots. Wait for `Landed`, then launch the shot. Nothing should leave a boss without something throwing it.
- **Overlap**: give neighbours the same wave a little later each (`Mathf.Sin(t * 1.6f - k * 0.55f)`), or start them one after another.
- **Being hit** jolts every joint by itself. `OnHurt(share)` is there for more. `Bones.Jolt(1.5f)` for a big one.
- **Damage**: past 40% gone, joints slow and stutter by themselves. In `OnHalved` make some `Limp` (with a `Droop`), so the fight looks different.
- **Death**: make joints `Limp` one at a time, `Bones.Shed(node, velocity)` for what comes off, then an ending.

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

## Worked example: the Plough
Brief: "one huge V-shaped blade scored by impacts, with a furnace and exhaust stacks behind", filling the ring but for one notch. It was a flat plate with a
yellow triangle. In `Act01.cs`, in the order to read it:

1. **Outline**: a snowplough. V blade low in front, cab and lamps over it, stacks on top. `BuildEngine` pieces hull, boiler, cab, tracks and stacks
   from parts and joins what doesn't move; `BuildProw` makes the V from `Foundry.Sheet`, with stripes, ribs, bolts, scores and teeth laid on the same curve.
2. **The signature gets a mechanism.** The old one scaled a plate up. Now fourteen blades ride a slewing ring, carried folded at the sides; `Spread` sends each
   to its place, rams run them out, and they lock with a clang (`PoseWall`). The gap is where no blade goes.
3. **Attacks get a cause**: rocks used to appear. `Throw` winds an arm up on a `Beat` with the rock in its claws and calls `Hurl` when it lands.
4. **Everything answers everything**: the lunge `Beat` rears the frame, lifts the V, opens its boards, ducks the cab and speeds the tracks, each on its own spring.
5. **Idle**: breathing frame, chattering teeth, blades rippling in turn, claws flexing, lamps following you, flaps knocked open by each puff.
6. **Half health** (`OnHalved`): the left arm hangs dead, so only the right one throws; a stack falls over, a lamp dies, the engine lists and misfires.
7. **Death** (`Die`): it tries to open the wall again, the blades buckle one by one, stacks topple, pieces shear off, it noses down into the ground and blows.
8. **Fair**: `Touches` is the same wall less the notch, and while the wall is out the frame stops rolling, so the gap is where it looks to be.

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

## Looking at it: the viewer
`StarGyre.exe -screen-width 640 -screen-height 480 -screen-fullscreen 0 -god -shots DIR -shotEvery 99999 -bossView 8 -logFile LOG` shows a boss close up with no stage and
puts it through idle, attack, hit, half health and death, saving pictures in order (`DIR/008-2-attack-07.jpg`), then quits; about 15 s a boss. `-bossView 2,4,8` or `all`;
`-viewEvery 0.2` for closer frames, `-viewFor 12` to see more of its pattern, `-viewTurn 0` to stay in front, `-viewFar 18` nearer, `-plainParts` for the body without the
licensed parts: check that too. Lay the frames out as a sheet and ask what a stranger would call it. How the bosses stand today is in [BOSS_AUDIT.md](BOSS_AUDIT.md).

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
- **What rides a joint is one frame behind it.** Too little to see, but don't snap a limb across the screen.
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
