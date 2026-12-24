# Boss parts

The names `Kitbash.Of("...")` knows (RSG-T196). They are the loose modules of two licensed packs the owner bought, brought in by
`python tools/import-fleet.py --only parts` into the ignored `Assets/ThirdParty/Parts`. **Never commit a model, a texture or a picture
of one.** On a machine without them each name gives a part of the same size and kind made in code (`-plainParts` shows that).

Pictures of all of them, for anyone on the owner's machine: `MindAttic.worktrees/.scratch/RSG-T196/parts-1.png` to `parts-5.png`.

Every part has its nose (muzzle, window, prow) at **+z**, up at +y; engines blow out of -z. The player sees a boss from -z, so what should
face them is put on with `new Vector3(0f, 180f, 0f)`. Liveries: Red, Blue, Grey; Grey takes a tint best.

## Picks by purpose

| You need | Look at |
|---|---|
| Big hull, body of a ship or engine | `VoidWhale_Main_Body`, `_End`, `_Link` (hollow), `GalacticLeopard_Main_Core`, `_Hold` (straddles), `_Engine`, `_Storage`, `Storage_ModuleMain`, `Hangars_Base` |
| Head, cab, face | `Bridge_Cockpit` (broad visor), `Bridge_Window`, `CraizanStar_Bridge` (helmet), `ForceBadger_Cockpit`, `StriderOx_Cockpit`, `SpaceSphinx_Cockpit` (tall, skull-like), `NightAye_Cockpit` (bald), `AstroEagle_Cockpit` (beak) |
| Upper arm, thigh | `StriderOx_Arm`, `ProtonLegacy_Arm`, `MeteorMantis_Arm`, `MeteorMantis_Body`, `SpaceSphinx_MainBody_part2`, `VoidWhale_Parts_Arm`, `Storage_Arm` |
| Whole hands and feet | `SpaceSphinx_MecHand1`, `SpaceSphinx_MecHand2` (jointed grab; `Kitbash.Loose` takes them apart) |
| Joint, knuckle, shoulder | `Cylinderical_Joint`, `Storage_Hinge`, `Cylinderical_HingeInverted`, `MeteorMantis_Joint`, `Bridge_TurretRotator`, `Bridge_TurretNeck`, `SpaceSphinx_Crank`, `VoidWhale_Parts_TurretLink` |
| Neck, spine, tail link | `Cylinderical_Connector`, `VoidWhale_Parts_Nipple`, `VoidWhale_Parts_Cylinder`, `GalacticLeopard_Parts_Box`, `VoidWhale_Main_Ridge`, `ForceBadger_Tail` |
| Blade, scythe, claw, horn | `CraizanStar_Wing`, `_Wing2` (hooked), `_Wing3`, `ProtonLegacy_Wing` and `_Mirrored` (sickles), `ProtonLegacy_Fin`, `NightAye_Spike`, `StarSparrow_Wing` |
| Armour plate, shell | `CraizanStar_Armor1`, `_Armor2` (curved), `SpaceExcalibur_Armor_01`, `_02` (stepped), `SpaceSphinx_ShieldPlate`, `_ShieldCell`, `MeteorMantis_Shell`, `HyperFalcon_Tracks` (ribbed) |
| Turret | mounts `Bridge_TurretBase`, `Bridge_TurretHexagonal`, `CraizanStar_TurretBase` (yoke), `VoidWhale_Parts_TurretBase`; bodies `SpaceSphinx_Cannon`, `GalacticLeopard_Parts_Turret`; barrels `CraizanStar_TurretBarrel`, `Bridge_TurretGattling`, `Bridge_TurretGun`, `SpaceExcalibur_Machinegun`, `LightFox_Weapon` |
| Rockets | `CraizanStar_MissileLauncher`, `SpaceExcalibur_Missile_Launcher`, `Bridge_TurretRockets`, `SpaceExcalibur_Missile`, `NightAye_Missile` |
| Engine, nozzle | `Cylinderical_Thruster`, `Cylinderical_Engine`, `CraizanStar_Thruster`, `GalacticLeopard_Parts_Thruster`, `VoidWhale_Parts_Thruster`, `StarSparrow_Thruster` (ringed collar), `GalaxyRaptor_Engine` |
| Intake, vent, radiator | `StriderOx_Engine`, `HyperFalcon_Engine`, `HyperFalcon_Vents`, `SpaceExcalibur_Tiny_Thrusters`, `ForceBadger_Thruster` (grille) |
| Pipe, stack, hose | `VoidWhale_Parts_Pipe`, `VoidWhale_Parts_Bend`, `Hangars_PipeBend`, `SpaceSphinx_PipeSec`, `SpaceSphinx_MainPipe` |
| Drum, boiler, tank | `Cylinderical_CoreMain`, `_CoreTall`, `_CoreShort` (gun-port front), `Storage_Tank`, `Storage_Capsule` |
| Ring, wheel, fan | `Cylinderical_WarpRing`, `_RingQuarter`, `_Fan`, `_CoreWide`, `AstroEagle_Wing_4` (disc), `ProtonLegacy_Ring` (horseshoe) |
| Truss, mast, beam | `Bridge_Truss`, `Storage_Pole`, `Hangars_Beam`, `Hangars_BeamTall`, `Hangars_Arch` |
| Insect | `FlyingInsect01` (spiny fly), `02` (mantis-legged mosquito), `03` (fat fly), `04` (dragonfly), `05` (wasp); `Kitbash.Loose` splits off wings and legs that are separate in the mesh |

## All of them

Size is x, y, z in the maker's metres; the word is what stands in for it without the packs.

### AstroEagle
`Cockpit` 1.9x2.1x2.8 cab; `Cockpit_Base_1` 1.1x0.9x2.5 cab; `Cockpit_Base_2` 1.2x0.2x3.7 cab; `Engine_1` 1.4x0.7x3 hull; `Engine_2` 1.3x1.2x3 tube; `Fin` 0.6x2.8x2.8 wing; `Part_1` 1.3x0.6x4.1 hull; `Part_2` 2.7x0.6x3.1 hull; `Part_3` 1.1x0.9x3.5 hull; `Part_4` 2.7x1.1x3.1 hull; `Tail` 1.4x0.8x3.4 gun; `Thruster` 0.8x0.8x1.1 tube; `Weapon` 0.3x0.8x3.4 gun; `Wing_1` 4.4x0.5x4.4 wing; `Wing_2` 8.7x0.5x4.4 wing; `Wing_3` 8.7x1x4.4 wing; `Wing_4` 8.7x1x8.8 wing; `Wing_5` 8.7x0.5x8.8 wing

### Bridge
`Antenna` 0.5x15x0.5 truss; `AntennaBase` 1.3x4.1x2.4 truss; `Cockpit` 15.4x8.6x9.3 cab; `Dish` 7.2x7.2x1.9 dish; `Extra` 2.4x7.2x3.8 hull; `ModuleConnector` 3.5x8x11.4 hull; `ModuleLong` 17.4x18.4x56 hull; `ModuleShort` 12.9x13x24.1 hull; `Pillar` 11.1x9.3x9.2 hull; `SolarRectangle` 7.2x0.7x18.6 pane; `Truss` 3.1x24.4x3.1 truss; `TurretBase` 3.7x0.8x3.7 dish; `TurretGattling` 1.1x1.1x5 gun; `TurretGun` 0.8x1.1x4.5 gun; `TurretHexagonal` 4.5x1.1x4.5 dish; `TurretLock` 1.9x1.5x0.9 hull; `TurretNeck` 1.4x1x1.4 hull; `TurretRockets` 1.2x1.2x1.2 hull; `TurretRotator` 1.6x2.4x2.4 hull; `TurretsArm` 1.6x1.6x3.7 hull; `Window` 10.7x4.8x14.3 cab

### CosmicShark
`Body` 3.7x1.1x7.2 hull; `Engine1` 0.8x0.8x3.5 tube; `Engine2` 0.9x0.7x5.3 hull; `Hull` 1.7x1.6x9.4 hull; `Knob` 0.4x0.3x0.4 tube; `Thruster` 0.3x0.3x0.7 tube; `Weapon` 0.5x0.5x3.8 gun; `Wing1` 0.1x3.4x2.6 wing; `Wing2` 0.4x1.4x2.4 wing

### CraizanStar
`Armor1` 11.3x2.6x11.6 wing; `Armor2` 11x2.8x10 wing; `Base1` 17.2x2.9x45.4 hull; `Base2` 23.3x7x47.7 hull; `Base3` 23.3x6.8x43.6 hull; `Bridge` 8.7x6.1x10.9 cab; `Detector` 2.2x1.2x7.9 hull; `MissileLauncher` 9.7x3.3x9.6 hull; `Sensor` 2.3x4.7x36.6 hull; `Thruster` 9.6x9.8x31.4 tube; `TurretBarrel` 0.7x1.3x7.1 gun; `TurretBase` 3.3x2.9x3.3 dish; `Wing` 1x8.2x34.7 wing; `Wing2` 1.4x10.4x40.2 wing; `Wing3` 2.2x8.8x28.8 wing

### Cylinderical
`Cell` 3.5x3.5x10.8 tube; `Connector` 3.9x3.9x11 tube; `CoreMain` 10x10x27.9 tube; `CoreShort` 14.2x14.2x6.7 dish; `CoreTall` 8.3x8.3x21.2 tube; `CoreWide` 16.9x16.9x3.5 dish; `CubeSmall` 2.1x2.1x2.1 hull; `Engine` 9.8x9.8x9.8 tube; `Fan` 21.3x21.3x4.3 ring; `HingeInverted` 2x16x3.2 truss; `Joint` 4x5.5x4 hull; `RingQuarter` 32x4.4x9.2 hull; `SolarTriangle` 0.7x7.2x14.3 truss; `Thruster` 12x12x12.2 tube; `WarpRing` 49.5x53.2x7.7 ring

### FlyingInsects
`FlyingInsect01` 8.7x5.5x8.2 insect; `FlyingInsect02` 5.8x9.8x6.9 insect; `FlyingInsect03` 7.9x8.4x6.8 insect; `FlyingInsect04` 7.8x4.7x12 insect; `FlyingInsect05` 10x7.8x10.8 insect

### ForceBadger
`Cockpit` 2.6x2.3x4 cab; `Engine` 0.5x3x1.5 hull; `Fin` 0.4x1.3x0.9 wing; `Sensor` 2.2x1.2x2.5 dish; `Support` 0.4x0.4x2.9 truss; `Tail` 2.9x2.3x5.9 gun; `Thruster` 1.4x0.8x1.4 tube; `Weapon` 0.4x0.4x2.2 gun; `Wing` 0.5x2.8x1.6 wing

### GalacticLeopard
`Main_Arch` 13.9x10.9x27.8 hull; `Main_Core` 21.1x12.4x40.9 hull; `Main_Engine` 12.4x19.4x27.8 hull; `Main_Forepart` 13.9x5.4x29.7 hull; `Main_Hold` 35.2x15.7x21.6 hull; `Main_Storage` 12.4x15.7x32.9 hull; `Main_Tail` 12.4x19.4x17.4 gun; `Main_Wing` 2.1x9.5x20.4 wing; `Parts_Bend` 7.6x9x21.8 hull; `Parts_Box` 0.4x0.4x2.2 hull; `Parts_Bridge` 18x3.6x5.9 cab; `Parts_Cargo` 20.4x8.6x10.9 hull; `Parts_Cockpit` 5.9x4.9x3.4 cab; `Parts_ControlRoom` 18.1x6.2x13.6 cab; `Parts_Cylinder` 5.4x1.2x5.4 dish; `Parts_Fender` 7x4.4x22 hull; `Parts_Fork` 8.2x19.8x28.8 hull; `Parts_Gun` 0.8x1.7x10.4 gun; `Parts_Silo` 3.4x1.8x7 hull; `Parts_Thruster` 10.3x10.3x20.3 tube; `Parts_Turret` 5.5x3x6.9 hull

### GalaxyRaptor
`Acc` 1x0.8x3.5 hull; `Acc_Mirrored` 1x0.8x3.5 hull; `Barrel` 0.2x0.2x2.8 gun; `Cockpit` 1.4x1.3x2.6 cab; `Cylinder` 0.7x0.7x2 hull; `Detail` 0.6x1.5x1.6 wing; `Engine` 0.9x0.9x1.8 tube; `Gun` 0.3x0.3x1.9 gun; `MainBody1` 1.4x1.3x5 hull; `MainBody2` 0.8x3.2x5.7 hull; `MainBody3` 1x1.9x5.8 hull; `MainBody4` 1.8x0.9x2.7 hull; `ThrustCover` 1.2x0.7x2.2 hull; `Triangle` 0.8x0.7x0.2 truss; `Wing1` 0.2x3.6x1.7 wing; `Wing2` 0.2x1.3x3.6 wing; `Wing3` 0.1x3.5x1.1 wing; `Wing4` 0.1x1.1x1.4 wing; `WingHolder` 0.1x0.8x2.4 wing

### Hangars
`Arch` 42.1x20.9x22.5 hull; `Base` 17.7x8.4x32.2 hull; `Beam` 1.8x22.4x2.3 truss; `BeamCorner` 2.3x5.2x7.2 truss; `BeamShort` 1.1x9.4x1.7 truss; `BeamTall` 1.1x20x1.7 truss; `Corner` 2.1x3.8x5.6 hull; `Extension` 10.8x11.5x11.5 hull; `Floor` 21.1x1.3x23.7 hull; `Gate` 0.7x7.7x29.7 wing; `Hangar` 33.8x19.4x19.8 hull; `PipeBend` 2.5x7.9x8 tube; `Rectangle` 2.3x9.3x3.2 hull

### HyperFalcon
`Cockpit` 1.1x0.6x2.9 cab; `Core` 2.9x1.5x7.5 hull; `Engine` 1.6x2.6x4.6 hull; `Exhaust` 1.4x1.3x3.9 tube; `Support` 1.2x1.4x2.9 truss; `Thruster` 1.1x1.8x6.5 hull; `Tracks` 0.8x1.3x2.1 hull; `Vents` 1.7x0.3x1.5 hull; `Wing_1` 0.6x1.7x4.3 wing; `Wing_2` 0.2x2.5x2.6 wing

### LightFox
`Body` 3.4x1.2x12.2 hull; `Cockpit` 0.8x0.5x2.9 cab; `CockpitCover` 1.3x0.7x2.5 cab; `Engine1` 0.9x0.9x3.2 tube; `Engine2` 0.8x1x4.4 hull; `Engine2_Mirrored` 0.8x1x4.4 hull; `Weapon` 0.4x0.4x3.2 gun; `Wing_1` 0.2x3.9x2.8 wing; `Wing_2` 0.1x3x1.2 wing; `Wing_3` 0.3x1.7x3.1 wing; `Wing_4` 0.1x0.8x2.2 wing

### MeteorMantis
`Arm` 1.4x1.9x5.3 hull; `Body` 0.8x2.3x5.5 hull; `Cockpit` 1.2x1.3x3.6 cab; `Cockpit_Base` 1.6x0.4x3.9 cab; `Engine` 0.8x1x2.2 hull; `Joint` 1.3x0.8x1.3 hull; `Shell` 1.1x0.4x1 wing; `Tail` 0.3x0.3x3.5 gun; `Weapon` 0.6x0.7x1.8 gun; `Wing` 0.1x2x2.2 wing

### NightAye
`Cockpit` 1x1x2.5 cab; `Engine` 0.9x0.9x1.1 tube; `Hood` 1.2x0.7x1.2 hull; `Hull` 3.4x0.9x3.6 hull; `Missile` 0.6x0.8x3.4 gun; `Spike` 0.3x0.3x4.4 gun; `WingMain` 0.2x3.1x1.7 wing; `WingMini` 0.1x0.7x1 wing; `WingTip` 0.1x1x0.9 wing; `WingWide` 0.1x1.1x2.8 wing

### ProtonLegacy
`Arm` 1.3x2x5.5 hull; `Cockpit` 2.5x0.6x3.3 cab; `Core` 2.8x0.9x4 hull; `Engine` 1.2x1.2x3.6 tube; `Fin` 1.7x1.9x3.5 wing; `Ring` 2.2x0.5x3.4 hull; `Solar` 1.8x0.1x2.5 pane; `Weapon` 0.4x0.4x2.3 gun; `Wing` 3.4x1.5x4.6 wing; `Wing_Mirrored` 3.4x1.5x4.6 wing

### SpaceExcalibur
`Ammunition` 0.9x1.1x1.4 hull; `Armor_01` 0.9x2.5x6.1 wing; `Armor_02` 0.9x2.5x4.2 wing; `Body_01` 2.6x2.6x4.6 hull; `Body_02` 2.6x2.6x3.7 hull; `Body_03` 2.6x2.6x2.8 hull; `Cockpit` 1.5x2.2x3.2 cab; `Hatch` 1.1x0.3x1.1 dish; `Machinegun` 0.8x0.8x3.1 gun; `Missile` 0.5x0.5x2.8 gun; `Missile_Launcher` 1.2x0.6x3 hull; `Small_Wing` 0.3x2.9x2.5 wing; `Something` 1.1x0.8x3.9 hull; `Thruster_Place` 1.4x1.4x5.4 tube; `Thrusters` 2x1.2x3.5 hull; `Thrusters_Big` 1.1x1.1x5.1 tube; `Tiny_Thrusters` 1.4x0.8x0.9 hull; `Tiny_Wing` 0.2x0.8x1.7 wing; `Wing_01` 2.4x1.1x2.9 wing; `Wing_02` 2.4x0.9x3.5 wing; `Wing_03` 2.3x0.5x3.3 wing

### SpaceSphinx
`Cannon` 2.1x1.5x3 gun; `Cockpit` 3.3x8.4x4.5 cab; `Crank` 0.6x2.5x1.2 hull; `laserGun` 2x0.6x2.8 gun; `MainBody_part1` 4.5x4.7x8.3 hull; `MainBody_part2` 3.6x5.8x8.8 hull; `MainEngine` 4x3.1x5 hull; `MainPipe` 2.6x1.9x4.9 hull; `MainWing_part1` 4.3x4.8x7 wing; `MainWing_part2` 7.8x6.4x7.7 wing; `MainWing_part3` 6x1.9x3.8 wing; `MecHand1` 4.7x6.5x9.5 hull; `MecHand2` 6.3x6.4x9.2 hull; `MiniEngine` 1.5x3.1x1.5 tube; `PipeSec` 0.4x1.1x2.1 hull; `ShieldCell` 2.4x1x1.9 wing; `ShieldPlate` 3.1x0.9x2.7 wing; `Tail` 5.8x5.2x3.6 gun

### StarSparrow
`Core` 2.1x1.4x9.8 hull; `Engine` 1.1x1.1x3.1 tube; `Fin` 0.1x2.9x0.9 wing; `Plasma` 1.4x1.1x4.1 gun; `Tail` 0.2x2.1x2.4 gun; `Thruster` 1.8x1.8x1.3 tube; `Weapon` 0.3x0.8x4.4 gun; `Wing` 0.3x3.3x6.8 wing

### Storage
`AntennaShort` 1.3x7.3x1.3 truss; `Arm` 5x4.6x34 hull; `Bridge` 10.4x9.6x11.4 cab; `Cap` 6.4x4.5x15.7 hull; `Capsule` 7.4x7.4x16.1 tube; `Clamp` 10.2x6.9x20.4 hull; `ConnectorBar` 0.9x6.5x1.1 truss; `CubeTiny` 1.4x1.4x1.4 hull; `EnergyUnit` 4.4x3.2x25.7 hull; `Hinge` 2x16x3.2 truss; `ModuleMain` 41.5x22.4x20.8 hull; `Passage` 13x10.1x36 hull; `Pole` 0.9x16.5x0.9 truss; `SolarHexagon` 1x15.3x17.7 pane; `Tank` 3.4x3.4x7.3 tube; `Triangle` 3.6x9.2x11.4 truss

### StriderOx
`Arm` 0.7x2.1x6.1 hull; `Cockpit` 1.6x2.8x4.2 cab; `Core` 2.1x2.9x7.8 hull; `Cover` 0.3x0.3x1 hull; `Engine` 2.2x3x5.8 hull; `Fin` 0.2x2.9x1.4 wing; `Support` 3x1x1.5 truss; `Thruster` 1.6x2.7x4.2 hull; `Weapon` 0.5x0.5x1.9 gun; `Wing` 0.2x1.8x1.7 wing

### VoidWhale
`Main_Body` 24.6x11.1x38.9 hull; `Main_Corner` 9.2x4.7x11.4 hull; `Main_End` 24.6x11.1x16.1 hull; `Main_Link` 24.6x11.1x11.4 hull; `Main_Ridge` 9.2x4.7x11.4 hull; `Main_Side` 9.2x4.7x38.9 hull; `Main_Wing` 4.3x7.8x12.5 wing; `Parts_Arm` 6.5x10x39 hull; `Parts_Bend` 0.8x1.5x1.5 tube; `Parts_Box` 2.5x3x6.1 hull; `Parts_Bridge` 16.3x6.5x13.3 cab; `Parts_Buffer` 2.6x3.5x6.7 hull; `Parts_Cannon` 0.8x10.3x0.8 gun; `Parts_Cockpit` 2.6x9.3x4.6 cab; `Parts_Cover` 3.9x3.9x2.3 hull; `Parts_Cylinder` 1.1x2.3x1.1 hull; `Parts_Dish` 3.5x3.5x0.9 dish; `Parts_Engine` 8.5x10.5x16.7 hull; `Parts_Fin` 0.9x5.5x6.5 wing; `Parts_Lazer` 0.7x8.3x1 gun; `Parts_Nipple` 0.8x1.7x0.8 tube; `Parts_Pipe` 0.9x5.9x0.9 tube; `Parts_Thruster` 9.2x9.2x19.3 tube; `Parts_TurretBase` 4.1x2.9x5.8 hull; `Parts_TurretBox` 1.8x3.3x1.8 hull; `Parts_TurretLink` 2.8x1.5x2.8 dish
