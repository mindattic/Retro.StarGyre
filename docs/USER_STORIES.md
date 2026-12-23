---
codex: 1
project: Retro.StarGyre
code: RSG
layer: stories
status: living
updated: 2026-12-16
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# Retro.StarGyre — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| RSG-T1 | 2026-12-16 | docs | closed | Start the permanent ticket log in the ticket database | — |
| RSG-T2 | 2026-12-16 | feature | open | A playable StarGyre slice (3 levels, 3 multi-part bosses) on phone, controller and keyboard, to check the orbit-shooter feel is right | plan 2026-12-16 |
| RSG-T3 | 2026-12-16 | feature | closed | Unity 7 project with URP and the Input System, and build/run scripts for Windows and Android | parts and membrane closed |
| RSG-T4 | 2026-12-16 | feature | closed | Unity 7000.0.0b1 project: URP pipeline made by an editor script, Input System on, one bootstrap scene, landscape orientation | d18369e; self-test runs 2026-12-16 |
| RSG-T5 | 2026-12-16 | feature | closed | build.ps1 (Windows, Android APK), run.ps1/run.bat from the shared template so /release deploys to R:\Apps\Retro.StarGyre | 61beee7; self-test runs 2026-12-16 |
| RSG-T6 | 2026-12-16 | feature | open | Orbit-ring movement, shooting and the cross-tunnel barrel roll, the same on phone, controller and keyboard | plan 2026-12-16 |
| RSG-T7 | 2026-12-16 | feature | closed | 3D tunnel down Z: the ship keeps one angle on the ring at Z=0, faces the centre, with eased orbit speed | edb9e9d; self-test runs 2026-12-16 |
| RSG-T8 | 2026-12-16 | feature | closed | One input layer: left-half touch slide, left stick/d-pad, A/D rotate; RT/Enter/fire button shoot (hold = auto); LT/Space/roll button/phone flick barrel roll | 98e289b; self-test runs 2026-12-16 |
| RSG-T9 | 2026-12-16 | feature | closed | Barrel roll throws the ship across the diameter (3 to 9 o'clock) with a 720-degree spin, brief invulnerability and a cooldown | 560689e; self-test runs 2026-12-16 |
| RSG-T10 | 2026-12-16 | feature | closed | Accelerometer flick detection triggers the roll; threshold, direction filter and cooldown are settings, with a live debug overlay for tuning | e10e33d; self-test runs 2026-12-16 |
| RSG-T11 | 2026-12-16 | feature | closed | Twin shots fly from the ship toward the vanishing point; a powered-up gun from the satellite trio | 442fa85; self-test runs 2026-12-16 |
| RSG-T12 | 2026-12-16 | feature | closed | Bloom, trauma screen shake, hit-stop, warp-streak starfield, damage flash | d8bceb9; self-test runs 2026-12-16 |
| RSG-T13 | 2026-12-16 | feature | closed | Enemies that spiral out of the centre into formation, run by level data | parts and membrane closed |
| RSG-T14 | 2026-12-16 | feature | closed | 4 enemy types on polar spiral paths from the vanishing point into a ring formation; one shoots, they dive at the player | a6117e1; self-test runs 2026-12-16 |
| RSG-T15 | 2026-12-16 | feature | closed | Level data: wave list, theme (colours, fog, starfield speed), music and boss; a runner plays them in order | 5b1864f; self-test runs 2026-12-16 |
| RSG-T16 | 2026-12-16 | feature | closed | A trio of satellites whose centre unit, when shot, upgrades the player's gun | a6117e1 5b1864f 4d4b741; self-test runs 2026-12-16 |
| RSG-T17 | 2026-12-16 | feature | closed | Three multi-part bosses with weak points, phases and telegraphed attacks | parts and membrane closed |
| RSG-T18 | 2026-12-16 | feature | closed | Boss state machine (intro, outer defences, core exposed, dying), destructible sub-parts, attack patterns: aimed burst, ring volley with a safe gap, spiral stream, sweeping beam | 18bb6c0; self-test runs 2026-12-16 |
| RSG-T19 | 2026-12-16 | feature | closed | Level 1 boss: 4 turret pods around a core; aimed bursts and a ring volley with one safe gap | eced5c1; self-test runs 2026-12-16 |
| RSG-T20 | 2026-12-16 | feature | closed | Level 2 boss: a cave creature whose jaw opens to expose its core; spiral stream attack | 5e503f4; self-test runs 2026-12-16 |
| RSG-T21 | 2026-12-16 | feature | closed | Level 3 boss: shield generators, then a sweeping beam, then core exposure, with a chain-explosion death | 91eb39a; self-test runs 2026-12-16 |
| RSG-T22 | 2026-12-16 | feature | closed | Three levels, bonus rounds and the screens that tie them together | parts and membrane closed |
| RSG-T23 | 2026-12-16 | feature | closed | Open-space level that teaches orbit and shooting, ending at the Relay Warden | 4d4b741; self-test runs 2026-12-16 |
| RSG-T24 | 2026-12-16 | feature | closed | Asteroid field with half-ring barriers you must barrel-roll across, ending at the Hollow Maw | 4d4b741 5b1864f; self-test runs 2026-12-16 |
| RSG-T25 | 2026-12-16 | feature | closed | Closing bulkheads with a moving safe window, ending at the Gate Engine | 4d4b741 5b1864f; self-test runs 2026-12-16 |
| RSG-T26 | 2026-12-16 | feature | closed | Short no-damage bonus round between levels | 5b1864f; self-test runs 2026-12-16 |
| RSG-T27 | 2026-12-16 | feature | closed | Title, level intro, HUD (score, lives, roll cooldown, touch buttons), game over and level-clear screens | ee7c8f7; self-test runs 2026-12-16 |
| RSG-T28 | 2026-12-16 | feature | open | Original low-poly look and synth sound, all made in code | plan 2026-12-16 |
| RSG-T29 | 2026-12-16 | feature | closed | Flat-shaded meshes with emissive trim for the ship, enemies, bosses and hazards, generated in code | cf60d38; self-test runs 2026-12-16 |
| RSG-T30 | 2026-12-16 | feature | closed | Generated SFX and an original synth loop per level | 9421234; self-test runs 2026-12-16 |
| RSG-T31 | 2026-12-16 | feature | open | Builds Ryan can play to judge the feel | plan 2026-12-16 |
| RSG-T32 | 2026-12-16 | feature | closed | Windows player built and deployed with /release | ffce70e; Windows build + /release (run.ps1 -Redeploy) to R:\Apps\Retro.StarGyre, deployed copy boots to the title |
| RSG-T33 | 2026-12-16 | feature | closed | Landscape Android APK for testing the touch controls and flick on a phone | build.ps1 -Target Android -> Build\Android\StarGyre.apk (36 MB, ARM64 IL2CPP, landscape); not yet installed on a phone |
| RSG-T34 | 2026-12-16 | feature | closed | Project setup works as one: wire its stories together and prove the feature's acceptance end to end | Windows player, Android APK and /release all build from a clean checkout of the set-up project |
| RSG-T35 | 2026-12-16 | feature | open | Core feel works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSG-T36 | 2026-12-16 | feature | closed | Enemies and waves works as one: wire its stories together and prove the feature's acceptance end to end | self-test Windows runs 2026-12-16: invincible run from level 1 cleared all 3 levels, bonus runs and bosses to Victory; mortal runs on levels 2 and 3 ended in GameOver; no exceptions after the Shots.Tick fix |
| RSG-T37 | 2026-12-16 | feature | closed | Bosses works as one: wire its stories together and prove the feature's acceptance end to end | self-test Windows runs 2026-12-16: invincible run from level 1 cleared all 3 levels, bonus runs and bosses to Victory; mortal runs on levels 2 and 3 ended in GameOver; no exceptions after the Shots.Tick fix |
| RSG-T38 | 2026-12-16 | feature | closed | Levels and flow works as one: wire its stories together and prove the feature's acceptance end to end | self-test Windows runs 2026-12-16: invincible run from level 1 cleared all 3 levels, bonus runs and bosses to Victory; mortal runs on levels 2 and 3 ended in GameOver; no exceptions after the Shots.Tick fix |
| RSG-T39 | 2026-12-16 | feature | open | Art and sound works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSG-T40 | 2026-12-16 | feature | open | Proof builds works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSG-T41 | 2026-12-17 | docs | closed | Gameplay screenshots of every level, boss and the bonus run, captured from the real build with the self-test autopilot, for the README and the site | cdd084e; 12 frames in docs/img from 3 autopilot runs |
| RSG-T42 | 2026-12-17 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RSG-T43 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | parts and membrane closed |
| RSG-T44 | 2026-12-17 | docs | closed | GitHub Pages site for StarGyre (docs/ on main): what the game is, controls for phone, controller and keyboard, the three sectors and bosses, screenshots, how to build | site commit before 0fbc35c; live at https://mindattic.github.io/Retro.StarGyre/ (Pages build: built, page/css/images 200) |
| RSG-T45 | 2026-12-17 | feature | closed | Intake works as one: wire its stories together and prove the feature's acceptance end to end | live site shows the README's screenshots: page, css, images all 200 on mindattic.github.io/Retro.StarGyre |
| RSG-T46 | 2026-12-17 | feature | open | Enemy visuals experiment: replace the flat low-poly enemy meshes with real ship art - prebuilt 3D ships from SpaceGod/StarGod and depth-scaled sprites (free starship sprite packs gathered into R:\Assets) - and compare a mix of both in the tunnel | — |
| RSG-T47 | 2026-12-17 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RSG-T48 | 2026-12-17 | chore | open | Collect every free spaceship sprite pack into R:\Assets (itch.io free/tag-spaceship/tag-sprites, opengameart 2d-spaceships), each pack in its own folder with its source page, author and licence | — |
| RSG-T49 | 2026-12-17 | feature | closed | Open space: drop the tunnel's corridor rings so every sector plays in open space (starfield only), as the owner asked - no circular corridors | 4b516a5; open-space screenshots in scratchpad caps\open |
| RSG-T50 | 2026-12-17 | feature | closed | App icon in assets (icon.ico, icon.png, icon-1024.png), drawn by MindAttic.Agency shared/make-app-icon.ps1; part of MAT-T703 | 6c7eb24 |
| RSG-T51 | 2026-12-17 | feature | closed | Player icon set to Assets/icon-1024.png (Player Settings > Icon, every Standalone size), so the built game stops showing Unity's default icon; part of MAT-T703 | f7b0941 |
| RSG-T52 | 2026-12-17 | feature | closed | Rail sectors: three new sectors (4-6) that fly a curving rail through open space, an asteroid field and a cavern, with drifting dust and passing rocks instead of concentric rings or ring-shaped walls; sectors 1-3 unchanged, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T53 | 2026-12-17 | feature | closed | Phone controls as the owner asked: hold the left or right half of the screen to orbit one way or the other, swipe across toward the far side of the ring to barrel roll (flick removed on phone), and fire automatically whenever an enemy is on screen | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T54 | 2026-12-17 | fix | closed | Gates and wedges (barriers, bulkheads) visibly pop in: spawn them further out and fade them in from black to their colour, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T55 | 2026-12-17 | fix | closed | Barrel roll: the ship's spin is too quick; slow the spin a little while keeping the cross-tunnel motion and its timing as they are, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T56 | 2026-12-17 | feature | closed | Sector 4 as a VR-style roller-coaster ride: a steep, swooping rail through crystalline asteroids that break apart into shards you must dodge, while two rival space empires (neither of them you) fight a big battle all around - fleets, capital ships, laser fire, explosions - as scenery the player rides through | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T57 | 2026-12-17 | feature | closed | Sector 5 as a ride down to an ocean planet: descend toward it, skim just above the water, plunge into a tube and go under, flying on underwater among alien whales and other sea life, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T58 | 2026-12-17 | feature | closed | Tidefall underwater fight: alien whale and angler fish enemies, and the boss at its end, a giant mouth (the sea eel's) that swallows you when the fight ends, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T59 | 2026-12-17 | feature | closed | Sector 6 inside the sea eel's gut: fleshy intestine walls (no concentric rings), germ, bug and parasite enemies, and fatty blockages to dodge around and steer through, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T60 | 2026-12-17 | feature | closed | The gut's boss: a parasite crawling along the wall on many segmented legs - stay in the gaps between its legs until it lifts them for a piercing strike, kill all its weak spots; then you are thrown backwards through the gut, out through the giant mouth and up out of the water, spun round to fly on over the sea | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T61 | 2026-12-17 | feature | closed | Sector 7 on the sea surface heading into a vast field of oil platforms, attacked by construction-themed enemies with pincers, claws and cranes, as the owner asked | 4d82b4c; Windows build green; autoplay screenshots of sectors 4-7 |
| RSG-T62 | 2026-12-17 | feature | closed | Rig Field's boss: a giant oil tanker that throws cannonballs and flaming drums and pours toxic black smoke into the sky; beating it rockets you up through the smoke, out of the atmosphere and back into space, as the owner asked | c3b0db7; Windows build green |
| RSG-T63 | 2026-12-17 | feature | closed | Sector 8 back in space: a ship graveyard left by the Glass Front battle - wreckage of both empires, automated turrets still firing, parts crashing into each other, and tiny gaps to squeeze through, as the owner asked (the cavern moves to sector 9) | c3b0db7; Windows build green |
| RSG-T64 | 2026-12-17 | feature | closed | Ship Graveyard's boss: a wrecking robot with many arms, each with a tool (drill, wrecking ball and more), vulnerable only when its claw hand opens and flashes before it reaches out to grab, as the owner asked | c3b0db7; Windows build green |
| RSG-T65 | 2026-12-17 | feature | closed | Sector 9: a beautiful psychedelic nebula - strange lights flashing unseen in the fog, ribbons of light that come close as if to inspect you then flee - and an endless space worm diving across the screen again and again, never showing its tail; dodge it and blow open carapace segments whose tentacles reach and shoot, shooting the flashing spot to drop the segment away, as the owner asked | c3b0db7; Windows build green |
| RSG-T66 | 2026-12-17 | feature | closed | Sector 9's boss: the endless worm's head, a gross mosquito-faced thing that shoots across the screen, hovers off out of sight (its tail never ending) and keeps poking its head in until you kill it, as the owner asked | c3b0db7; Windows build green |
| RSG-T67 | 2026-12-17 | feature | closed | Tidefall's plunge: no tube - the ship dives straight into the ocean with a big splash, a rush of bubbles, schools of fish and long seaweed, as the owner asked | c3b0db7; Windows build green |
| RSG-T68 | 2026-12-17 | feature | closed | Power-ups you shoot to collect: the first upgrades the gun to a double laser, the next to plasma balls (as in Star Fox), as the owner asked | c3b0db7; Windows build green |
| RSG-T69 | 2026-12-17 | feature | closed | A level-select screen on the title: every sector as a card with its name, so you can jump straight to any of them, as the owner asked | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T70 | 2026-12-17 | feature | closed | Sector 11 on an ice planet: icy canyons, a blizzard, frozen spires and cracking ice, ice-themed enemies and a boss | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T71 | 2026-12-17 | feature | closed | Sector 12 on a lava world: a lava sea, erupting volcanoes that throw lava bombs at you, ash and embers, fire-themed enemies and a boss | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T72 | 2026-12-17 | feature | closed | Sector 13 through a jungle planet: giant trees, vines, glowing flora and flocks of creatures, jungle enemies and a boss | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T73 | 2026-12-17 | feature | closed | Sector 14 through a research facility: industrial halls, labs, conveyors, security lasers, security enemies and a boss | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T74 | 2026-12-17 | feature | closed | Sector 15 inside a vast battle station: a labyrinth of narrow corridors and turns with openings to find, guards and mines, and a reactor-core boss | 413451b; Windows build green; autoplay screenshots of sectors 11-15 |
| RSG-T75 | 2026-12-17 | fix | closed | Owner ran /bughunt: search the whole tracked source for real bugs, then fix every one found | bughunt: 21 bugs fixed; Windows build green; autoplay sectors 4, 7, 12, 15 |
| RSG-T76 | 2026-12-17 | feature | closed | The orbit circle shown in every sector as a glowing ring with a turning crown of ticks, a light under the ship and a bracket on the far side where a barrel roll lands, pulsing when the roll is ready | 97ab5c8; Windows build green; autoplay screenshots of sectors 4, 7, 12, 15 |
| RSG-T77 | 2026-12-17 | feature | closed | Axelay-style skies: each sector gets a painted gradient sky with a horizon glow and haze bands behind its scenery instead of a flat background colour | 97ab5c8; Windows build green; autoplay screenshots of sectors 4, 7, 12, 15 |
| RSG-T78 | 2026-12-17 | feature | closed | Modern effects on the core mechanic and combat: barrel-roll afterimages and a light streak across the ring to the landing point, muzzle flashes, hit sparks, debris on kills, plasma glow | 97ab5c8; Windows build green; autoplay screenshots of sectors 4, 7, 12, 15 |
| RSG-T79 | 2026-12-17 | feature | closed | Give every rail sector its own character and tune it for fun: distinct wave designs, pacing, set pieces and a difficulty curve across sectors 4-15, instead of copy-paste structures | 97ab5c8; Windows build green; autoplay screenshots of sectors 4, 7, 12, 15 |
| RSG-T80 | 2026-12-18 | feature | closed | Run menu Tour: run.ps1 -RunTour starts the deployed build on the self-test autopilot (part of MAT-T710) | 3f82111 |
| RSG-T81 | 2026-12-18 | chore | closed | Finish-up polish pass: Iron Citadel corridor walls break up into panels instead of reading as rings, near-camera bulkhead glow eased so it no longer blows out, and a final build plus autoplay check across the rail sectors | autoplay sectors 6-8 and 15, 0 exceptions |
| RSG-T82 | 2026-12-18 | feature | closed | Barrel roll shows a ghost ship where it will land on the far side of the ring; Q (or controller Y) inserts a quarter for an extra ship with a coin sound and CREDIT banner | c4fbbc9 |
| RSG-T83 | 2026-12-18 | feature | closed | Tour flag (--tour): self-playing filmable showcase looping every sector's opening and boss on the autopilot, scores kept off the hi score, Esc quits and other input returns to the title; run menu Tour passes it. SFX for sector-grid move/back, pause/resume, game over and victory. | ac8fbf3 |
| RSG-T84 | 2026-12-20 | fix | closed | StarGyre bughunt (MAT-T741): a pending game over no longer ends the next run or a won campaign, and a late extra ship respawns instead; quitting from pause or the app saves the hi score and un-ducks the music; per-boss and per-wall arc meshes are freed; a non-lethal shot hit keeps walking the shot list; the tuner overlay pauses a running game | 21d69f6 |
| RSG-T85 | 2026-12-22 | feature | open | StarGyre polished to production level: real roll, lethal obstacles, sprite enemies, more sectors (owner request 2026-12-22) | — |
| RSG-T86 | 2026-12-22 | feature | open | Everything you can hit kills you, the barrel roll rolls and recharges, enemies are sprites with polygon parts, and there are more sectors | — |
| RSG-T87 | 2026-12-22 | feature | closed | Barrel roll: landing bracket and ghost removed (where you land is your guess), the ship truly rolls about its nose as it crosses, and the roll runs on a visible recharge bar | 866ffce |
| RSG-T88 | 2026-12-22 | fix | closed | Everything solid you run into kills you, mid-roll too: walls, doors, rocks, enemies and lit lasers, judged over their whole thickness and the ship hull width; scenery that only looked like obstacles is taken off the ring | 731ecbd |
| RSG-T89 | 2026-12-22 | feature | closed | New solid obstacles: girder bars, revolving doors and twisting corridors, added to the existing station sectors | 6f10f37 |
| RSG-T90 | 2026-12-22 | feature | closed | Original animated sprite art for every enemy kind, combined with simple polygon parts | 7f5161a |
| RSG-T91 | 2026-12-22 | feature | closed | Sectors 16-20, each with its own scenery, enemies, obstacle and boss | 033ebf9 |
| RSG-T92 | 2026-12-22 | docs | closed | README, site and screenshots match the production pass | b2aa03b |
| RSG-T93 | 2026-12-22 | feature | closed | The orbit ring round the screen is off; the ship's engines scorch the circle and the burn cools away behind it, so the ring is only suggested | 10b64e2 |
| RSG-T94 | 2026-12-22 | feature | open | Production pass works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSG-T95 | 2026-12-22 | feature | open | The ship's engines burn as particle effects instead of flat ribbons | — |
| RSG-T96 | 2026-12-22 | feature | open | Plasma fires bigger balls in staggered pairs: the twin laser's two lines, but stronger | — |
| RSG-T97 | 2026-12-22 | feature | open | Three rings hidden through the campaign, each worth an extra ship, won only by a barrel roll through them; each needs finer timing than the last | — |
