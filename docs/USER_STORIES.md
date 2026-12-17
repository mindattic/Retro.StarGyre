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
