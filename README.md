# Star Gyre

<!-- mindattic:showcase -->
[![StarGyre.Game tour](https://mindattic.com/projects/stargyre-game/shots/stargyre-game-shot-00.jpg)](https://mindattic.com/projects/stargyre-game/)
<!-- /mindattic:showcase -->

A tunnel orbit shooter in Unity 7. You fly around the rim of a 3D tunnel, fire into it at enemies spiralling
out of the vanishing point, and barrel-roll straight across the tunnel to escape. Twenty handmade sectors, each
built round its own idea and ending in a multi-part boss.

**Site:** https://mindattic.github.io/StarGyre.Game/

![The Gate Engine sweeping its beam around the ring](docs/img/gate-engine-beam-00.jpg)

## Screenshots

Captured from the Windows build by the self-test autopilot (see below).

| | |
|---|---|
| ![Relay Warden with its four pods](docs/img/relay-warden-00.jpg) | ![Relay Warden with its core exposed](docs/img/relay-warden-core-00.jpg) |
| Sector 1: the **Relay Warden** turns its four turret pods on you | ...then opens its armour once the pods are gone |
| ![A half-ring barrier](docs/img/half-ring-barrier-00.jpg) | ![The Hollow Maw's ring volley](docs/img/hollow-maw-volley-00.jpg) |
| Sector 2: a half-ring barrier, rolled across to the open side | The **Hollow Maw** fires a ring of shots with one gap |
| ![A bulkhead with one window](docs/img/bulkhead-window-00.jpg) | ![The Gate Engine's volley](docs/img/gate-engine-volley-00.jpg) |
| Sector 3: a bulkhead closing down to one window | The **Gate Engine** behind its shield generators |
| ![The bonus run](docs/img/bonus-run-00.jpg) | ![The title screen](docs/img/title-00.jpg) |
| The bonus run between sectors | Title and sector select |
| ![A spinning door](docs/img/cogworks-door-00.jpg) | ![A corridor](docs/img/neon-mile-corridor-00.jpg) |
| Sector 16: a spinning door in **the Cogworks** | Sector 17: a corridor on the **Neon Mile** |
| ![Racers and Enforcers](docs/img/neon-mile-wave-00.jpg) | ![The black hole](docs/img/event-horizon-00.jpg) |
| Racers and Enforcers over the street | Sector 20: **Event Horizon** |

## Controls

The same three moves on every device:

| | Orbit the ring | Fire (hold) | Barrel roll | Insert coin |
|---|---|---|---|---|
| **Phone** | hold the left or right half of the screen | automatic whenever something to shoot is on screen | **swipe across** the ring, away from where the ship sits | - |
| **Controller** | left stick or d-pad | RT | LT | Y |
| **Keyboard** | A / D (or arrows) | Enter | Space | Q |

The barrel roll throws the ship straight across the tunnel, tumbling as it goes: 3 o'clock lands at 9. Nothing marks
where that is - judging it is the skill. Shots, beams and lightning miss you during the roll and for a moment after,
but **solid things don't**: roll into a bar and you're gone. Then it recharges, on the ROLL bar at the bottom left; it
chimes when it is ready.

There is no ring on the screen. Your engines scorch the circle as you fly it and the burn cools away behind you, so
the orbit is only suggested by where you have just been.

**If you can run into it, it kills you**: walls, bars, spinning doors, corridor walls, rocks and enemies, whatever they
are doing. Bars, doors and corridor walls have a bright glowing edge; scenery is dim and stays
outside the ring. Only the shield you respawn with lets you through.

**Three golden rings** are hidden in the campaign, in sectors 5, 11 and 19, one chance at each, and each is worth an
extra ship. A ring comes down the very middle of the tunnel, so only a barrel roll can go through it: sit in line with
its lights and time the roll to meet it. The first holds still, the second turns, and the third turns faster between two
girders that kill you if you're off the line. The first two are counted in by three notes - roll on the fourth beat.

![The third ring](docs/img/life-ring-00.jpg)

Shoot capsules to upgrade the gun: laser, twin laser, then **plasma**, big balls that leave left and right in turn down
two lines and do over one and a half times the twin's damage.

Insert a coin (Q, or Y on a controller) during a run for an extra ship, arcade style.

**Sector select** (Tab, or Y on a controller) has a page for each act of the campaign: Page Up / Page Down, LB / RB, the
mouse wheel, or the act numbers turn the page. Every sector is open from the start; the pages mark the ones you have
cleared, your best score in each, and which is next. **Continue** on the title goes on from there. Progress and the hi
score are saved on the device.

Pause with Esc or Start, or the II button on a phone. **Flick tuner:** F1, Select, a three-finger tap, or the button
on the title and pause screens. It graphs the accelerometer against the flick threshold and lets you tune every
feel number live. Changes are saved on the device.

## Levels

Sectors 1-3 play in open space around the orbit:

1. **Outer Relay** - open space; teaches orbiting, shooting, the satellite trio and the roll. Boss: **Relay Warden**,
   four turret pods around an armoured core.
2. **Shard Drift** - asteroid runs and half-ring barriers you roll across. Boss: **Hollow Maw**, a tunnel creature
   whose jaw opens to expose its throat; it lunges and looses bat swarms.
3. **Furnace Gate** - closing bulkheads with windows at 3, 9 and 12 o'clock, then moving ones. Boss: **Gate
   Engine**, three shield generators, then a reactor with a telegraphed sweeping beam. Between the bulkheads,
   spinning blast doors.

Sectors 4-20 ride a rail: the world streams past and the rail bends.

4. **Glass Front** - a roller-coaster ride through crystal asteroids that break apart into pieces you steer
   through, while two rival empires fight a battle all around you: sparse crystals, weavers among them, then a
   shard storm. Boss: **Relay Warden**.
5. **Tidefall** - descend to an ocean planet, skim the sea, plunge into a tube and fight on under the water among
   alien whales and angler fish, whose lantern shots come slow but thick among coral shards. Boss: the **Great
   Mouth**, which swallows you.
6. **Long Gut** - inside the sea eel: germs, bugs and leeches, fat blockages to find a way through - still, then
   creeping, then with germs swarming through them, then the gut clenching. Boss: the **Gut Louse**, whose planted
   legs you stay between; beating it throws you back out and up out of the sea.
7. **Rig Field** - over the sea into a field of oil platforms and their construction crews: pincer crews that rush
   and dive, loose girders tumbling across the way, cranes that hang back and snipe, then two crews at once. Boss: a burning **oil tanker** lobbing
   cannonballs and flaming drums; then you rocket up through its smoke into space.
8. **Ship Graveyard** - the wreckage of the Glass Front war, dead turrets still firing from the back, jams of wreck
   to squeeze through that close and turn as they come. Boss: the **Wrecker**, a many-armed salvage robot, open only
   while its claw flashes before it grabs.
9. **Dreaming Nebula** - a psychedelic cloud: lights flash unseen in the fog, ribbons of light come close to look
   at you, and an endless space worm dives across your path, faster each time; shoot open its carapace's flashing
   spots. Boss: the worm's mosquito-faced **head**, poking in from the fog.
10. **Deep Hollow** - a winding cavern lit by crystals, its roof and floor coming down in rockfalls until the whole
   cavern collapses. Boss: **Hollow Maw**.
11. **Frostfall** - low over an ice planet: a frozen sea, spires and aurora; shard fields thicken into a blizzard
    while the frost flies in tight flocks. Boss: **Rimeclaw**.
12. **Caldera** - the fastest, swoopiest ride: a lava sea under erupting volcanoes that rain bombs where their marks
    blink, building to volleys of three. Boss: **Pyroclast**, the behemoth inside one.
13. **Verdance** - down a gorge through an alien jungle: wasps swarming from every side, spore pods that burst into
    seeds, thorn walls narrowing to one turning gap. Boss: a monstrous bloom.
14. **Black Lab** - a secret research facility: machinery halls, specimen tanks and blinking security-laser gates
    that come on a beat, with sentries sniping between them, and spinning doors in the lockdown. Boss: **the Warden**.
15. **Iron Citadel** - the labyrinth inside a vast battle station: twisting corridors and bulkheads with one or two
    doors, some slamming shut, a service corridor you fly down between solid walls, guards, and a lockdown of narrow
    doors coming fast. Boss: the **Citadel Core**.
16. **The Cogworks** - inside a clock the size of a moon: spinning doors, slow and single, then winding up against each
    other, then at the stroke of twelve all at once. Boss: **the Reckoner**, a command station that throws more of them.
17. **Neon Mile** - flat out down a night city's street. The lane bends, splits in two and dead-ends, and the only way
    on is a roll to the other lane. Boss: the **Highway King**, a police dreadnought.
18. **Stormwall** - down a hurricane's throat: lightning flickers on a slice of the ring and then falls there, and the
    wind drags you round into the next one. Boss: the **Thunderhead**.
19. **Prism Halls** - a kaleidoscope: turning frames of bars, and Mirrors that throw your shots back. Boss: the
    **Hexarch**, a six-winged warship that does everything six times round.
20. **Event Horizon** - the fall into a black hole that grows as you fly: its pull, and everything else so far. Boss:
    **the Stargyre**.

Each rail sector has a breather before its climax: the satellite trio, then a string of gold stars to shoot for
free points.

A bonus run between levels: shoot every gold star for a perfect bonus. Shooting the glowing centre satellite of a
trio upgrades your gun (single, twin, then twin and faster).

## Build and run

- `.\build.ps1` builds the Windows player to `Build\Windows\StarGyre.exe`.
- `.\build.ps1 -Target Android` builds a landscape APK to `Build\Android\StarGyre.apk`.
- `.\build.ps1 -Target Setup` only sets the project up.
- `run.bat` / `run.ps1` is the standard MindAttic run menu; `/release` deploys to `R:\Apps\StarGyre.Game`.

On the title screen, **SECTOR SELECT** (or Tab, or Y on a controller) opens a grid of every sector to jump
straight to; keys 1 to 9 and 0 (for 10) also start at that level. F2 skips the current step of a level (wave, walls, boss).

### Self-test run

The player runs unattended for checking a build:

```
StarGyre.exe -autoplay 2 -god -shots C:\temp\shots -shotEvery 4 -quitAfter 90
```

The autopilot orbits toward targets, fires, and rolls out of walls. `-timeScale 2` runs it faster.

## How it's made

Everything is built in code at start-up: the scene is empty, and `Boot.cs` creates the game. Meshes are generated
low-poly and flat-shaded (`Art/MeshKit.cs`), and sound and music are synthesised (`Audio/AudioHub.cs`). Enemies are
animated sprites with a few turning polygons round them (`Play/EnemyArt.cs`); `tools/make_sprites.py` draws the
atlas. Original names, art and music throughout. The lettering is Audiowide and Rajdhani, both under the SIL Open Font
License (`Assets/Resources/Fonts`).

The ocean's waves are adapted from [FFT-Ocean](https://github.com/gasgiant/FFT-Ocean), copyright 2020 Ivan Pensionerov, under
the MIT licence (`Assets/Resources/Shaders/Water/LICENSE-FFT-Ocean.txt`). The fluid round the ship is adapted from
[StableFluids](https://github.com/keijiro/StableFluids) by Keijiro Takahashi, released under the Unlicense.

- `Core/` - tunnel coordinates, tuning, input (including `FlickDetector`), camera and juice.
- `Play/` - player ship, shots, enemies, hazards (rocks, walls, bars, corridors, lightning) and wave specs.
- `Bosses/` - the boss framework (`Boss.cs`) and the bosses.
- `Flow/` - `Levels.cs` and `FrontierLevels.cs` (level data as steps) and `Game.cs` (the director).
- `UI/` - HUD, menus and the flick tuner.

One idea holds it together. A shot fired from angle *a* travels the line from the ring to the vanishing point, so
anything placed on that cone at angle *a* is in the line of fire at any depth (`Tunnel.Point`).
