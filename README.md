# StarGyre

<!-- mindattic:showcase -->
[![Retro.StarGyre tour](https://mindattic.com/projects/retro-stargyre/shots/retro-stargyre-shot-00.jpg)](https://mindattic.com/projects/retro-stargyre/)
<!-- /mindattic:showcase -->

A tunnel orbit shooter in Unity 7. You fly around the rim of a 3D tunnel, fire into it at enemies spiralling
out of the vanishing point, and barrel-roll straight across the tunnel to escape. This build is a **feel check**:
three levels, each ending in a multi-part boss, to find out whether the controls and pacing feel right before
going further.

**Site:** https://mindattic.github.io/Retro.StarGyre/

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

## Controls

The same three moves on every device:

| | Orbit the ring | Fire (hold) | Barrel roll | Insert coin |
|---|---|---|---|---|
| **Phone** | hold the left or right half of the screen | automatic whenever something to shoot is on screen | **swipe across** the ring, away from where the ship sits | - |
| **Controller** | left stick or d-pad | RT | LT | Y |
| **Keyboard** | A / D (or arrows) | Enter | Space | Q |

The barrel roll throws the ship straight across the tunnel (3 o'clock lands at 9). You can't be hit during the
roll or for a moment after it, and then it needs a short cooldown (the ROLL bar on the HUD). A ghost of the ship
waits in the bracket on the far side of the ring, showing exactly where the roll will land; it flickers bright once
the roll is ready.

Insert a coin (Q, or Y on a controller) during a run for an extra ship, arcade style.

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
   Engine**, three shield generators, then a reactor with a telegraphed sweeping beam.

Sectors 4-15 ride a rail: no orbit guide and no ring-shaped walls, the world streams past and the rail bends.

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
   and dive, cranes that hang back and snipe, then two crews at once. Boss: a burning **oil tanker** lobbing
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
    while the frost flies in tight flocks. Boss: the **Rime Bloom**.
12. **Caldera** - the fastest, swoopiest ride: a lava sea under erupting volcanoes that rain bombs where their marks
    blink, building to volleys of three. Boss: **the Caldera**, a living volcano.
13. **Verdance** - down a gorge through an alien jungle: wasps swarming from every side, spore pods that burst into
    seeds, thorn walls narrowing to one turning gap. Boss: a monstrous bloom.
14. **Black Lab** - a secret research facility: machinery halls, specimen tanks and blinking security-laser gates
    that come on a beat, with sentries sniping between them. Boss: **the Warden**.
15. **Iron Citadel** - the labyrinth inside a vast battle station: twisting corridors and bulkheads with one or two
    doors, some slamming shut, guards between them, ending in a lockdown of narrow doors coming fast. Boss: the
    **Citadel Core**.

Each rail sector has a breather before its climax: the satellite trio, then a string of gold stars to shoot for
free points.

A bonus run between levels: shoot every gold star for a perfect bonus. Shooting the glowing centre satellite of a
trio upgrades your gun (single, twin, then twin and faster).

## Build and run

- `.\build.ps1` builds the Windows player to `Build\Windows\StarGyre.exe`.
- `.\build.ps1 -Target Android` builds a landscape APK to `Build\Android\StarGyre.apk`.
- `.\build.ps1 -Target Setup` only sets the project up.
- `run.bat` / `run.ps1` is the standard MindAttic run menu; `/release` deploys to `R:\Apps\Retro.StarGyre`.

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
low-poly and flat-shaded (`Art/MeshKit.cs`), and sound and music are synthesised (`Audio/AudioHub.cs`). Original
names, art and music throughout.

- `Core/` - tunnel coordinates, tuning, input (including `FlickDetector`), camera and juice.
- `Play/` - player ship, shots, enemies, hazards (asteroids, walls) and wave specs.
- `Bosses/` - the boss framework (`Boss.cs`) and the three bosses.
- `Flow/` - `Levels.cs` (level data as steps) and `Game.cs` (the director).
- `UI/` - HUD, menus and the flick tuner.

One idea holds it together. A shot fired from angle *a* travels the line from the ring to the vanishing point, so
anything placed on that cone at angle *a* is in the line of fire at any depth (`Tunnel.Point`).
