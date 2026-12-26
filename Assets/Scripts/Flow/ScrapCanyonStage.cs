using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 66, SCRAP CANYON (RSG-T137): the breakers' yard at work. Crane magnets hold slabs of crushed hull over the way; each hums, lets go, and
    /// its slab comes down across the ring on its chains.
    /// </summary>
    static class ScrapCanyonStage
    {
        public static LevelDef Level()
        {
            LevelDef l = StageKit.Open(66);
            // T: across the top. D: across the bottom. L, R: down one side. P: one down each side, and the way between them.
            HazardStep Cranes(float delay, float gap, string rows) => new HazardStep().Add(delay, g => MagnetCranes.Create(g, gap, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "SSRSSRSS", Streams = 2, SpinTurns = -1.3f, EnterTime = 2.7f, FormationSpin = 0.28f, DiveEvery = 2.2f, FireEvery = 2.7f, ShotSpeed = 17f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "The magnets hum before they let go", 2.2f));
            l.Add(Cranes(0.1f, 1.6f, "TLDR"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RSSRSSRSSR", Also = "Ambusher WallCrawler", Streams = 2, SpinTurns = 1.5f, EnterTime = 2.5f, FormationSpin = 0.32f, DiveEvery = 1.9f, FireEvery = 2.4f, ShotSpeed = 17.5f, TimeLimit = 16f }));
            l.Add(new TogetherStep(
                Cranes(0.3f, 1.5f, "DTLRD"),
                new WaveStep(new WaveSpec { Pattern = "SPSSPS", Also = "Splitter", Streams = 2, SpinTurns = -1.2f, EnterTime = 2.8f, FormationSpin = 0.26f, DiveEvery = 3f, FireEvery = 3.2f, ShotSpeed = 16.5f, TimeLimit = 15f })));
            l.Add(new BannerStep("", "It won't stand much longer - watch the posts", 1.6f));
            l.Add(new GiveWayStep("RLBR", 2.5f));      // RSG-T301
            StageKit.Breather(l, "Loose salvage - free points", -1.6f);
            l.Add(new BannerStep("", "Two at a time now - fly between them", 1.8f));
            l.Add(Cranes(0.1f, 1.35f, "PTPDLPR"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "RSPSSRSPSSRSPS", Also = "Tether NetCaster", Streams = 3, SpinTurns = 1.6f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.38f, DiveEvery = 1.7f, FireEvery = 2f, ShotSpeed = 18f, TimeLimit = 20f }));
            StageKit.BossFight(l, 66, "Two cable drums are winding up behind you");
            return l;
        }
    }

    /// <summary>
    /// Gantry cranes over the gorge, each with a slab of crushed hull on its magnet. A couple of seconds off, the magnet starts to hum and flicker;
    /// then it lets go, the slab falls its length and brings up short on its chains, across the part of the ring under it.
    /// </summary>
    public sealed class MagnetCranes : Works9
    {
        const float Hum = 2.5f, Drop = 1.45f, Fall = 0.5f;          // seconds before you are level with it, and how long it is falling
        static readonly Color Coil = new Color(0.55f, 0.8f, 1f);

        sealed class Slab
        {
            public Vector2 At, Half;
            public float Rise, Tilt;
            public Transform T, Magnet;
            public readonly List<Transform> Chains = new List<Transform>();
            public MeshRenderer Ring, Glow;
        }
        sealed class Load { public readonly List<Slab> Slabs = new List<Slab>(); public bool Hums, Fell, Landed; }

        protected override float Deep => 2.3f;
        protected override float Early => 0.8f;
        protected override float Long => 6f;

        public static MagnetCranes Create(Game g, float gap, string rows)
        {
            var m = Begin<MagnetCranes>(g, "Magnet Cranes");
            float speed = Mathf.Max(1f, Brine.Rail);
            for (int i = 0; i < rows.Length; i++)
            {
                var load = new Load();
                float tilt = (i * 7 % 5 - 2) * 2.4f;
                void Hang(float x, float y, float w, float h, float rise) => load.Slabs.Add(new Slab { At = new Vector2(x, y), Half = new Vector2(w, h), Rise = rise, Tilt = tilt });
                switch (rows[i])
                {
                    case 'T': Hang(0f, 5.6f, 12.5f, 5f, 15f); break;
                    case 'D': Hang(0f, -5.8f, 12.5f, 5f, 24f); break;
                    case 'L': Hang(-6.6f, -0.5f, 4.6f, 10.5f, 23f); break;
                    case 'R': Hang(6.6f, -0.5f, 4.6f, 10.5f, 23f); break;
                    default: Hang(-8.5f, -0.5f, 4.6f, 10.5f, 23f); Hang(8.5f, -0.5f, 4.6f, 10.5f, 23f); break;
                }
                m.Rows.Add(new Row { S = First + 6f + i * gap * speed, N = i, Leg = i, Own = load });
            }
            foreach (bool wide in new[] { true, false }) Destroy(m.Crushed(wide, m.transform).gameObject);
            return m;
        }

        /// <summary>A slab two metres through at the size it is used: a ship pressed flat, course on course of plate with what was inside it squeezed
        /// out along the edges, banded with straps.</summary>
        Transform Crushed(bool wide, Transform on) => Copy(wide ? "wide slab" : "tall slab", on, t =>
        {
            Vector2 half = wide ? new Vector2(12.5f, 5f) : new Vector2(4.6f, 10.5f);
            Material Metal(float r, float g, float b, float tile) => Skins.Of(Surface.Plate, new Color(r, g, b), tile, 0.06f);
            Material[] skins = { Metal(0.36f, 0.21f, 0.13f, 3f), Metal(0.3f, 0.32f, 0.34f, 4f), Metal(0.42f, 0.16f, 0.1f, 3.4f), Metal(0.2f, 0.27f, 0.32f, 3f), Metal(0.44f, 0.38f, 0.27f, 4f) };
            Material iron = Metal(0.13f, 0.13f, 0.15f, 1.6f);
            float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + (wide ? 3.1f : 7.7f)) * 43758.55f, 1f);
            MeshKit.Child(t, "Heart", MeshKit.Box(new Vector3(half.x * 2f - 0.6f, half.y * 2f - 0.6f, 2.2f)), skins[0], Vector3.zero, Vector3.zero);
            // Plates on both faces, no two square to each other.
            int nx = wide ? 6 : 3, ny = wide ? 3 : 6, id = 0;
            for (int f = -1; f <= 1; f += 2)
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < ny; k++, id++)
                    {
                        float w = half.x * 2f / nx, h = half.y * 2f / ny;
                        var at = new Vector3(-half.x + (i + 0.5f) * w, -half.y + (k + 0.5f) * h, f * (1.15f + 0.25f * Hash(id)));
                        MeshKit.Child(t, "Plate", MeshKit.Box(new Vector3(w * 1.02f, h * 1.02f, 0.4f)), skins[(id * 3 + i) % skins.Length], at, new Vector3(9f * (Hash(id + 40) - 0.5f), 9f * (Hash(id + 80) - 0.5f), 7f * (Hash(id + 120) - 0.5f)));
                        if (id % 3 == 0) Smith.Of(id % 2 == 0 ? "SpaceExcalibur_Armor_01" : "CraizanStar_Armor2", skins[(id + 2) % skins.Length]).Fill(w * 0.7f, h * 0.6f, 0.5f).Put(t, at + new Vector3(0f, 0f, f * 0.3f), new Vector3(0f, 0f, 90f * Hash(id + 7)));
                    }
            // Frames and pipe squeezed out round the edge.
            for (int i = 0; i < 22; i++)
            {
                bool side = i % 2 == 0;
                float s = i % 4 < 2 ? 1f : -1f, u = Hash(i + 200) * 2f - 1f;
                var at = side ? new Vector3(s * half.x, u * half.y * 0.9f, Hash(i + 5) - 0.5f) : new Vector3(u * half.x * 0.9f, s * half.y, Hash(i + 5) - 0.5f);
                MeshKit.Child(t, "Edge", MeshKit.Box(side ? new Vector3(0.8f, 1.7f, 1.2f) : new Vector3(1.9f, 0.7f, 1.2f)), skins[i % skins.Length], at, new Vector3(0f, 0f, 34f * (Hash(i + 60) - 0.5f)));
            }
            int straps = wide ? 4 : 3;
            for (int i = 0; i < straps; i++)
            {
                float u = (i + 0.5f) / straps * 2f - 1f;
                Vector3 at = wide ? new Vector3(u * half.x, 0f, 0f) : new Vector3(0f, u * half.y, 0f), size = wide ? new Vector3(0.45f, half.y * 2f + 0.5f, 3.4f) : new Vector3(half.x * 2f + 0.5f, 0.45f, 3.4f);
                MeshKit.Child(t, "Strap", MeshKit.Box(size), iron, at, Vector3.zero);
            }
        });

        protected override void Build(Row r)
        {
            var load = (Load)r.Own;
            Material iron = Skins.Of(Surface.Plate, new Color(0.17f, 0.17f, 0.19f), 3f, 0.05f), paint = Skins.Of(Surface.Plate, new Color(0.5f, 0.36f, 0.1f), 3f, 0.06f), stripe = Skins.Of(Surface.Hazard, new Color(0.75f, 0.55f, 0.16f), 2.4f, 0.12f);
            Transform crane = Smith.Node(r.T, "Crane");
            Slab first = load.Slabs[0];
            float top = first.At.y + first.Half.y + first.Rise + 4.4f;
            for (int d = -1; d <= 1; d += 2)
            {
                MeshKit.Child(crane, "Girder", MeshKit.Box(new Vector3(52f, 1.1f, 0.8f)), paint, new Vector3(0f, top + 2.4f, d * 2f), Vector3.zero);
                MeshKit.Child(crane, "Rail", MeshKit.Box(new Vector3(52f, 0.8f, 1f)), iron, new Vector3(0f, top, d * 2f), Vector3.zero);
                for (int i = 0; i < 14; i++) MeshKit.Child(crane, "Brace", MeshKit.Box(new Vector3(0.3f, 3.2f, 0.4f)), paint, new Vector3((i - 6.5f) * 3.7f, top + 1.2f, d * 2f), new Vector3(0f, 0f, i % 2 == 0 ? 52f : -52f));
                for (int s = -1; s <= 1; s += 2) MeshKit.Child(crane, "Leg", MeshKit.Box(new Vector3(1.5f, 30f, 1.3f)), iron, new Vector3(s * 24.5f, top - 13f, d * 3f), new Vector3(d * 3f, 0f, 0f));
            }
            foreach (Slab s in load.Slabs)
            {
                MeshKit.Child(crane, "Trolley", MeshKit.Box(new Vector3(6f, 1.4f, 5.4f)), stripe, new Vector3(s.At.x, top - 0.5f, 0f), Vector3.zero);
                s.Magnet = Smith.Node(r.T, "Magnet", new Vector3(s.At.x, top - 3.2f, 0f));
                Transform body = Smith.Node(s.Magnet, "Body");
                Smith.Bit(body, "Case", Foundry.Lathe("yard magnet", 20, new Vector2(-1.1f, 0f), new Vector2(-1.1f, 1.1f), new Vector2(-0.7f, 1.4f), new Vector2(-0.4f, 2.9f), new Vector2(0.5f, 3.2f), new Vector2(0.9f, 3f), new Vector2(0.9f, 0f)), iron, Vector3.zero, new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 3; k++) { float a = k * Tunnel.TwoPi / 3f; Smith.Bit(body, "Hanger", MeshKit.Box(new Vector3(0.18f, 2.6f, 0.18f)), iron, new Vector3(Mathf.Cos(a) * 1.4f, 1.6f, Mathf.Sin(a) * 1.4f)); }
                Kitbash.Join(body);
                s.Ring = MeshKit.Child(s.Magnet, "Coil", Foundry.Lathe("yard magnet coil", 20, new Vector2(0.52f, 3.18f), new Vector2(0.6f, 3.34f), new Vector2(0.78f, 3.3f), new Vector2(0.82f, 3.05f)), Look.Glow(Coil, 1f), Vector3.zero, new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>();
                s.Glow = Lastlight.Glow(s.Magnet, new Vector3(0f, -0.6f, -3.4f), Coil, 11f, 1f).GetComponent<MeshRenderer>();
                s.T = Crushed(s.Half.x > s.Half.y, r.T);
                s.T.localRotation = Quaternion.Euler(0f, 0f, s.Tilt);
                // At the corners, outside the part of the ring that stays open.
                for (int e = -1; e <= 1; e += 2)
                    for (int d = -1; d <= 1; d += 2)
                        s.Chains.Add(MeshKit.Child(r.T, "Chain", Foundry.Rod("yard chain", 6, 0.16f, 0.16f, Vector3.zero, Vector3.forward), iron, Vector3.zero, Vector3.zero).transform);
            }
            Kitbash.Join(crane);
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            var load = (Load)r.Own;
            if (!load.Hums && t < Hum) { load.Hums = true; AudioHub.I.Play(Sfx.PowerUp, 0.7f, 0.32f); }
            float fallen = Mathf.Clamp01((Drop - t) / Fall), since = Mathf.Max(0f, Drop - Fall - t);
            if (!load.Fell && fallen > 0f) { load.Fell = true; AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.5f); }
            if (!load.Landed && fallen >= 1f)
            {
                load.Landed = true;
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.35f);
                Juice.I.Shake(0.22f);
                foreach (Slab s in load.Slabs) Effects.I.Debris(r.T.TransformPoint(new Vector3(s.At.x, s.At.y - s.Half.y, -1.5f)), new Color(0.45f, 0.3f, 0.2f), 7, 2f);
            }
            float humming = t < Hum && fallen <= 0f ? Mathf.InverseLerp(Hum, Drop, t) : 0f;
            // It brings up short and gives twice on its chains. It gives upward only, so it never hangs lower than where it kills.
            float give = fallen >= 1f ? 0.5f * Mathf.Abs(Mathf.Sin(since * 9f)) * Mathf.Exp(-since * 4.5f) : 0f;
            foreach (Slab s in load.Slabs)
            {
                float shiver = humming * 0.07f * Mathf.Sin(Clock * 90f + s.At.x);
                s.T.localPosition = new Vector3(s.At.x + shiver, s.At.y + s.Rise * (1f - fallen * fallen) + give, 0f);
                Look.Fade(s.Ring, Coil * (fallen > 0f ? 0.05f : 0.7f + humming * (1.6f + 1.2f * Mathf.Sin(Clock * 55f))), Color.black, 0.999f);
                s.Glow.transform.localScale = Vector3.one * (fallen > 0f ? 0.01f : 5f + 13f * humming);
                int k = 0;
                for (int e = -1; e <= 1; e += 2)
                    for (int d = -1; d <= 1; d += 2, k++)
                    {
                        Vector3 low = s.T.localPosition + s.T.localRotation * new Vector3(e * (s.Half.x - 0.4f), s.Half.y - 0.2f, d * 1.2f), high = new Vector3(low.x * 0.5f + s.At.x * 0.5f, s.Magnet.localPosition.y + 2.6f, d * 1.6f);
                        s.Chains[k].localPosition = low;
                        s.Chains[k].localRotation = Quaternion.LookRotation(high - low, Vector3.back);
                        s.Chains[k].localScale = new Vector3(1f, 1f, (high - low).magnitude);
                    }
            }
        }

        /// <summary>Where they come down to, whether or not they have yet.</summary>
        protected override bool Hits(Row r, Vector2 p, float hull, float later)
        {
            float clear = Clear(hull);
            foreach (Slab s in ((Load)r.Own).Slabs)
            {
                float a = -s.Tilt * Mathf.Deg2Rad;
                Vector2 q = p - s.At;
                q = new Vector2(q.x * Mathf.Cos(a) - q.y * Mathf.Sin(a), q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a));
                if (Mathf.Abs(q.x) < s.Half.x + 0.3f + clear && Mathf.Abs(q.y) < s.Half.y + 0.3f + clear) return true;
            }
            return false;
        }

        protected override float Lane(Row r, float t, float from)
        {
            for (int i = 0; i <= 40; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = from + s * i * Mathf.PI / 40f;
                    if (!Hits(r, Brine.At(a, Tunnel.RingRadius), HullHalf + 0.1f, t)) return Tunnel.Wrap(a);
                }
            return float.NaN;
        }
    }
}
