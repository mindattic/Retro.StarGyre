# Boss redesigns for the stages already built

The new designs for bosses whose old body is still in the game (owner's rule, 24 December 2026: every boss a warship, war machine or formidable creature, never a joke or an object).
When you rebuild one, copy its six fields and its radio lines into `Assets/Resources/Story/campaign.json` and its name and one-line description into `docs/STORY.md`, in the same commit as the new body, then mark it done here.

Attacks, the rule for opening the weak point, stage, place and title all stay as they are. "Unchanged" means the field in campaign.json already fits.
Bosses of stages not built yet are not here: campaign.json already has their new designs.

## RSG-T197 (Act01.cs)

### 2 BREACH CANYON: BULKHEAD

**Done (RSG-T197).** Redesigned. Blockade ship moored on end, four gun booms.

- **Name:** BULKHEAD (unchanged)
- **Subtitle:** Blockade ship, still under orders
- **Body:** A heavy blockade ship moored on end in the gorge, four long jointed gun booms turning round its armoured waist, a signal lamp on the command tower above.
- **Signature:** Ratchets its four gun booms round in quarter turns, always clockwise, with one loud lock-strike each: move on the strike.
- **Weak point:** The signal lamp goes green after each full turn and the armour slides off the reactor at its waist.
- **Death:** The booms spin free, faster and faster, until they tear loose one by one and the hull stands bare, burning.
- **Radio:**
  - `boss`, `tolly`: "Fortress door ahead. The arms are turning, and they're armed." becomes "Blockade ship ahead, moored on end. The booms are turning, and they're armed."
  - `bossDown`, `tolly`: "The door is open. It was closed against something inside." becomes "The way is open. It was posted to hold something in."

### 4 THE BROKEN SPANS: SPANLAYER

**Done (RSG-T197).** Redesigned. Fortification ship laying armoured beams.

- **Name:** SPANLAYER (unchanged)
- **Subtitle:** Fortification ship, active
- **Body:** A broad flat-decked fortification ship, four jointed loading booms folded along its sides, a magazine of armoured beams on its back, a low armoured bridge.
- **Signature:** Lays beams straight across the ring ahead of you, one chord after another, until only a roll gets through.
- **Weak point:** The magazine swings open while a boom reaches in for the next beam, with the power core underneath.
- **Death:** Its booms lock with the last beam half out; the beam swings back through its own hull and drags it down with the bridge.
- **Radio:**
  - `boss`, `tolly`: "It's walling the lane shut. Watch the hopper when it loads." becomes "It's walling the lane shut. Watch the magazine when it loads."

## RSG-T198 (Act01A.cs, Act01B.cs)

### 5 TETHER FIELD: THE BREAKER

**Done (RSG-T198).** Redesigned. Siege frigate swinging a mass on chain.

- **Name:** THE BREAKER (unchanged)
- **Subtitle:** Siege frigate, no crew
- **Body:** A squat siege frigate holding station bow-up on four braced engines, an armoured winch turret at its waist, a spiked iron mass on a long chain.
- **Signature:** Swings the mass right round the ring, each lap faster, until the chain wraps its own hull and unwinds the other way.
- **Weak point:** The winch turret hangs open for the moment when the chain is fully wrapped.
- **Death:** The mass comes round once more, wraps tight and shears through its own hull.
- **Radio:**
  - `boss`, `tolly`: "Their demolition rig is live, and it's swinging at me." becomes "That's a siege frigate, no crew, and it's swinging at me."
  - `bossDown`, `tolly`: "Rig is down. The colony is intact." becomes "Frigate is down. The colony is intact."

### 6 DEAD AIR: THE LATTICE

**Done (RSG-T198).** Kept, tightened. Eleven attack drones linked by live cable.

- **Name:** THE LATTICE (unchanged)
- **Subtitle:** Eleven drones, one current (unchanged)
- **Body:** Eleven wedge-hulled attack drones flying in one locked formation, linked by heavy conducting cable, folding fins, a charge emitter at each nose; the lead drone is larger.
- **Signature:** Current jumps from any drone to any other, drawing live lines across the ring; the two that will discharge glow first. (unchanged)
- **Weak point:** Shoot a drone while its emitter is glowing and it burns out for good; the last one left is the lead drone.
- **Death:** Every emitter relights and flickers faster and faster in unison, then all go dark and the formation falls apart.
- **Radio:** no changes.

### 7 WRECKERS' GAP: THE CORMORANT

Kept: Dray's armed salvage ship. No text changes.

### 9 LAST BEACON: THE STALKER

**Done (RSG-T198).** Kept, tightened. Alien tripod war machine with a searchlight.

- **Name:** THE STALKER (unchanged)
- **Subtitle:** It was never our beacon (unchanged)
- **Body:** An alien war machine on three long many-jointed legs, a hooded armoured head carrying one great searchlight, a collar of black plates below it.
- **Signature:** Turns one broad cone of light round the ring; every mine in the lit slice wakes and explodes. (unchanged)
- **Weak point:** Get behind the beam: the shutter at the back of the head is thin.
- **Death:** The searchlight cracks, and for a second the whole lane is lit from wall to wall. Then its legs fold.
- **Radio:** no changes.

## RSG-T199 (Act02A.cs)

### 12 NO MAN'S CANYON: THE BRISTLE

**Done (RSG-T199).** Kept, tightened. A Concord warship standing through a mine-laying disc, riding the rim.

- **Name:** THE BRISTLE (unchanged)
- **Subtitle:** Concord minelayer (unchanged)
- **Body:** A Concord warship standing through the middle of a great armoured disc, telescoping launchers all round the rim with a mine locked on each, a reactor pod under its chin.
- **Signature:** Rolls round the rim of the ring itself, a solid moving wall, and you roll across as it comes by. (unchanged)
- **Weak point:** Every third lap it stops to draw its launchers in, and the armour over its reactor opens.
- **Death:** A mine detonates in its launcher; it lurches off the rim and breaks up down the trench.
- **Radio:** no changes.

### 13 BROKEN ARCH: THE SAPPER

**Done (RSG-T199).** Kept, tightened. Heavy workship with a boring head, four gripping legs and two arms.

- **Name:** THE SAPPER (unchanged)
- **Subtitle:** Siege machine, tunnelling (unchanged)
- **Body:** A heavy workship made over for sieges, clamped by four jointed legs under the bridge, a boring head at its bow, two long arms, charges racked along its belly, a shuttered sensor turret slung beneath.
- **Signature:** Plants charges on the ring in threes that detonate in the order it planted them. (unchanged)
- **Weak point:** Its sensor turret opens and glows while it arms the charges, and it cannot shield itself at the same time.
- **Death:** Its last charge is still clamped in its own limb when the count runs out. (unchanged)
- **Radio:** no changes.

### 14 THE PRISON HULKS: THE GAOLER

**Done (RSG-T199).** Redesigned. Prison cruiser towing seven cell hulls.

- **Name:** THE GAOLER (unchanged)
- **Subtitle:** Warden cruiser
- **Body:** A black high-sterned prison cruiser, armoured ram prow, a signal furnace in the foot of its bridge tower, towing seven armoured cell hulls on jointed couplings that swing behind it.
- **Signature:** Drops a cage on you: a line of barrier pylons either side of your ship, and the whole cage moves round the ring with you inside.
- **Weak point:** One coupling turns red to match the bars on its signal mast; shoot that coupling and the cage falls away.
- **Death:** Its couplings release. All down the line the cell doors open and lifeboats launch.
- **Radio:** no changes.

### 15 FLAK CORRIDOR: THE BATTERY

**Done (RSG-T199).** Kept: automated gun fortress, one colossal gun, now a warship run aground and built into the rock.

## RSG-T200 (Act02B.cs)

### 16 SHATTERED MOON: THE MILLSTONES becomes THE REDOUBT

Redesigned. Two halves of an armoured war moon.

- **Name:** THE REDOUBT
- **Subtitle:** Two halves of a war moon (unchanged)
- **Body:** A spherical battle station broken in two: armoured hemispheres face to face, deep spiral trenches lined with turrets, joined by a glowing reactor spine.
- **Signature:** The halves close on the ring from above and below, and only the spiral trenches are deep enough to sit in.
- **Weak point:** When the halves part for the next turn, the reactor spine is bare between them.
- **Death:** The reactor spine shears, and the halves of the battle station drift slowly apart, burning.
- **Radio:** no changes.

### 17 SUPPLY LINE: THE IRONCLAD

Kept, tightened. Eight linked armoured convoy warships.

- **Name:** THE IRONCLAD (unchanged)
- **Subtitle:** Armoured convoy, eight hulls (unchanged)
- **Body:** A black armoured lead warship and seven linked hulls, turrets on every one, bending at their couplings round a track that runs right round the ring.
- **Signature:** Laps the ring at a fixed speed; you live in the gaps between its hulls. (unchanged)
- **Weak point:** The fuel hull's hatch opens once a lap, always at the top of the ring. (unchanged)
- **Death:** It leaves the track at full speed and carries straight on into the dark. (unchanged)
- **Radio:** no changes.

### 18 CRYSTAL NARROWS: THE GEODE becomes GLASSHEART

Redesigned. Eight-armed living crystal creature.

- **Name:** GLASSHEART
- **Subtitle:** It grows back (unchanged)
- **Body:** A living crystal beast, eight jointed armoured arms folded shut over it like grey rock, a blazing violet body inside and a dark seed at its heart.
- **Signature:** Sounds a note and drives eight solid crystal arms from its heart to your ring; shoot out a wall of your cell.
- **Weak point:** The seed can only be hit down the line of an arm you have broken.
- **Death:** Its note climbs until its arms fracture one by one, and every crystal in the canyon shatters after it.
- **Radio:** no changes.

### 19 CEASEFIRE: THE HOLDOUT

Kept, tightened. Heavy assault mech with two hammer arms.

- **Name:** THE HOLDOUT (unchanged)
- **Subtitle:** It never received the order (unchanged)
- **Body:** A heavy assault mech on two braced legs, a blank armoured head set low between its shoulders, a shuttered reactor in its chest, two piston-driven hammer arms.
- **Signature:** Strikes out expanding shock rings in strict time; only a roll on the beat lets one pass under you. (unchanged)
- **Weak point:** Hit the chest reactor while both hammers are raised.
- **Death:** The chest reactor splits. The hammers fall four more times, slower each time, and stop.
- **Radio:** no changes.

### 20 THE ARMISTICE: TWIN DREADNOUGHTS

Kept: two flagships crushed together, still firing. No text changes.

## RSG-T201 (Act04A.cs)

### 31 THE PALE SHALLOWS: THE EMBERWING

Kept: vast winged creature that burns its dust. No text changes.

### 32 THE WATCHING STONES: THE SLEEPER

Redesigned. Buried alien war colossus.

- **Name:** THE SLEEPER (unchanged)
- **Subtitle:** Buried before there were people (unchanged)
- **Body:** An alien war colossus of carved armour slabs curled on its side, knees to chest, dark machinery between the plates, moss over all, light along its shut visor.
- **Signature:** Turns over, and the whole tunnel turns with it: up is suddenly a quarter turn away. (unchanged)
- **Weak point:** Each time it turns, the plates part at the back of its neck.
- **Death:** Its visor lights from end to end, sweeps the lane once, and goes dark. The stones settle over it again.
- **Radio:** no changes.

### 34 THE SWARM: THE SHOAL

Kept, tightened. Swarm of blade drones that forms shapes.

- **Name:** THE SHOAL (unchanged)
- **Subtitle:** One mind in a million pieces (unchanged)
- **Body:** A swarm of machined blade drones, glowing at the edges, that locks together into one shape after another: a raptor, then a dart, then a folded blade.
- **Signature:** Rebuilds itself into a new shape in front of you, and each shape attacks in its own way. (unchanged)
- **Weak point:** Between shapes it is a loose swarm, with one red command node exposed at the middle.
- **Death:** The command node breaks and every drone scatters at once, cold and dull, back into the dust.
- **Radio:** no changes.

### 35 SPORE DARK: THE BLOOM

Kept, tightened. Towering fungal organism.

- **Name:** THE BLOOM (unchanged)
- **Subtitle:** The whole asteroid is one organism (unchanged)
- **Body:** A towering fungal beast on a thick muscular stalk, a ribbed hood that swells and droops, long gills that reach and curl, a light pulsing deep in its throat.
- **Signature:** Lets down a curtain of spore pods all round the ring, with one bare patch walking through it. (unchanged)
- **Weak point:** The light in its throat can be hit from inside the bare patch.
- **Death:** The hood tears off the stalk and collapses. New growth starts on it almost at once.
- **Radio:**
  - `bossHalf`, `bight`: "Stay in the gap and fire up the stalk. Don't let it leave you behind." becomes "Stay in the gap and fire up its throat. Don't let it leave you behind."

## RSG-T202 (Act04B.cs)

### 36 RESONANCE CUT: THE RESONATOR

**Done (RSG-T202).** Redesigned. Fork-hulled alien sonic warship.

- **Name:** THE RESONATOR (unchanged)
- **Subtitle:** A weapon left running (unchanged)
- **Body:** An alien warship forked from the bridge forward into two long segmented prongs that flex and close, a small red core held between their roots.
- **Signature:** Its guns shake the whole ring except four still places; they hold steady, then shift with the next note.
- **Weak point:** The core glows brightest just as it changes its note. (unchanged)
- **Death:** It climbs to a note its hull cannot survive, and both prongs shake themselves to pieces.
- **Radio:** no changes.

### 37 LUMEN FALLS: THE WEAVER

**Done (RSG-T202).** Kept: needle-legged predator closing a web, its body rebuilt. No text changes.

### 39 THE PIPES: THE HOWLER

**Done (RSG-T202).** Redesigned. Alien gunship with twelve rotary cannon.

- **Name:** THE HOWLER (unchanged)
- **Subtitle:** It has never needed ammunition (unchanged)
- **Body:** An alien siege gunship, twelve long cannon barrels in a great rotating ring at its bow, intake vanes behind them, a straining pressure chamber slung beneath.
- **Signature:** Fires in sequence: each barrel blasts a solid column of air from its own place on the ring, low note to high. (unchanged)
- **Weak point:** The barrel ring jams at the top of the sequence and the seam of the pressure chamber gapes.
- **Death:** The pressure goes out of it in one long falling note, the barrels stop, and the hull folds behind them.
- **Radio:** no changes.

### 40 THE LULL: THE MIMIC

**Done (RSG-T202).** Redesigned. Lost deep survey ship under an armoured listening dome, with jointed cable booms, still speaking in Holt's voice.

## RSG-T203 (Act10A.cs, and Kaleidoscope in FrontierBosses.cs)

### 91 THE AMBER MILE: THE PRESERVED

**Done (RSG-T203).** Still held in stopped time, but a stock raider warship with scythe arms, six vanes and a stinger tail instead of an insect. Body text changed to match.

### 92 YESTERDAY'S CANYON: KESTREL, EARLIER

**Done (RSG-T203).** Kept: your own fighter, forty times the size, now in jointed blue armour with shoulder cannons. Body text changed to match.

### 93 PRISM HALLS: KALEIDOSCOPE becomes THE HEXARCH

**Done (RSG-T244).** Redesigned. Six-winged mirror warship.

- **Name:** THE HEXARCH
- **Subtitle:** One attack, six times (unchanged)
- **Body:** A six-winged alien warship, each jointed wing plated in mirror armour, folding and unfolding round one clear lens in an armoured hub.
- **Signature:** Whatever it does, it does six times round: read one sixth of the ring and you have read it all. (unchanged)
- **Weak point:** Each wing goes clear as it turns edge-on; the lens is open once they are gone.
- **Death:** Six explosions, all the same explosion, one to a wing, and then the hub alone, dark, turning.
- **Radio:**
  - `boss`, `tolly`: "Six sides, all doing the same thing. Read one of them." becomes "Six wings, all doing the same thing. Read one of them."
  - `bossHalf`, `tolly`: "Hit the prisms as they turn edge-on. Then the lens." becomes "Hit the wings as they turn edge-on. Then the lens."

### 94 ELEVEN YEARS OF CALLS: THE RECORDER becomes BACKLASH

**Done (RSG-T203).** Redesigned. Double-ended warship that fights in reverse.

- **Name:** BACKLASH
- **Subtitle:** It fights the battle backwards
- **Body:** A double-ended signal warship, the same armoured bow at each end, a drum turret at either side of its waist, one red command cell sunk between them.
- **Signature:** Fires an attack, stops, swings end for end, and plays it back in reverse from the other side of the ring.
- **Weak point:** The red command cell rises in the pause between the attack and its reverse.
- **Death:** Both ends try to reverse at once and the keel parts between them; there is static, and then not even static.
- **Radio:** no changes.

### 95 THE BRIDGE THAT WASN'T: THE GATEKEEPER

**Done (RSG-T214).** Redesigned. Lone sentinel mech with a gravity lance. Its fields below are not yet copied into campaign.json and STORY.md.

- **Name:** THE GATEKEEPER (unchanged)
- **Subtitle:** Its watch was never relieved (unchanged)
- **Body:** A tall, narrow sentinel mech of pale armour, a blank hooded head, long jointed limbs, a gravity lance as tall as itself planted in the bridge.
- **Signature:** Hauls on the lance and draws the distance in: things far away are suddenly near, and shots stretch or crowd together.
- **Weak point:** It lowers the lance to look behind it for the relief that never came.
- **Death:** It reverses the lance and holds it out to you. Then it goes dark, from the feet up.
- **Radio:** no changes.

## RSG-T204 (RelayWarden.cs, GateEngine.cs, OilTanker.cs, Wrecker.cs, FacilityBoss.cs, CitadelCore.cs)

### 1 OUTER RELAY: RELAY WARDEN

**Done (RSG-T204).** Kept: hijacked defence platform, four turret pods. No text changes.

### 10 FURNACE GATE: GATE ENGINE

**Done (RSG-T204).** Kept, tightened. Battle station that seals the way back.

- **Name:** GATE ENGINE (unchanged)
- **Subtitle:** The station that seals the way back
- **Body:** A reactor station locked in a ring of interlocking armour segments, one great beam cannon at its heart, three shield ships circling it.
- **Signature:** Winds up a single blinding beam and sweeps it round the whole ring once, slowly. (unchanged)
- **Weak point:** Destroy the three shield ships and the shield drops off the reactor.
- **Death:** A long chain of blasts runs round the gate, and the gate stays shut. (unchanged)
- **Radio:** no changes.

### 11 GLASS FRONT: GLASS MARSHAL

Kept, tightened. Hask flagship in mirror armour.

- **Name:** GLASS MARSHAL (unchanged)
- **Subtitle:** Flagship of the Hask Dominion (unchanged)
- **Body:** A long Hask command ship, thin and black, eight great violet mirror plates carried on jointed arms round its hull, a gun behind each.
- **Signature:** Throws off its eight plates as flying shards that pass through the ring, then calls them back behind it.
- **Weak point:** For a moment between shattering and re-forming, the black hull is bare.
- **Death:** It shatters as before, and this time nothing calls the pieces back. (unchanged)
- **Radio:**
  - `bossHalf`, `tolly`: "It breaks apart to attack. Hit the spindle before it closes." becomes "It throws its armour off to attack. Hit the hull before it closes."

### 29 RIG FIELD: THE BLACK TIDE

Kept, tightened. Armed fleet tanker driven by living oil.

- **Name:** THE BLACK TIDE (unchanged)
- **Subtitle:** The oil is alive (unchanged)
- **Body:** An armoured fleet tanker, burning and driven bow-on by the living oil that has filled it: five deck cannon along the low arc, ropes of oil hauling at the hull.
- **Signature:** Lobs burning drums that burst into flaming slicks and hold their slice of the ring. (unchanged)
- **Weak point:** With the cannons gone the bridge shutters fall and the thing inside is open to fire. (unchanged)
- **Death:** It goes up in one great pillar of smoke, and you ride the smoke straight into space. (unchanged)
- **Radio:** no changes.

### 30 SHIP GRAVEYARD: THE WRECKER

Kept, tightened. Seven-armed war machine built from wrecks.

- **Name:** THE WRECKER (unchanged)
- **Subtitle:** Built out of dead ships (unchanged)
- **Body:** A war machine built round a dead battleship's hull: seven jointed arms made from the keels of other ships, each carrying a different weapon.
- **Signature:** Uses a different weapon from every quarter: boring lance, iron mass, cutting disc, ram, tractor beam, autocannon.
- **Weak point:** Its armour is open only while its claw flashes before the grab. (unchanged)
- **Death:** Arm by arm it drops its weapons, then reaches for you once, and lets go.
- **Radio:** no changes.

### 53 BLACK LAB: THE WARDEN

Redesigned. Four-armed containment mech.

- **Name:** THE WARDEN (unchanged)
- **Subtitle:** No one is cleared to leave (unchanged)
- **Body:** A containment mech that fills the hall, armoured torso locked on a ceiling rail, four long jointed arms ending in turret pods, a red beam emitter shuttered in its chest.
- **Signature:** Paints the hall red, snipes with its arms, then sweeps a beam from its open chest.
- **Weak point:** Kill the four arm pods and the chest armour has to open.
- **Death:** Charges run blast by blast up its frame, and the beam emitter is the last light to go out.
- **Radio:**
  - `bossHalf`, `tolly`: "Arms are gone. The eye's opening. Watch for the beam." becomes "Arms are gone. The chest is opening. Watch for the beam."

### 70 IRON CITADEL: CITADEL CORE

**Done (RSG-T204).** Kept, tightened. Command battle station of the Cordon.

- **Name:** CITADEL CORE (unchanged)
- **Subtitle:** Heart of the blockade (unchanged)
- **Body:** The Cordon's command station: a white-hot reactor in a gunmetal hull, eight hinged armour petals round it, four gun batteries swinging on jointed arms.
- **Signature:** Its armour petals open and close, and each time they do its spirals come out twisted the other way.
- **Weak point:** Kill the four batteries; after that the petals have to open to vent the core. (unchanged)
- **Death:** Its alarms go off one deck at a time, and at the bottom the cell doors open and the prisoners walk out. (unchanged)
- **Radio:** no changes.

## RSG-T205 (HollowMaw.cs, GiantMouth.cs, LegParasite.cs, WormHead.cs, Thornmother.cs)

### 3 SHARD DRIFT: HOLLOW MAW

Kept: ring-jawed predator of the deep drift. No text changes.

### 27 TIDEFALL: THE GREAT MOUTH

Kept, tightened. Leviathan, head on.

- **Name:** THE GREAT MOUTH (unchanged)
- **Subtitle:** Leviathan (unchanged)
- **Body:** The head of a leviathan wider than the lane: two hinged toothed jaws in a ring of muscle, rows of inward fangs, four glowing gill sacs behind the jaw.
- **Signature:** Breathes in, and the whole sea comes with it; then it lunges and shuts. (unchanged)
- **Weak point:** Shoot the gill sacs, then the glowing gullet whenever the jaws gape. (unchanged)
- **Death:** It doesn't die. It closes over you, the light goes, and it swallows. (unchanged)
- **Radio:** no changes.

### 28 LONG GUT: GUT PARASITE

Kept, tightened. Armoured many-legged gut parasite.

- **Name:** GUT PARASITE (unchanged)
- **Subtitle:** It has never seen light (unchanged)
- **Body:** A long parasite in overlapping chitin plates curled round the wall, a blind armoured head, a dozen segmented hooked legs reaching in to the ring.
- **Signature:** Plants its feet on the ring as walls and walks them round in two gaits; you live between the legs. (unchanged)
- **Weak point:** When it lifts every foot to sting, its belly glows open. (unchanged)
- **Death:** It loses its hold on the wall, the leviathan convulses, and you are thrown back out into the light. (unchanged)
- **Radio:** no changes.

### 33 DREAMING NEBULA: THE ENDLESS WORM

Kept: insect-headed worm with no visible end. No text changes.

### 38 DEEP HOLLOW: THE OVERSEER

**Done (RSG-T236).** Redesigned. Heavy mining mech, still at work.

- **Name:** THE OVERSEER (unchanged)
- **Subtitle:** The mine closed. It did not. (unchanged)
- **Body:** A squat, broad-shouldered mining mech on four braced legs, two long breaching arms on a turning chest, a shuttered searchlight turret between its shoulders.
- **Signature:** Hits the wall with a breaching arm and cracks run round from the blow; the roof falls where two cracks meet.
- **Weak point:** The shutter over its searchlight turret is up while it looks to see where the crack has gone.
- **Death:** The searchlight swings once round the empty gallery, goes out, and the roof comes in. (unchanged)
- **Radio:** no changes.

### 48 VERDANCE: THORNMOTHER

**Done (RSG-T234).** Redesigned. Brood beast with six jawed limbs.

- **Name:** THORNMOTHER (unchanged)
- **Subtitle:** Everything here feeds her (unchanged)
- **Body:** A brood beast as wide as a crater crouched in the canopy, thorned shell plates shut over a glowing heart, six long jointed limbs each ending in jaws.
- **Signature:** A jaw gapes, picks your lane, and lunges the whole length of the tunnel to snap shut on it. (unchanged)
- **Weak point:** Cut off the jaws and the shell plates have to open for her to breathe.
- **Death:** She folds inward and rots in seconds, and six small shells underneath her begin to move.
- **Radio:**
  - `boss`, `tolly`: "Six jaws on stems. They open before they strike. Cut them off." becomes "Six jaws on long limbs. They open before they strike. Cut them off."

## RSG-T206 (IceBoss.cs, LavaBoss.cs, FrontierBosses.cs)

### 41 FROSTFALL: RIME BLOOM becomes RIMECLAW

**Done (RSG-T240).** Redesigned. Six-clawed ice crustacean.

- **Name:** RIMECLAW
- **Subtitle:** It wakes when the heat runs out
- **Body:** An ice-armoured crustacean as wide as a harbour, six huge plated claws folded shut round a frozen heart, spines of clear ice along its shell.
- **Signature:** Glazes over white and shrugs off everything, then breathes out a ring of frost with one gap. (unchanged)
- **Weak point:** Break the six claws and shoot the heart while it is bare, before it freezes again.
- **Death:** The claws fall one by one, and the ice under it begins to boil.
- **Radio:**
  - `boss`, `tolly`: "Contact on the ice. It's opening. Six petals, harbour-sized." becomes "Contact on the ice. It's unfolding. Six claws, harbour-sized."

### 46 CALDERA: THE CALDERA becomes PYROCLAST

**Done (RSG-T243).** Redesigned. Volcanic armoured behemoth.

- **Name:** PYROCLAST
- **Subtitle:** The mountain was its shell
- **Body:** A basalt-armoured behemoth rising out of the lava, five magma vents along its humped shell, a horned head on a thick jointed neck, clawed forelimbs.
- **Signature:** A vent swells white and lobs arcing bombs that leave burning pools on the ring. (unchanged)
- **Weak point:** Kill the five vents and the crust over its heart cracks apart. (unchanged)
- **Death:** It roars until the vents run dry, sinks back into the lava, and goes dark. (unchanged)
- **Radio:**
  - `boss`, `tolly`: "The mountain has eyes. Relay, it's looking at me." becomes "That's no mountain. Relay, it's raising its head."

### 80 THE COGWORKS: THE CLOCKWORK MIND becomes THE RECKONER

**Done (RSG-T242).** Redesigned. Command station with one siege cannon arm.

- **Name:** THE RECKONER
- **Subtitle:** It keeps the order open (unchanged)
- **Body:** A disc-hulled command station, twelve gun bays round its face, four armoured generators on the rim and one siege cannon on a long arm that sweeps them all.
- **Signature:** Fires its twelve bays one after another round the ring, leaving three silent.
- **Weak point:** Break the four generators, and the reactor at the centre runs bare.
- **Death:** The cannon arm swings back one bay and stops, and for the first time the hall is silent.
- **Radio:** no changes.

### 82 NEON MILE: HIGHWAY KING becomes LAWBRINGER

**Done (RSG-T239).** Redesigned. Police dreadnought as wide as the road.

- **Name:** LAWBRINGER
- **Subtitle:** Police dreadnought (unchanged)
- **Body:** A black police dreadnought the width of the road, blunt armoured bow, two long guns on jointed mounts, a shield beacon turning on a tower at either side.
- **Signature:** Sends pursuit craft and throws up barricades, then crosses both its guns round the ring like scissors. (unchanged)
- **Weak point:** Knock out both shield beacons and the armour over its reactor drops.
- **Death:** Its engines cut out one bank at a time, and it grinds to a halt across all ten lanes. (unchanged)
- **Radio:** no changes.

### 88 STORMWALL: THUNDERHEAD

Redesigned. Storm drake with five charged spines.

- **Name:** THUNDERHEAD (unchanged)
- **Subtitle:** It tracks movement (unchanged)
- **Body:** A storm drake as long as the cloud front, ragged sail wings, five charged spines standing behind its head, lightning in its hide, a blue-white heart.
- **Signature:** Drops a bolt where you are, then fans of bolts with room between, and leans on you with the wind of its wings.
- **Weak point:** Break the spines and the heart has nowhere to put its charge.
- **Death:** The charge goes out of it all at once, its wings tear away to cloud, and there is nothing left of it but rain.
- **Radio:**
  - `boss`, `tolly`: "Five rods on it, all charged. It's seen me." becomes "Five spines on it, all charged. It's seen me."

### 100 EVENT HORIZON: THE STARGYRE

**Done (RSG-T241).** Redesigned. Three-ringed battle fortress round a star.

- **Name:** THE STARGYRE (unchanged)
- **Subtitle:** It is following orders (unchanged)
- **Body:** Three colossal armoured rings turning inside one another, gun decks and jointed emplacements all along them, six anchor citadels, a captive star at the centre.
- **Signature:** Uses everything the lane taught you, and each time a pair of anchors goes a ring falls away and it speeds up. (unchanged)
- **Weak point:** Six anchors, two to a ring; then there is only the star, and it has never had to defend itself. (unchanged)
- **Death:** The rings fall away. The star turns the other way. Every lane in the galaxy lets go at once, outward. (unchanged)
- **Radio:** no changes.

## No rebuild ticket yet (Act03A.cs, Act03B.cs)

Both bodies are finished and in the game, but one is a bell and one is a lock gate, so each needs a new body.

### 21 THE SPILL: THE DROWNED BELL becomes THE FATHOM

**Done (RSG-T213).** Redesigned. Drowned attack submarine, sonar still live.

- **Name:** THE FATHOM
- **Subtitle:** Drowned warship. The sonar is still live.
- **Body:** A corroded deep-sea attack submarine crusted with growth, its bow armour hinged open in four plates, a green sonar emitter swinging on a gimbal inside.
- **Signature:** Each sonar pulse floods the lower part of the ring higher; the water is solid to you until it drains. (unchanged)
- **Weak point:** The emitter swings clear of the bow plates at the top of each pulse.
- **Death:** It cracks from bow to stern, floods with light and implodes.
- **Radio:** no changes.

### 24 SUNKEN CAUSEWAY: THE CROSSING becomes IRONJAW

**Done (RSG-T213).** Redesigned. Submerged assault carrier with a jawed bow.

- **Name:** IRONJAW
- **Subtitle:** It takes a toll in ships (unchanged)
- **Body:** A rust-red assault carrier wedged across the causeway, its whole bow one armoured door hinged like a jaw, a signal lamp either side, loading arms within.
- **Signature:** Drops its bow door and releases a load of crushed hulls that bounce and tumble round the ring.
- **Weak point:** The holding bay is lit and empty for a few seconds after each load. (unchanged)
- **Death:** The bow door falls off its hinges and the last hulls drag the carrier down after them.
- **Radio:**
  - `bossDown`, `krill`: "You killed the Crossing? It took two of my ships. And the crews." becomes "You killed Ironjaw? It took two of my ships. And the crews."

## Finished, nothing to do

8 THE PLOUGH, 22 SPINEBACK, 23 THE MANTLE, 25 THE CARRION, 26 THE CORMORANT, REARMED, 96 THE PROGENITOR. They already meet the rule.
