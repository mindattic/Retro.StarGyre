using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 65's three districts (RSG-T253). The Freight Road is the underpass itself. A storm door at its end stands open on the
    /// Cistern, where the city's rain goes: a flooded hall on ranks of pillars forty metres high, inlets pouring, its far wall one
    /// great pump. Past the sluice at the outfall the road comes up into the open: the Interchange, a cutting under stacked
    /// flyovers in the rain, armoured towers over it, and the Helix that lifts the freight from level to level.
    /// </summary>
    public sealed partial class Underpass
    {
        District[] Course() => Settle(
            new District
            {
                Name = "The Freight Road", From = 0f, Up = -4.1f,
                Build = Shut, Mark = Gate
            },
            new District
            {
                Name = "The Cistern", From = 0.3f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.4f, 0.47f, 0.44f), 0.7f); t.Accent = new Color(0.6f, 1f, 0.86f);
                    t.Fog = new Color(0.04f, 0.088f, 0.08f); t.Background = new Color(0.012f, 0.028f, 0.027f);
                    t.FogStart = 34f; t.FogEnd = 160f;
                },
                Air = new Surrounds.Place { Banks = 22, Thick = 0.2f, Size = 24f, Tint = 0.2f, From = 200f, To = 340f },
                Gate = StormDoor, Build = Cistern, Mark = GreatPump
            },
            new District
            {
                Name = "The Interchange", From = 0.62f, Up = -2f,
                Look = t =>
                {
                    t.Rock = Color.Lerp(t.Rock, new Color(0.38f, 0.42f, 0.55f), 0.7f); t.Accent = new Color(1f, 0.74f, 0.46f);
                    t.Fog = new Color(0.075f, 0.085f, 0.145f); t.Background = new Color(0.028f, 0.032f, 0.066f);
                    t.FogStart = 36f; t.FogEnd = 172f;
                },
                Air = new Surrounds.Place { Banks = 34, Thick = 0.24f, Size = 34f, Tint = 0.1f, Pale = 0.12f },
                Gate = Outfall, Build = Interchange, Mark = Helix
            });

        /// <summary>Water coming down: a streak that runs from the top to the foot, over and over.</summary>
        sealed class Drop { public Item It; public Transform T; public MeshRenderer R; public float Top, Foot, Phase, Rate, Strength; }
        sealed class Rain { public Item It; public Transform T; public MeshRenderer R; }
        readonly List<Rain> rain = new List<Rain>();
        readonly List<Transform> traffic = new List<Transform>();
        const float RainTall = 46f, HelixFoot = -20f, HelixPitch = 8.4f;
        const int HelixTurns = 7;
        Transform impeller;
        MeshRenderer pumpLight, pumpMist, helixLight, helixGround;

        Color Hue(District home, bool cool) => home == null ? cool ? chill : sodium : cool ? Color.Lerp(home.Seen.Accent, new Color(0.7f, 0.85f, 1f), 0.6f) : home.Seen.Accent;

        void Falling()
        {
            foreach (Drop d in now.Drops)
            {
                float u = Mathf.Repeat(Clock * d.Rate + d.Phase, 1f);
                Vector3 p = d.T.localPosition;
                d.T.localPosition = new Vector3(p.x, Mathf.Lerp(d.Top, d.Foot, u * (0.45f + 0.55f * u)), p.z);
                Look.Fade(d.R, Hue(d.It.Home, true) * (d.Strength * Mathf.Sin(u * Mathf.PI) * Seen(d.It.Pos.z)), Color.black, 0.999f);
            }
        }

        void Beyond()
        {
            float pump = Sight(now.Run[1]), helix = Sight(now.Run[2]);
            foreach (Rain r in rain)
            {
                r.T.localPosition = Vector3.down * Mathf.Repeat(Clock * 62f, RainTall);
                Look.Fade(r.R, Hue(now.Run[2], true) * (0.2f * Share(now.Run[2]) * Ease(120f, 60f, r.It.Pos.z)), Color.black, 0.999f);
            }
            impeller.localRotation = Quaternion.Euler(0f, 0f, -Clock * 23f);
            Look.Fade(pumpLight, Hue(now.Run[1], false) * ((0.5f + 0.05f * Mathf.Sin(Clock * 2.8f)) * pump), Color.black, 0.999f);
            Look.Fade(pumpMist, Hue(now.Run[1], false) * (0.2f * pump), Color.black, 0.999f);
            Look.Fade(helixLight, Hue(now.Run[2], false) * (0.2f * helix), Color.black, 0.999f);
            Look.Fade(helixGround, Hue(now.Run[2], false) * (0.34f * helix), Color.black, 0.999f);
            for (int i = 0; i < traffic.Count; i++)
            {
                // Up the ramp and off at the top; those on the far side are behind the tower.
                float turn = Mathf.Repeat(Clock * 0.055f + (i + 0.4f * Hash(i, 300)) * HelixTurns / traffic.Count, HelixTurns), a = turn * Tunnel.TwoPi;
                traffic[i].localPosition = new Vector3(Mathf.Cos(a) * 21.4f, HelixFoot + turn * HelixPitch + 1.5f, Mathf.Sin(a) * 21.4f);
                traffic[i].gameObject.SetActive(Mathf.Sin(a) < 0.1f);
            }
        }

        /// <summary>A fall of water, wide and thin, with its spray at the foot.</summary>
        void Pour(Item it, Vector3 lip, float foot, float wide, int streaks, float strength)
        {
            for (int i = 0; i < streaks; i++)
            {
                float tall = (lip.y - foot) * 0.6f;
                MeshRenderer r = Glow(it.T, lip + new Vector3(wide * ((i + 0.5f) / streaks - 0.5f), 0f, 0.4f * (Hash(i, 301) - 0.5f)), Vector3.zero, new Vector2(wide / streaks * 2.6f, tall));
                now.Drops.Add(new Drop { It = it, T = r.transform, R = r, Top = lip.y - 1f, Foot = foot + tall * 0.2f, Phase = Mathf.Repeat(i * 0.618f, 1f), Rate = 0.75f + 0.2f * Hash(i, 302), Strength = strength });
            }
            Light(it, Glow(it.T, new Vector3(lip.x, foot + 1f, lip.z - 0.5f), Vector3.zero, new Vector2(wide * 2.6f, 5f)), strength * 0.5f, true);
        }

        void Mass(Transform on, Mesh[] tones, params Material[] mats) { for (int i = 0; i < tones.Length; i++) if (tones[i] != null) MeshKit.Child(on, "Mass", tones[i], mats[i], Vector3.zero, Vector3.zero); }
        static readonly Quaternion Along = Quaternion.Euler(90f, 0f, 0f);

        // ---------------------------------------------------------------- the storm door

        async void StormDoor()
        {
            Transform g = Node("Storm Door", Vector3.zero);
            await Slices.Breath;
            Mass(g, Bore((a, u) => 15.4f + (u > 0.3f && u < 0.7f ? 1.1f : 0f), a => 96f, -11f, 11f, 48, 0.5f, 3, (a, r, face) => face == 0 ? 0 : r < 27f ? 2 : (int)(r / 9f) % 3 == 0 ? 0 : 1), dark, stone, pale);
            // The seat the door closes on, its bolts, and the rams that hold it open.
            var ring = new Sculpt();
            var iron = new Sculpt();
            var lights = new Sculpt();
            var stripes = new Sculpt();
            ring.Lathe(new[] { new Vector2(15.3f, 1.5f), new Vector2(15f, -0.6f), new Vector2(15.8f, -1.8f), new Vector2(18.4f, -1.8f), new Vector2(19.6f, -0.4f), new Vector2(19.8f, 1.5f) }, 48, new Vector3(0f, 0f, -12f), Along);
            for (int i = 0; i < 32; i++)
            {
                await Slices.Breath;
                float a = (i + 0.5f) * Tunnel.TwoPi / 32f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                iron.Lathe(new[] { new Vector2(0f, -0.7f), new Vector2(0.5f, -0.7f), new Vector2(0.62f, 0f), new Vector2(0.62f, 0.8f) }, 6, new Vector3(c * 17.1f, s * 17.1f, -13.9f), Along);
                if (i % 4 == 1) lights.Box(new Vector3(c * 20.8f, s * 20.8f, -12.2f), new Vector3(1.2f, 0.5f, 0.4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f));
                stripes.Box(new Vector3(c * 22.4f, s * 22.4f, -11.8f), new Vector3(4.1f, 1f, 0.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f));
            }
            for (int i = 0; i < 4; i++)
            {
                await Slices.Breath;
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), o = new Vector3(0f, 0f, -15f);
                iron.Tube(new[] { d * 40f + o, d * 30f + o, d * 30f + o, d * 21f + o }, new[] { 1.7f, 1.7f, 0.9f, 0.9f }, 12);
                ring.Box(d * 41f + o + Vector3.forward * 2f, new Vector3(6f, 6f, 5f), Quaternion.Euler(0f, 0f, 45f)).Box(d * 20.6f + o + Vector3.forward * 1.5f, new Vector3(3.4f, 4.4f, 4f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            // The two leaves of the door, run back either side: each a dished half disc, ribbed.
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                var leaf = new Vector3(s * 46f, 0f, -16f);
                for (int k = 0; k < 9; k++)
                {
                    float y = -16f + k * 4f, w = Mathf.Sqrt(Mathf.Max(20f, 18.4f * 18.4f - y * y));
                    ring.Box(leaf + new Vector3(-s * w * 0.5f, y, 0f), new Vector3(w, 3.8f, 1.6f));
                    iron.Box(leaf + new Vector3(-s * w * 0.5f, y, -1.3f), new Vector3(w * 0.94f, 0.7f, 1.4f));
                }
            }
            Put(g, "Seat", ring, steel);
            Put(g, "Bolts And Rams", iron, dark);
            Put(g, "Door Lamps", lights, red);
            Put(g, "Warning Band", stripes, stripe);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Cistern

        const float Water = -16.6f, Vault = 25f;

        async void Cistern()
        {
            Palette();
            Material slime = Finish.On(Solid(t => Color.Lerp(t.Rock, new Color(0.1f, 0.16f, 0.1f), 0.6f) * 0.34f, 0.08f, Surface.Stone, 10f), Finish.Kind.Concrete, 0.75f), black = Solid(t => Color.Lerp(t.Background, t.Accent, 0.07f), 0.3f);
            float step = Period / Rows;
            await Slices.Breath;
            Loft("Flood", Period, Rows, r =>
            {
                var p = new Vector2[31];
                for (int i = 0; i < 31; i++) { float x = (i - 15f) * 4.6f, u = r * step / Period * Tunnel.TwoPi; p[i] = new Vector2(x, Water + 0.16f * Mathf.Sin(u * 7f + x * 0.5f) + 0.12f * Mathf.Sin(u * 11f - x * 0.8f)); }
                return p;
            }, new[] { black }, (r, e) => 0, 1f);
            // A coffered roof on deep beams, both ways.
            var roof = new List<Vector2>();
            for (int k = -4; k <= 3; k++)
            {
                await Slices.Breath;
                float x = k * 18f;
                roof.Add(new Vector2(x - 2.4f, Vault - 3.4f)); roof.Add(new Vector2(x + 2.4f, Vault - 3.4f)); roof.Add(new Vector2(x + 3.4f, Vault)); roof.Add(new Vector2(x + 14.6f, Vault));
            }
            Vector2[] vault = roof.ToArray(), beam = System.Array.ConvertAll(vault, v => new Vector2(v.x, Vault - 2.6f));
            await Slices.Breath;
            Loft("Vault", Period, Rows, r => r % 10 == 4 || r % 10 == 5 ? beam : vault, new[] { stone, pale }, (r, e) => e % 4 == 1 ? 1 : 0, -1f);
            Vector2[] wall = { new Vector2(64f, Water - 1f), new Vector2(62f, -11f), new Vector2(62f, -10f), new Vector2(64f, -9f), new Vector2(64f, 8f), new Vector2(60f, 10f), new Vector2(60f, 12f), new Vector2(65f, 13f), new Vector2(65f, Vault + 1f) };
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float side = s;
                Vector2[] mine = System.Array.ConvertAll(wall, p => new Vector2(p.x * side, p.y));
                Loft("Cistern Wall", Period, Rows / 4, r => mine, new[] { slime, stone, dark }, (r, e) => e < 2 ? 0 : e == 5 ? 2 : 1, side);
            }
            // The pillars: a slime line, a tide mark, and dry concrete to a flared head.
            Transform ranks = Node("Pillars", Vector3.zero);
            var foot = new MeshKit();
            var shaft = new MeshKit();
            var head = new MeshKit();
            await Slices.Breath;
            for (int c = -3; c <= 3; c++)
                for (int k = 0; k < 4 && c != 0; k++)
                {
                    var at = new Vector3(Mathf.Sign(c) * (18.5f + (Mathf.Abs(c) - 1) * 18f), 0f, (k + 0.6f) * Period / 4f);
                    Column(foot, at, new Vector4(Water - 2f, 3.6f, 5.6f, 1.4f), new Vector4(Water + 1.6f, 3.5f, 5.5f, 1.4f), new Vector4(Water + 2.6f, 2.5f, 4.5f, 1.1f), new Vector4(-6f, 2.4f, 4.4f, 1.1f));
                    Column(shaft, at, new Vector4(-6f, 2.4f, 4.4f, 1.1f), new Vector4(15f, 2.3f, 4.2f, 1.1f));
                    Column(head, at, new Vector4(-6.5f, 2.55f, 4.55f, 1.1f), new Vector4(-5.6f, 2.55f, 4.55f, 1.1f));
                    Column(head, at, new Vector4(15f, 2.6f, 4.5f, 1.1f), new Vector4(16f, 2.6f, 4.5f, 1.1f), new Vector4(20f, 4.6f, 6.4f, 1.4f), new Vector4(Vault, 4.8f, 6.6f, 1.4f));
                }
            Put(ranks, "Foot", foot, slime); Put(ranks, "Shaft", shaft, stone); Put(ranks, "Head", head, pale);
            await Slices.Breath;
            Strew(ranks, Period);
            // A catwalk along each front rank, over the water.
            Transform walk = Node("Catwalk", Vector3.zero);
            var grate = new Sculpt();
            var rails = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                float x = s * 14.6f, y = -11.6f;
                for (int k = 0; k < 44; k++)
                {
                    float z = (k + 0.5f) * Period / 44f;
                    grate.Box(new Vector3(x, y, z), new Vector3(1.7f, 0.12f, 2.1f));
                    if (k % 2 == 0) rails.Beam(new Vector3(x + s * 0.85f, y, z), new Vector3(x + s * 0.85f, y + 1.3f, z), 0.1f);
                    if (k % 4 == 0) rails.Beam(new Vector3(x + s * 0.8f, y - 0.1f, z), new Vector3(x + s * 2f, y - 2.4f, z), 0.2f).Beam(new Vector3(x - s * 0.7f, y - 0.1f, z), new Vector3(x + s * 2f, y - 2.4f, z), 0.16f);
                }
                for (int h = 1; h <= 2; h++) rails.Beam(new Vector3(x + s * 0.85f, y + h * 0.65f, 0f), new Vector3(x + s * 0.85f, y + h * 0.65f, Period), 0.08f);
                rails.Tube(new[] { new Vector3(x + s * 1.3f, y - 0.6f, 0f), new Vector3(x + s * 1.3f, y - 0.6f, Period) }, new[] { 0.32f, 0.32f }, 8);
            }
            Put(walk, "Grating", grate, steel); Put(walk, "Rails", rails, rust);
            await Slices.Breath;
            Strew(walk, Period);
            await Slices.Breath;
            for (int i = 0; i < 16; i++) Flood(i);
            await Slices.Breath;
            for (int i = 0; i < 8; i++) Inlet(i);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Riser(i);
        }

        /// <summary>A bank of floodlights on a pillar's face, its beam in the damp air and its light broken up on the water.</summary>
        void Flood(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (i % 4 < 2 ? 18.5f : 36.5f), y = 6f + 5f * Hash(i, 310);
            Transform t = Node("Floodlight", Vector3.zero);
            var frame = new Sculpt();
            var bulb = new Sculpt();
            frame.Beam(new Vector3(x - side * 2.3f, y + 1f, 0f), new Vector3(x - side * 3.4f, y + 1f, -0.4f), 0.3f).Box(new Vector3(x - side * 3.5f, y, -0.5f), new Vector3(0.9f, 2.6f, 2.8f), Quaternion.Euler(0f, 0f, side * 24f));
            for (int k = 0; k < 4; k++) bulb.Box(new Vector3(x - side * 4f, y - 0.2f + (k / 2 - 0.5f) * 1.1f, -0.5f + (k % 2 - 0.5f) * 1.3f), new Vector3(0.24f, 0.8f, 1f), Quaternion.Euler(0f, 0f, side * 24f));
            Put(t, "Lamp Frame", frame, dark);
            Put(t, "Lamps", bulb, cold);
            Item it = Stand(t, (i / 2 * 2 + 1.2f) * Span / 16f);
            Light(it, Glow(t, new Vector3(x - side * 4.6f, y, -1f), Vector3.zero, new Vector2(9f, 9f)), 0.6f);
            Light(it, Glow(t, new Vector3(x - side * 8f, y - 11f, 0f), new Vector3(0f, 0f, side * -20f), new Vector2(9f, 34f)), 0.13f);
            for (int k = 0; k < 3; k++) Light(it, Glow(t, new Vector3(x - side * (9f + 1.5f * Hash(i, 311 + k)), Water + 0.4f, -k * 5f), new Vector3(90f, 0f, 0f), new Vector2(7f - k * 1.6f, 5f)), 0.34f - 0.07f * k);
        }

        /// <summary>A storm main coming in high on the wall, flanged and stained, water arching out of it.</summary>
        void Inlet(int i)
        {
            float side = i % 2 * 2f - 1f, y = 4f + 7f * Hash(i, 320), bore = 3.2f + 1.2f * Hash(i, 321), x = side * 42.5f;
            Transform t = Node("Storm Main", Vector3.zero);
            var pipe = new Sculpt();
            var ring = new Sculpt();
            Quaternion q = Quaternion.FromToRotation(Vector3.up, Vector3.left * side);
            pipe.Lathe(new[] { new Vector2(bore, -24f), new Vector2(bore, 0f), new Vector2(bore * 0.86f, 0.1f), new Vector2(bore * 0.82f, -4f) }, 18, new Vector3(x, y, 0f), q);
            for (int k = 0; k < 4; k++) ring.Lathe(new[] { new Vector2(bore, -0.5f), new Vector2(bore * 1.18f, -0.4f), new Vector2(bore * 1.18f, 0.4f), new Vector2(bore, 0.5f) }, 18, new Vector3(x + side * (0.6f + k * 5.6f), y, 0f), q);
            for (int k = 0; k < 2; k++) ring.Beam(new Vector3(x + side * (5f + k * 9f), y - bore, 0f), new Vector3(x + side * (5f + k * 9f), Water - 1f, 0f), 0.9f).Beam(new Vector3(x + side * (5f + k * 9f), y - bore - 1f, 0f), new Vector3(x + side * (12f + k * 6f), Water, 0f), 0.4f);
            Put(t, "Main", pipe, rust); Put(t, "Flanges", ring, dark);
            Item it = Stand(t, (i + 0.1f) * Span / 8f);        // between two ranks of pillars
            Pour(it, new Vector3(x - side * 1.6f, y - bore * 0.3f, 0f), Water, bore * 1.7f, 5, 0.42f);
        }

        /// <summary>One of the lift pumps: a ribbed casing standing in the water, its motor above it, a bent delivery pipe going up into the roof.</summary>
        void Riser(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * (27.5f + 18f * (i % 3 / 2));
            Transform t = Node("Lift Pump", Vector3.zero);
            var casing = new Sculpt();
            var iron = new Sculpt();
            var trim = new Sculpt();
            var at = new Vector3(x, Water, 0f);
            casing.Lathe(new[] { new Vector2(4.4f, -1f), new Vector2(4.4f, 1f), new Vector2(3.4f, 2f), new Vector2(3.4f, 7f), new Vector2(4f, 7.6f), new Vector2(4f, 8.6f), new Vector2(2.6f, 9.4f), new Vector2(2.2f, 13f), new Vector2(2.5f, 13.4f), new Vector2(2.5f, 14f), new Vector2(0f, 14.6f) }, 16, at, Quaternion.identity);
            for (int k = 0; k < 12; k++) { float a = k * Tunnel.TwoPi / 12f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); iron.Box(at + d * 3.6f + Vector3.up * 4.5f, new Vector3(0.9f, 5f, 0.3f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)).Box(at + d * 2.5f + Vector3.up * 11.2f, new Vector3(0.7f, 3.2f, 0.2f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
            casing.Tube(new[] { at + new Vector3(side * 3f, 4.6f, 0f), at + new Vector3(side * 4.4f, 4.7f, 0f), at + new Vector3(side * 5f, 5.4f, 0f), at + new Vector3(side * 5.2f, 7.4f, 0f), at + new Vector3(side * 5.2f, Vault - Water, 0f) }, new[] { 1.5f, 1.5f, 1.5f, 1.5f, 1.5f }, 12);
            trim.Box(at + new Vector3(-side * 2.3f, 12.3f, -1.2f), new Vector3(0.5f, 0.5f, 1.1f));
            Put(t, "Casing", casing, i % 3 == 0 ? rust : steel); Put(t, "Ribs", iron, dark); Put(t, "Running Lamp", trim, red);
            Stand(t, (i + 0.85f) * Span / 6f);
        }

        /// <summary>The end wall of the Cistern: one round intake with the pump turning in it before the light, and pillars black against the glow.</summary>
        Transform GreatPump()
        {
            Transform end = Node("The Great Pump", Vector3.zero);
            var far = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); far[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.4f + 0.4f * u), Color.Lerp(t.Rock, t.Accent, 0.4f), u * u * 0.8f)); }
            Material black = Distant(t => t.Background * 0.7f), light = Distant(t => t.Accent * 1.5f);
            const float hole = 27f;
            // The light behind it, strongest at the middle.
            float[] rings = { 0f, 5f, 9f, 13f, 17f, 21f, 25f, hole };
            for (int i = 0; i + 1 < rings.Length; i++)
            {
                float u = 1f - i / (rings.Length - 1f);
                var k = new MeshKit();
                Modelled.Ring(k, Vector3.forward * 6f, rings[i], rings[i + 1], 0, 48, 48);
                Put(end, "Shaft Light", k, Distant(t => Color.Lerp(Color.Lerp(t.Fog, t.Accent, 0.18f), Color.Lerp(t.Accent, Color.white, 0.4f), u * u * 0.9f)));
            }
            impeller = Joint(end, new Vector3(0f, 0f, 1f));
            var blade = new Sculpt();
            for (int b = 0; b < 7; b++)
            {
                // Each blade broad and swept, thick at the root, twisted against its neighbours.
                float a0 = b * Tunnel.TwoPi / 7f;
                Vector3 P(float r, float w) { float a = a0 + 0.34f * (r / hole) * (r / hole) + w; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -3.6f * (w + 0.1f) - 1f); }
                for (int k = 0; k < 6; k++) { float r0 = 5f + k * 3.5f, r1 = r0 + 3.5f; blade.Face(P(r0, -0.16f), P(r1, -0.14f - k * 0.006f), P(r1, 0.2f - k * 0.008f), P(r0, 0.22f), Vector3.back); }
            }
            blade.Lathe(new[] { new Vector2(6.4f, 0f), new Vector2(6f, 2f), new Vector2(4f, 4f), new Vector2(0f, 5f) }, 20, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            Modelled.Relief(impeller, "Impeller", blade.Done("impeller"), new[] { black, far[0], far[1], far[3] }, new Vector3(0.3f, 0.75f, -0.2f), 0.1f);
            var body = new Sculpt();
            body.Lathe(new[] { new Vector2(hole - 1f, -4f), new Vector2(hole - 0.6f, 1.4f), new Vector2(hole + 1.4f, 3f), new Vector2(hole + 5f, 3f), new Vector2(hole + 7f, 0f), new Vector2(hole + 12f, -1f) }, 60, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            for (int k = 0; k < 30; k++) { float a = k * Tunnel.TwoPi / 30f; body.Box(new Vector3(Mathf.Cos(a) * (hole + 3f), Mathf.Sin(a) * (hole + 3f), -3.6f), new Vector3(2.4f, 1.6f, 1.6f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
            // Struts across the mouth that carry the shaft.
            for (int k = 0; k < 3; k++) { float a = (90f + k * 120f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); body.Beam(d * 4f + Vector3.back * 8f, d * (hole + 3f) + Vector3.back * 5f, 1.8f); }
            body.Lathe(new[] { new Vector2(4.6f, 6f), new Vector2(4.2f, 9.4f), new Vector2(0f, 10.6f) }, 18, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            Modelled.Relief(end, "Intake", body.Done("intake"), far, new Vector3(0.1f, 0.95f, -0.15f));
            var wall = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                wall.Box(new Vector3(s * 78f, 6f, 4f), new Vector3(80f, 80f, 1f));
                for (int k = 0; k < 5; k++) wall.Box(new Vector3(s * (43f + k * 14f), 4f, -6f - k * 3f), new Vector3(5.4f - k * 0.2f, 76f, 5f)).Box(new Vector3(s * (43f + k * 14f), 28f, -6f - k * 3f), new Vector3(10f, 8f, 8f));
            }
            wall.Box(new Vector3(0f, 41f, 4f), new Vector3(90f, 18f, 1f)).Box(new Vector3(0f, -42f, 3f), new Vector3(230f, 28f, 1f));
            Modelled.Relief(end, "End Wall", wall.Done("end wall"), new[] { far[0], far[0], far[1], far[2] }, new Vector3(0f, 0.6f, -0.5f), 0.16f);
            var lamps = new Sculpt();
            for (int k = -5; k <= 5; k++) lamps.Box(new Vector3(k * 6.6f, 33.4f - 0.05f * k * k, -4f), new Vector3(1.9f, 0.6f, 0.3f));
            Put(end, "Gantry Lamps", lamps, light);
            pumpLight = Glow(end, new Vector3(0f, 0f, -9f), Vector3.zero, Vector2.one * 96f);
            pumpMist = Glow(end, new Vector3(0f, -28f, -12f), Vector3.zero, new Vector2(190f, 46f));
            return end;
        }

        // ---------------------------------------------------------------- the outfall

        async void Outfall()
        {
            Transform g = Node("Outfall", Vector3.zero);
            await Slices.Breath;
            Mass(g, Bore((a, u) => Mathf.Min(17.2f / Mathf.Max(0.01f, Mathf.Abs(Mathf.Cos(a))), 14.9f / Mathf.Max(0.01f, Mathf.Abs(Mathf.Sin(a))), 19.6f) + 1.4f * u, a => 96f, -10f, 14f, 56, 0.6f, 3, (a, r, face) => face == 0 ? 0 : r < 24f ? 2 : 1), dark, stone, pale);
            var leaf = new Sculpt();
            var iron = new Sculpt();
            var lights = new Sculpt();
            // The sluice, hoisted clear: plate on deep ribs between two guide towers, its counterweights down.
            leaf.Box(new Vector3(0f, 23.6f, -13f), new Vector3(36f, 15.6f, 1.2f));
            await Slices.Breath;
            for (int k = 0; k < 6; k++) iron.Box(new Vector3(0f, 16.8f + k * 2.8f, -14.5f), new Vector3(35f, 0.8f, 2f));
            await Slices.Breath;
            for (int k = -4; k <= 4; k++) iron.Box(new Vector3(k * 4.2f, 23.6f, -14.2f), new Vector3(0.7f, 15f, 1.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                await Slices.Breath;
                leaf.Box(new Vector3(s * 20.6f, 6f, -14f), new Vector3(3.6f, 78f, 6f)).Box(new Vector3(s * 28f, 2f, -14f), new Vector3(6f, 10f, 5f));
                iron.Box(new Vector3(s * 18.9f, 6f, -14f), new Vector3(0.5f, 78f, 2.4f));
                for (int k = 0; k < 13; k++) iron.Box(new Vector3(s * 20.6f, -30f + k * 6f, -17.2f), new Vector3(3.9f, 0.9f, 0.8f));
                iron.Lathe(new[] { new Vector2(0f, -1f), new Vector2(3.6f, -1f), new Vector2(3.9f, -0.6f), new Vector2(3.3f, 0f), new Vector2(3.9f, 0.6f), new Vector2(3.6f, 1f), new Vector2(0f, 1f) }, 20, new Vector3(s * 24.4f, 42f, -14f), Along);
                iron.Beam(new Vector3(s * 28f, 42f, -14f), new Vector3(s * 28f, 7f, -14f), 0.34f).Beam(new Vector3(s * 20.8f, 42f, -18f), new Vector3(s * 16f, 31f, -15f), 0.34f);
                for (int k = 0; k < 4; k++) lights.Box(new Vector3(s * 20.6f, -9f + k * 8f, -17.8f), new Vector3(1.6f, 0.5f, 0.3f));
            }
            Put(g, "Sluice", leaf, steel); Put(g, "Ribs", iron, rust); Put(g, "Guide Lamps", lights, warm);
            await Slices.Breath;
            Portal(g);
        }

        // ---------------------------------------------------------------- the Interchange

        async void Interchange()
        {
            Palette();
            Vector2[] half = { new Vector2(0f, -14.2f), new Vector2(13f, Road), new Vector2(13.6f, -14.9f), new Vector2(14.6f, -14.9f), new Vector2(14.8f, -13.2f), new Vector2(17f, -13.2f), new Vector2(17.4f, Road), new Vector2(33f, Road), new Vector2(33.4f, -13.4f), new Vector2(35f, -13.4f), new Vector2(36.6f, 1f), new Vector2(38.4f, 1.4f), new Vector2(38.4f, 3f), new Vector2(39.4f, 3f), new Vector2(39.4f, 1f), new Vector2(130f, 0f) };
            var land = new Vector2[half.Length * 2 - 1];
            await Slices.Breath;
            for (int i = 0; i < half.Length; i++) { land[half.Length - 1 + i] = half[i]; land[half.Length - 1 - i] = new Vector2(-half[i].x, half[i].y); }
            await Slices.Breath;
            Loft("Cutting", Period, Rows, r => land, new[] { tar, pale, dark, stone }, (r, e) =>
            {
                int k = e >= half.Length - 1 ? e - half.Length + 1 : half.Length - 2 - e;
                return k == 1 || k == 2 ? 2 : k == 9 ? r % 5 == 0 ? 2 : 3 : k == 0 || k == 6 || k == 14 ? 0 : 1;
            }, 1f);
            await Slices.Breath;
            for (int i = 0; i < 6; i++) Haul(i);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Tower(i, 17f);
            await Slices.Breath;
            for (int i = 0; i < 9; i++) Flyover(i);
            await Slices.Breath;
            for (int i = 0; i < 14; i++) Mast(i);
            for (int i = 0; i < 8; i++)
            {
                await Slices.Breath;
                Transform t = Node("Rain", Vector3.zero), fall = Joint(t, Vector3.zero);
                int seed = i;
                Mesh streaks = Modelled.Cards("rain", 225, k =>
                {
                    int j = k % 75;     // the same drops three times over, so there is no seam as they fall
                    float x = 76f * (Hash(j, 330 + seed) - 0.5f), y = RainTall * (Hash(j, 340 + seed) + k / 75) - 26f, z = Span / 8f * Hash(j, 350 + seed);
                    return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, 0f, 3f), new Vector3(0.13f, 4.4f, 1f));
                });
                MeshRenderer r = Part(fall, "Rain", streaks, ray, Vector3.zero, Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
                rain.Add(new Rain { It = Stream(t, new Vector3(0f, 0f, Back + i * Span / 8f)), T = fall, R = r });
            }
        }

        /// <summary>A flyover sweeping across: a box girder bent like a bow and banked, on forked piers, with a parapet, lamps, and lorries crawling over.</summary>
        void Flyover(int i)
        {
            float up = 20f + 7f * (i % 3) + 3f * Hash(i, 360), bow = (Hash(i, 361) - 0.5f) * 60f, slope = 12f * (Hash(i, 362) - 0.5f), skew = 50f * (Hash(i, 363) - 0.5f);
            Transform t = Node("Flyover", Vector3.zero);
            var box = new MeshKit();
            var rail = new Sculpt();
            var lights = new Sculpt();
            var tails = new Sculpt();
            var pier = new MeshKit();
            const int cuts = 22;
            Vector3 At(float u) => new Vector3((u - 0.5f) * 190f, up + slope * (u - 0.5f) * 2f, bow * 4f * (u - 0.5f) * (u - 0.5f) + skew * (u - 0.5f) * 2f);
            Vector3 Side(float u) { Vector3 d = At(u + 0.01f) - At(u - 0.01f); return new Vector3(-d.z, 0f, d.x).normalized; }
            var skin = new Vector3[cuts + 1][];
            Vector2[] section = { new Vector2(-2.2f, -2.6f), new Vector2(2.2f, -2.6f), new Vector2(2.9f, -1.1f), new Vector2(5.4f, -0.4f), new Vector2(5.4f, 1.1f), new Vector2(4.9f, 1.1f), new Vector2(4.8f, 0f), new Vector2(-4.8f, 0f), new Vector2(-4.9f, 1.1f), new Vector2(-5.4f, 1.1f), new Vector2(-5.4f, -0.4f), new Vector2(-2.9f, -1.1f) };
            for (int k = 0; k <= cuts; k++) { float u = k / (float)cuts; Vector3 c = At(u), s = Side(u); skin[k] = System.Array.ConvertAll(section, p => c + s * p.x + Vector3.up * p.y); }
            Skin(box, skin);
            for (int k = 0; k < cuts * 2; k++)
            {
                float u = (k + 0.5f) / (cuts * 2f);
                Vector3 c = At(u), s = Side(u);
                if (k % 3 == 0)
                {
                    Vector3 post = c + s * 5.1f + Vector3.up;
                    rail.Beam(post, post + Vector3.up * 6f, 0.2f).Beam(post + Vector3.up * 6f, post + Vector3.up * 6.4f - s * 1.8f, 0.16f);
                    lights.Box(post + Vector3.up * 6.3f - s * 1.9f, new Vector3(0.8f, 0.2f, 0.8f));
                }
                if (Hash(k, 364 + i) > 0.55f) (k % 2 == 0 ? lights : tails).Box(c + s * (k % 2 == 0 ? 2.4f : -2.4f) + Vector3.up * 1.35f, new Vector3(0.5f, 0.3f, 0.5f));
                rail.Box(c - Vector3.up * 0.9f - s * 4.2f, new Vector3(0.3f, 0.9f, 0.3f));
            }
            // Piers only out beyond the lanes, each a stem forking to carry the girder.
            for (int s = -1; s <= 1; s += 2)
            {
                float u = 0.5f + s * (18.9f + (i % 2) * 24f) / 190f;
                Vector3 c = At(u);
                var foot = new Vector3(c.x, 0f, c.z);
                Column(pier, foot, new Vector4(Road - 1f, 1.7f, 3f, 0.6f), new Vector4(Road + 1.4f, 1.7f, 3f, 0.6f), new Vector4(Road + 2f, 1.3f, 2.2f, 0.5f), new Vector4(c.y - 8f, 1.2f, 2f, 0.5f), new Vector4(c.y - 2.4f, 1.4f, 4.8f, 0.5f));
            }
            Put(t, "Girder", box, i % 3 == 1 ? pale : stone); Put(t, "Piers", pier, stone); Put(t, "Posts", rail, dark); Put(t, "Road Lamps", lights, warm); Put(t, "Tail Lamps", tails, red);
            Stand(t, (i + 0.5f) * Span / 9f);
        }

        /// <summary>A lamp mast by the lane, sodium over the wet road.</summary>
        void Mast(int i)
        {
            float side = i % 2 * 2f - 1f, x = side * 16f, y = 13.6f;
            Transform t = Node("Lamp Mast", Vector3.zero);
            var iron = new Sculpt();
            var bulb = new Sculpt();
            iron.Tube(new[] { new Vector3(x, Road, 0f), new Vector3(x, -9f, 0f), new Vector3(x, y - 2f, 0f), new Vector3(x + side * 0.6f, y, 0f), new Vector3(x + side * 4f, y + 0.8f, 0f) }, new[] { 0.55f, 0.36f, 0.24f, 0.2f, 0.16f }, 8);
            iron.Box(new Vector3(x + side * 4.6f, y + 0.85f, 0f), new Vector3(2.4f, 0.3f, 0.9f)).Box(new Vector3(x, Road + 0.8f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
            bulb.Box(new Vector3(x + side * 4.6f, y + 0.62f, 0f), new Vector3(2f, 0.16f, 0.6f));
            Put(t, "Mast", iron, dark); Put(t, "Lamp", bulb, lamp);
            Item it = Stand(t, (i + 0.5f) * Span / 14f);
            Light(it, Glow(t, new Vector3(x + side * 4.6f, y, -0.8f), Vector3.zero, new Vector2(10f, 8f)), 0.55f);
            Light(it, Glow(t, new Vector3(x + side * 4f, Road + 0.5f, -3f), new Vector3(90f, 0f, 0f), new Vector2(8f, 22f)), 0.4f);
        }

        /// <summary>The Helix: a freight ramp wound round a tower, lorries climbing it, the city's upper decks spanning away from its head.</summary>
        Transform Helix()
        {
            Transform end = Node("The Helix", Vector3.zero);
            var far = new Material[FarTones];
            for (int i = 0; i < FarTones; i++) { float u = i / (FarTones - 1f); far[i] = Distant(t => Color.Lerp(Color.Lerp(t.Background, t.Fog, 0.5f + 0.5f * u), Color.Lerp(t.Rock, t.Accent, 0.35f), u * u * 0.8f)); }
            Material light = Distant(t => t.Accent * 1.5f), black = Distant(t => Color.Lerp(t.Background, t.Fog, 0.3f)), lead = Distant(t => new Color(1.5f, 1.45f, 1.3f));
            var core = new Sculpt();
            float top = HelixFoot + HelixPitch * HelixTurns;
            core.Lathe(new[] { new Vector2(15f, HelixFoot - 12f), new Vector2(14f, HelixFoot + 10f), new Vector2(12.6f, top), new Vector2(17f, top + 3f), new Vector2(17f, top + 6f), new Vector2(11f, top + 9f), new Vector2(10f, top + 20f), new Vector2(6f, top + 22f), new Vector2(5f, top + 38f), new Vector2(0f, top + 40f) }, 28, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 14; k++) { float a = k * Tunnel.TwoPi / 14f; core.Beam(new Vector3(Mathf.Cos(a) * 14.4f, HelixFoot - 10f, Mathf.Sin(a) * 14.4f), new Vector3(Mathf.Cos(a) * 13f, top, Mathf.Sin(a) * 13f), 1.2f); }
            const int per = 40;
            var lamps = new Sculpt();
            for (int k = 0; k < HelixTurns * per; k++)
            {
                float a = k * Tunnel.TwoPi / per, b = (k + 1) * Tunnel.TwoPi / per, y0 = HelixFoot + k * HelixPitch / per, y1 = y0 + HelixPitch / per;
                Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), out1 = (da + db) * 0.5f;
                Vector3 V(Vector3 d, float r, float y) => d * r + Vector3.up * y;
                core.Face(V(da, 23.4f, y0 - 0.4f), V(db, 23.4f, y1 - 0.4f), V(db, 23.4f, y1 + 1.6f), V(da, 23.4f, y0 + 1.6f), out1);
                core.Face(V(da, 13f, y0 - 1.8f), V(db, 13f, y1 - 1.8f), V(db, 23.4f, y1 - 0.4f), V(da, 23.4f, y0 - 0.4f), Vector3.down);
                if (k % 4 == 0 && out1.z < 0.2f) lamps.Box(V(da, 23.6f, y0 + 1.9f), Vector3.one * 0.5f);
                if (k % 8 == 0) core.Beam(V(da, 14f, y0 - 4.6f), V(da, 22f, y0 - 0.6f), 0.9f);
            }
            // Decks going off from it both ways, and the stub ends of ones never finished.
            for (int k = 0; k < 5; k++)
            {
                float y = HelixFoot + 6f + k * 13.5f, s = k % 2 * 2f - 1f;
                core.Box(new Vector3(s * 66f, y + 3f, 4f), new Vector3(96f, 2f, 8f), Quaternion.Euler(0f, 0f, s * 3f * (Hash(k, 370) - 0.3f)));
                for (int j = 0; j < 4; j++) core.Box(new Vector3(s * (34f + j * 20f), (y + HelixFoot) * 0.5f - 6f, 6f), new Vector3(2.4f, y - HelixFoot + 16f, 3f));
                for (int j = 0; j < 14; j++) lamps.Box(new Vector3(s * (26f + j * 5.8f), y + 5.2f, -0.6f), Vector3.one * 0.44f);
            }
            Modelled.Relief(end, "Ramps", core.Done("helix"), far, new Vector3(0.5f, -0.35f, -0.6f), 0.08f);
            var city = new Sculpt();
            for (int k = 0; k < 34; k++) { float x = (k - 16.5f) * 8f, h = 22f + 46f * Hash(k, 371) * (0.5f + Mathf.Abs(x) / 130f); city.Box(new Vector3(x, h * 0.5f - 30f, 26f), new Vector3(9f, h, 2f)).Box(new Vector3(x + 1f, h - 28f, 26f), new Vector3(4f, 6f + 10f * Hash(k, 372), 2f)); }
            Put(end, "City", city, black);
            Put(end, "Ramp Lamps", lamps, light);
            for (int k = 0; k < 26; k++) traffic.Add(Part(end, "Lorry", MeshKit.Box(Vector3.one), k % 3 == 0 ? lead : light, Vector3.zero, Vector3.zero, new Vector3(1.4f, 0.6f, 1.4f)));
            helixLight = Glow(end, new Vector3(0f, 8f, -26f), Vector3.zero, new Vector2(110f, 120f));
            helixGround = Glow(end, new Vector3(0f, -18f, -28f), Vector3.zero, new Vector2(210f, 44f));
            return end;
        }
    }
}
