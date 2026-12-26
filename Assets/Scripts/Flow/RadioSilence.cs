using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    /// <summary>Stage 51, RADIO SILENCE (RSG-T134), called from Act06A: what waits among the salt, the pillars that come down across the lane without a sound,
    /// and what somebody cut in the cliff eleven years ago.</summary>
    public static class RadioSilence
    {
        public static LevelDef Stage()
        {
            LevelDef l = StageKit.Open(51);
            // A word to a stand of pillars: which side it falls from and how far over it comes to rest, in degrees. 46 is through the middle of the lane,
            // less passes over and on its own side, more passes under and across.
            HazardStep Falls(float delay, float every, params string[] rows) => new HazardStep().Add(delay, g => SaltFall.Create(g, every, rows));

            l.Add(new WaveStep(new WaveSpec { Pattern = "9D99D99D9", Also = "Ambusher", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.8f, FormationSpin = 0.2f, DiveEvery = 2.4f, FireEvery = 2.8f, ShotSpeed = 16f, TimeLimit = 15f }));
            l.Add(new BannerStep("", "Pillars falling - watch for dust at the foot", 2.4f));
            l.Add(Falls(0.1f, 2.7f, "L36", "R54", "L46"));
            l.Add(new WaveStep(new WaveSpec { Pattern = "99D99D99", Also = "Sniper Ambusher", Streams = 3, SpinTurns = -1.4f, EnterTime = 2.6f, FormationSpin = -0.3f, DiveEvery = 2.1f, FireEvery = 2.6f, ShotSpeed = 16.5f, TimeLimit = 17f }));
            l.Add(new TogetherStep(
                Falls(0.3f, 2.3f, "R46", "L36 R36", "L54", "R46", "L40 R52", "L46"),
                new WaveStep(new WaveSpec { Pattern = "9999", Also = "Flanker", Streams = 2, SpinTurns = 1.2f, EnterTime = 2.7f, DiveEvery = 3.2f, FireEvery = 99f, ShotSpeed = 16f, TimeLimit = 13f })));
            // The moment: his ship's name, and an arrow down.
            l.Add(new SceneStep(g => MeridianMark.Create(g), 8.5f));
            // Salt off the fallen pillars, banked across the pan (RSG-T309).
            Color salt = new Color(0.42f, 0.41f, 0.4f);
            l.Add(new BannerStep("", "Banks of loose salt - dig through", 1.8f));
            l.Add(new HazardStep()
                .Add(0.1f, g => Digs.Drift(g, 34f, salt, -22f, 4f, Digs.Crystals(-Mathf.PI * 0.5f)))
                .Add(3f, g => Digs.Drift(g, 34f, salt, -22f, 10f, Digs.Capsule(-Mathf.PI * 0.5f - 0.8f), Digs.Crystals(-Mathf.PI * 0.5f + 0.8f))));
            StageKit.Breather(l, "Nobody on the net - free points", 1.5f);
            l.Add(new WaveStep(new WaveSpec { Pattern = "9D9G9D9G9D9G", Also = "Decoy Sniper Ambusher", Streams = 3, SpinTurns = 1.7f, TwoRings = true, EnterTime = 2.5f, FormationSpin = 0.36f, DiveEvery = 1.8f, FireEvery = 2.1f, ShotSpeed = 17f, TimeLimit = 20f }));
            l.Add(new BannerStep("", "The whole stand is going", 1.8f));
            l.Add(Falls(0.1f, 1.95f, "L46", "R36 L54", "R46", "L36 R36", "L52", "L46 R46", "R40", "L36 R54", "R46"));
            StageKit.BossFight(l, 51, "Contact, no signal. All sound is going");
            return l;
        }
    }

    /// <summary>
    /// Stage 51's own hazard: salt pillars as tall as the cliffs, standing in pairs either side of the lane. The foot of one crushes, throws out dust,
    /// and the whole of it goes over, slowly and then fast, until it lies against its twin with the lane underneath, over, or either side of it.
    /// Nothing is heard of it.
    /// </summary>
    public sealed class SaltFall : Works9
    {
        sealed class Pillar { public float Side, Lie; public Transform Foot, Body; public MeshRenderer Dust; public float Next; public bool Struck; }

        const float Stand = 23f, Pan = -22f, Half = 2.15f, Apart = 9f;
        const float Starts = 2.75f, Takes = 1.75f;          // seconds before it is level with you that it lets go, and how long it takes to come down
        static readonly Color Pale = new Color(0.86f, 0.84f, 0.82f), Blush = new Color(1f, 0.72f, 0.64f);

        protected override float Deep => 5f;
        protected override float Middle => Apart * 0.25f;
        protected override float Long => 6f;
        protected override float Early => 0.8f;

        public static SaltFall Create(Game g, float every, string[] rows)
        {
            var d = Begin<SaltFall>(g, "Salt Fall");
            d.Lay(every, rows.Length, i => Array.ConvertAll(rows[i].Split(' '), s => new Pillar { Side = s[0] == 'L' ? -1f : 1f, Lie = float.Parse(s.Substring(1)) }));
            foreach (string s in new[] { "pillar", "foot" }) Destroy(d.Part(s, d.transform).gameObject);
            return d;
        }

        Transform Part(string key, Transform on) => Copy(key, on, t =>
        {
            Material salt = Skins.Of(Surface.Ice, new Color(0.4f, 0.39f, 0.375f), 7f, 0.22f), deep = Skins.Of(Surface.Ice, new Color(0.3f, 0.3f, 0.32f), 5f, 0.14f), edge = Look.Lit(new Color(0.66f, 0.65f, 0.63f), 0.34f);
            if (key == "pillar")
            {
                // From its foot up y: great cubes grown into one another, each a little off the last, with a clean bright edge where two meet.
                float y = 1f;
                for (int i = 0; y < 73f; i++)
                {
                    float h = 6.4f + 3.6f * Forms.Hash(i, 3), w = 3.5f + 0.75f * Forms.Hash(i, 5), turn = 14f * Forms.Hash(i, 7) - 7f;
                    var at = new Vector3(0.5f * (Forms.Hash(i, 9) - 0.5f), y + h * 0.5f, 0.6f * (Forms.Hash(i, 11) - 0.5f));
                    MeshKit.Child(t, "Cube", Foundry.Hull("salt cube " + i, new Foundry.Rib(-h * 0.5f - 0.5f, w * 0.94f, w * 0.9f, 0.24f), new Foundry.Rib(-h * 0.5f, w, w * 0.96f, 0.2f), new Foundry.Rib(h * 0.5f, w * 0.96f, w, 0.2f), new Foundry.Rib(h * 0.5f + 0.5f, w * 0.9f, w * 0.92f, 0.24f)), i % 3 == 1 ? deep : salt, at, new Vector3(-90f, turn, 0f));
                    MeshKit.Child(t, "Seam", MeshKit.Box(new Vector3(w * 1.02f, 0.16f, w * 1.02f)), edge, at + Vector3.up * h * 0.5f, new Vector3(0f, turn, 0f));
                    if (i % 2 == 0)
                    {
                        float c = 1.5f + 0.7f * Forms.Hash(i, 13);
                        MeshKit.Child(t, "Lesser cube", MeshKit.Box(new Vector3(c, c, c)), salt, at + new Vector3((i % 4 == 0 ? -1f : 1f) * 1.2f, h * 0.2f, -1.3f), new Vector3(8f, turn + 20f, 12f));
                    }
                    y += h;
                }
                return;
            }
            // What it stood on, worn to a waist and crushed.
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f, r = 2.1f + 1.3f * Forms.Hash(i, 21), c = 1.6f + 1.7f * Forms.Hash(i, 23);
                MeshKit.Child(t, "Rubble", MeshKit.Box(new Vector3(c, c, c)), i % 2 == 0 ? salt : deep, new Vector3(Mathf.Cos(a) * r, c * 0.25f, Mathf.Sin(a) * r), new Vector3(30f * Forms.Hash(i, 25), 70f * i, 25f * Forms.Hash(i, 27)));
            }
            MeshKit.Child(t, "Stump", Foundry.Hull("salt stump", new Foundry.Rib(-1f, 3.6f, 3.4f, 0.4f), new Foundry.Rib(0.6f, 2.7f, 2.6f, 0.4f), new Foundry.Rib(1.5f, 2.2f, 2.3f, 0.5f)), deep, Vector3.zero, new Vector3(-90f, 0f, 0f));
        });

        /// <summary>Two that fall together are one behind the other, so that they cross and don't meet.</summary>
        static float Behind(int k) => k * Apart * 0.5f;

        protected override void Build(Row r)
        {
            var all = (Pillar[])r.Own;
            for (int k = 0; k < all.Length; k++)
            {
                Pillar p = all[k];
                float z = Behind(k);
                p.Foot = Part("foot", r.T);
                p.Foot.localPosition = new Vector3(p.Side * Stand, Pan, z);
                p.Body = Part("pillar", r.T);
                p.Body.localPosition = new Vector3(p.Side * Stand, Pan + 0.6f, z);
                if (all.Length == 1)            // two that fall together come down across each other
                {
                    Transform twin = Part("pillar", r.T);
                    twin.localPosition = new Vector3(-p.Side * (Stand - 2f), Pan - 5f, z + 3.6f);
                    twin.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
                p.Dust = Signals.Light(r.T, "Dust", Look.HaloCard, new Vector3(p.Side * (Stand - 3f), Pan + 3f, z - 3.5f));
            }
        }

        /// <summary>How far over it is, so many seconds before it is level with you.</summary>
        static float Over(Pillar p, float t)
        {
            float u = Mathf.Clamp01((Starts - t) / Takes);
            if (u < 1f) return p.Lie * Mathf.Pow(u, 2.7f);
            float since = Starts - Takes - t;
            return p.Lie - 1.3f * Mathf.Abs(Mathf.Sin(since * 9f)) * Mathf.Exp(-since * 5f);         // it lands, lifts a hand's breadth and settles
        }

        protected override void Pose(Row r, float z, float t, float dt)
        {
            foreach (Pillar p in (Pillar[])r.Own)
            {
                float over = Over(p, t), crush = Mathf.Clamp01((Starts + 0.9f - t) / 0.9f), gone = Mathf.Clamp01((t + 0.2f) / 1.4f);
                // Before it goes it shudders on its foot.
                float shiver = crush > 0f && t > Starts ? 0.35f * crush * Mathf.Sin(Clock * 47f + p.Side) : 0f;
                p.Body.localRotation = Quaternion.Euler(0f, 0f, p.Side * (over + shiver));
                Signals.Tint(p.Dust, Blush * (0.85f * crush * gone));
                p.Dust.transform.localScale = new Vector3(5f + 3f * crush, 3.5f + 2f * crush, 1f);
                p.Next -= dt;
                if (crush > 0f && t > Starts - Takes && p.Next <= 0f)
                {
                    p.Next = 0.08f;
                    Effects.I.Debris(p.Foot.position + new Vector3(-p.Side * Random.Range(0f, 3f), 2f, -2f), Pale, 3, 1.8f);
                }
                if (p.Struck || t > Starts - Takes) continue;
                p.Struck = true;
                Vector3 hit = p.Body.TransformPoint(new Vector3(0f, (2f * Stand - 5f) / Mathf.Sin(p.Lie * Mathf.Deg2Rad), 0f));
                Effects.I.Debris(hit, Pale, 12, 2f);
                if (z < 60f) Juice.I.Shake(0.12f);
            }
        }

        protected override bool Hits(Row r, Vector2 at, float hull, float later) => Meets(r, at, Half + Clear(hull), later > 0f ? 0f : (r.S - Flown) / Mathf.Max(1f, Brine.Rail), later <= 0f);

        /// <summary>Is a place this near the middle line of one of them? level: only of one that is beside the ship now, since two that fall together stand one behind the other.</summary>
        bool Meets(Row r, Vector2 at, float near, float t, bool level)
        {
            var all = (Pillar[])r.Own;
            for (int k = 0; k < all.Length; k++)
            {
                if (level && Mathf.Abs(r.S - Flown + Behind(k)) > Half + 0.5f) continue;
                Pillar p = all[k];
                float a = Over(p, t) * Mathf.Deg2Rad;
                var way = new Vector2(-p.Side * Mathf.Sin(a), Mathf.Cos(a));
                Vector2 d = at - new Vector2(p.Side * Stand, Pan + 0.6f);
                if (Mathf.Abs(d.x * way.y - d.y * way.x) < near) return true;
            }
            return false;
        }

        protected override bool Shot(Row r, Vector2 p, Vector3 at, float t, int damage, Game game) => Meets(r, p, Half, t, false);
    }

    /// <summary>The moment of stage 51: a cliff face dressed flat, a mark cut in it sixty feet high, an arrow pointing down and one word. The way goes slowly past it.</summary>
    public sealed class MeridianMark : StageScene
    {
        const float From = 150f;
        Transform face;
        float gone;
        bool rung;

        public static void Create(Game g)
        {
            var s = Begin<MeridianMark>(g, "Meridian Mark");
            s.Build();
            s.Step(0f);
        }

        // Each letter as strokes on a grid one wide and one and a half high; a gap in x of 9 lifts the chisel.
        static readonly string[] Letters =
        {
            "0,0 0,1.5 .5,.7 1,1.5 1,0", "1,0 0,0 0,1.5 1,1.5|0,.78 .8,.78", "0,0 0,1.5 .9,1.5 .9,.8 0,.8|.35,.8 1,0", ".5,0 .5,1.5",
            "0,0 0,1.5 .6,1.5 1,1.1 1,.4 .6,0 0,0", ".5,0 .5,1.5", "0,0 .5,1.5 1,0|.2,.55 .8,.55", "0,0 0,1.5 1,0 1,1.5"
        };

        void Build()
        {
            face = Smith.Node(transform, "Cliff");
            Material salt = Skins.Of(Surface.Ice, new Color(0.4f, 0.39f, 0.375f), 14f, 0.24f), block = Skins.Of(Surface.Ice, new Color(0.33f, 0.33f, 0.34f), 9f, 0.16f);
            Material cut = Look.Lit(new Color(0.05f, 0.052f, 0.06f), 0.02f), lit = Look.Lit(new Color(0.95f, 0.8f, 0.74f), 0.75f);
            MeshKit.Child(face, "Face", MeshKit.Box(new Vector3(66f, 40f, 9f)), salt, new Vector3(50.5f, -1f, 4.5f), Vector3.zero);
            // The salt it was dressed out of, still standing round it.
            for (int i = 0; i < 15; i++)
            {
                float w = 7f + 8f * Forms.Hash(i, 2);
                bool top = i < 8;
                var at = top ? new Vector3(20f + i * 8.6f + w * 0.2f, 20f + 3f * Forms.Hash(i, 4), 5f) : new Vector3(21f + (i - 8) * 10f + w * 0.2f, -22f, 1f + 3f * Forms.Hash(i, 6));
                if (at.x - w * 0.75f < 15.5f) at.x = 15.5f + w * 0.75f;
                MeshKit.Child(face, "Block", MeshKit.Box(new Vector3(w, w * 1.1f, w)), i % 3 == 0 ? salt : block, at, new Vector3(6f * Forms.Hash(i, 8) - 3f, 24f * Forms.Hash(i, 10) - 12f, 10f * Forms.Hash(i, 12) - 5f));
            }
            Sculpt dark = new Sculpt(), edge = new Sculpt();
            void Stroke(Vector2 a, Vector2 b, float wide)
            {
                Vector2 on = (b - a).normalized * wide * 0.5f, side = new Vector2(-on.y, on.x);
                void Lay(Sculpt s, Vector2 off, float z) => s.Face(V(a - on - side + off, z), V(a - on + side + off, z), V(b + on + side + off, z), V(b + on - side + off, z), Vector3.back);
                Lay(dark, Vector2.zero, -0.08f);
                Lay(edge, new Vector2(0.17f, -0.2f), -0.04f);       // the lower lip of the cut, which has the sun
            }
            const float size = 5.1f, step = 6.55f, left = 21.5f, foot = 6.2f;
            for (int i = 0; i < Letters.Length; i++)
                foreach (string line in Letters[i].Split('|'))
                {
                    Vector2[] p = Array.ConvertAll(line.Split(' '), s => { string[] n = s.Split(','); return new Vector2(left + i * step + size * float.Parse(n[0], System.Globalization.CultureInfo.InvariantCulture), foot + size * float.Parse(n[1], System.Globalization.CultureInfo.InvariantCulture)); });
                    for (int k = 0; k + 1 < p.Length; k++) Stroke(p[k], p[k + 1], 0.95f);
                }
            var tip = new Vector2(44f, -15.4f);
            Stroke(new Vector2(44f, 2.8f), tip, 1.7f);
            Stroke(tip + new Vector2(-6.2f, 7f), tip, 1.7f);
            Stroke(tip + new Vector2(6.2f, 7f), tip, 1.7f);
            MeshKit.Child(face, "Lip", edge.Done("mark lip"), lit, Vector3.zero, Vector3.zero);
            MeshKit.Child(face, "Cut", dark.Done("mark cut"), cut, Vector3.zero, Vector3.zero);
            Kitbash.Join(face);
        }

        static Vector3 V(Vector2 p, float z) => new Vector3(p.x, p.y, z);

        protected override void Step(float dt)
        {
            gone += Rail * dt;
            float z = From - gone;
            if (z < -20f) { Destroy(gameObject); return; }
            Railscape rail = Railscape.I;
            // It is worth slowing for.
            if (rail != null) rail.SpeedScale = Mathf.Lerp(1f, 0.52f, Tunnel.EaseInOut((From - 8f - z) / 30f) * Tunnel.EaseInOut((z + 12f) / 26f));
            Brine.OnRail(face, z, 9f);
            if (rung || z > 78f) return;
            rung = true;
            AudioHub.I.Play(Sfx.Ping, 0.35f, 0.3f);
        }

        protected override void OnDestroy()
        {
            if (Railscape.I != null) Railscape.I.SpeedScale = 1f;
            Brine.Release(gameObject);
        }
    }
}
