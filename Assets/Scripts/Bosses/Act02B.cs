using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of campaign stages 16 to 20 (RSG-T127). They are put in the catalogue by Flow/Act02B.cs.

    // ================================================================ 16

    /// <summary>
    /// THE MILLSTONES. Two armoured discs the size of a town, face to face above and below you, spiral grooves cut in the stone
    /// between them and one white-hot axle through both. They shut on the ring from above and below and turn; only the grooves
    /// are deep enough to sit in. When they part to grind again the axle is bare, and that is all that holds them together.
    /// </summary>
    public sealed class Millstones : KitBoss
    {
        static readonly Color Stone = new Color(0.33f, 0.315f, 0.34f), Armour = new Color(0.21f, 0.2f, 0.235f), Brass = new Color(0.25f, 0.175f, 0.09f), Axle = new Color(1f, 0.52f, 0.1f), Heat = new Color(1f, 0.3f, 0.06f);
        const float Wide = 7.6f;
        readonly Transform[] tilt = new Transform[2], disc = new Transform[2];
        readonly List<MeshRenderer> heat = new List<MeshRenderer>();
        Transform wedge, stump, backlight, shaft;
        Timed open;
        float apart = 4.4f, want = 4.4f, pace = 5f, turning = 0.7f, grit;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.42f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.86f;
            backlight = Around.Backlight(Hull, new Color(0.85f, 0.6f, 0.3f), 0.34f, R * 4.6f);
            for (int i = 0; i < 2; i++)
            {
                tilt[i] = Smith.Node(Hull, i == 0 ? "Upper Stone" : "Lower Stone");
                tilt[i].localScale = Vector3.one * 1.18f;
                disc[i] = Smith.Node(tilt[i], "Disc");
                Disc(disc[i], i);
            }
            // The axle: a column of plates and light from stone to stone.
            shaft = NewNode("Axle");
            Lamp(shaft, new Sculpt().Lathe(new[] { new Vector2(0f, -4.6f), new Vector2(0.62f, -4.6f), new Vector2(0.62f, -1.5f), new Vector2(0.95f, -1.1f), new Vector2(0.95f, 1.1f), new Vector2(0.62f, 1.5f), new Vector2(0.62f, 4.6f), new Vector2(0f, 4.6f) }, 10, Vector3.zero, Quaternion.identity).Done("axle"), Vector3.zero);
            var collars = new Sculpt();
            for (int k = -3; k <= 3; k++) if (k != 0) collars.Lathe(new[] { new Vector2(0.66f, -0.16f), new Vector2(1.02f, -0.12f), new Vector2(1.02f, 0.12f), new Vector2(0.66f, 0.16f) }, 10, new Vector3(0f, k * 1.12f, 0f), Quaternion.identity);
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f + 0.4f; Vector3 o = new Vector3(Mathf.Cos(a) * 1.3f, 0f, Mathf.Sin(a) * 1.3f); collars.Beam(o + Vector3.down * 4.6f, o + Vector3.up * 4.6f, 0.2f); }
            Forms.Put(shaft, "Collars", collars, Yard.Armour(Brass, 1.4f));
            Core = new Part { Name = "Axle", T = shaft, Hp = 100, Max = 100, Color = Axle, Size = 2.4f };
            Guard(open = new Timed(3.6f), Core);
        }

        /// <summary>One stone, its grinding face at y 0 and its back at +y.</summary>
        void Disc(Transform on, int n)
        {
            // Its body: rock at the face, steel round the rim, a stepped fortress on its back.
            var rock = new Sculpt().Lathe(new[] { new Vector2(1.5f, 0.25f), new Vector2(Wide * 0.94f, 0f), new Vector2(Wide * 0.97f, 0.9f), new Vector2(1.5f, 1f) }, 28, Vector3.zero, Quaternion.identity);
            // Grooves: the lands between them stand proud, curling out from the hub.
            for (int k = 0; k < 9; k++)
                for (int i = 0; i < 6; i++)
                {
                    float u = i / 6f, v = (i + 1f) / 6f, a = k * Tunnel.TwoPi / 9f + 1.15f * u, b = k * Tunnel.TwoPi / 9f + 1.15f * v, p = Mathf.Lerp(1.9f, Wide * 0.93f, u), q = Mathf.Lerp(1.9f, Wide * 0.93f, v), wp = 0.36f, wq = 0.36f;
                    Vector3 A(float ang, float r, float y) => new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                    Vector3 c = A((a + b) * 0.5f + wp * 0.5f, (p + q) * 0.5f, 0.2f);
                    rock.Face(A(a, p, -0.34f), A(b, q, -0.34f), A(b + wq, q, -0.34f), A(a + wp, p, -0.34f), Vector3.down);
                    rock.Face(A(a, p, -0.34f), A(b, q, -0.34f), A(b, q, 0.2f), A(a, p, 0.2f), A((a + b) * 0.5f, (p + q) * 0.5f, 0f) - c).Face(A(a + wp, p, -0.34f), A(b + wq, q, -0.34f), A(b + wq, q, 0.2f), A(a + wp, p, 0.2f), A((a + b) * 0.5f + wp, (p + q) * 0.5f, 0f) - c);
                }
            Forms.Put(on, "Stone", rock, Skins.Of(Surface.Rock, n == 0 ? Stone : Stone * 0.85f, 3.4f, 0.07f));
            var hot = new Sculpt();
            for (int k = 0; k < 9; k++)
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 5f, v = (i + 1f) / 5f, a = k * Tunnel.TwoPi / 9f + 1.15f * u - 0.07f, b = k * Tunnel.TwoPi / 9f + 1.15f * v - 0.07f, p = Mathf.Lerp(2f, Wide * 0.9f, u), q = Mathf.Lerp(2f, Wide * 0.9f, v);
                    float w = 0.05f * (1f - u * 0.6f);
                    hot.Face(new Vector3(Mathf.Cos(a - w) * p, -0.03f, Mathf.Sin(a - w) * p), new Vector3(Mathf.Cos(b - w) * q, -0.03f, Mathf.Sin(b - w) * q), new Vector3(Mathf.Cos(b + w) * q, -0.03f, Mathf.Sin(b + w) * q), new Vector3(Mathf.Cos(a + w) * p, -0.03f, Mathf.Sin(a + w) * p), Vector3.down);
                }
            heat.Add(Forms.Put(on, "Heat", hot, Look.Glow(Heat, 1.5f)).GetComponent<MeshRenderer>());
            Sculpt steel = new Sculpt(), brass = new Sculpt(), lit = new Sculpt();
            const int teeth = 18;
            for (int k = 0; k < teeth; k++)
            {
                if (n == 0 && k >= 15) continue;       // that part of the rim is the piece that breaks off
                RimTooth(k == 7 && n == 1 ? null : steel, brass, lit, k * 360f / teeth, k);
            }
            steel.Lathe(new[] { new Vector2(0f, 2.9f), new Vector2(2.3f, 2.9f), new Vector2(2.6f, 2.2f), new Vector2(3.4f, 2.1f), new Vector2(3.7f, 1.5f), new Vector2(5.4f, 1.4f), new Vector2(5.7f, 0.9f), new Vector2(7f, 0.85f) }, 18, Vector3.zero, Quaternion.identity);
            for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f + 0.3f; Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f); steel.Box(q * new Vector3(4.6f, 1.9f, 0f), new Vector3(2.8f, 1.1f, 1f), q).Box(q * new Vector3(2.9f, 2.7f, 0f), new Vector3(1.2f, 1f, 0.8f), q); }
            Forms.Put(on, "Armour", steel, Yard.Armour(n == 0 ? Armour : Armour * 0.85f, 2.4f, new Color(1f, 0.62f, 0.25f) * 0.9f));
            Forms.Put(on, "Brass", brass, Yard.Armour(Brass, 1.6f));
            Forms.Put(on, "Ports", lit, Look.Glow(new Color(1f, 0.66f, 0.28f), 1.5f));
            // Towers on its back, the old fortress, leaning with the spin.
            var town = new Sculpt();
            for (int k = 0; k < 11; k++) { float a = k * 2.4f + n, r = 2.8f + 3.2f * Forms.Hash(k, n), h = 0.9f + 1.5f * Forms.Hash(n + 3, k); town.Box(new Vector3(Mathf.Cos(a) * r, 1.4f + h * 0.5f, Mathf.Sin(a) * r), new Vector3(0.6f + 0.5f * Forms.Hash(k, 5), h + 0.8f, 0.6f), Quaternion.Euler(0f, k * 37f, 0f)); }
            Forms.Put(on, "Fortress", town, Skins.Of(Surface.Windows, new Color(0.15f, 0.145f, 0.165f), 3f, 0.05f, new Color(1f, 0.65f, 0.3f) * 0.9f));
            if (n > 0) return;
            wedge = Smith.Node(on, "Loose Rim");
            Sculpt ws = new Sculpt(), wb = new Sculpt(), wl = new Sculpt();
            for (int k = 15; k < teeth; k++) RimTooth(ws, wb, wl, k * 360f / teeth, k);
            Forms.Put(wedge, "Armour", ws, Yard.Armour(Armour, 2.4f));
            Forms.Put(wedge, "Brass", wb, Yard.Armour(Brass, 1.6f));
            stump = Smith.Node(on, "Broken Rim");
            var torn = new Sculpt();
            for (int k = 0; k < 9; k++) { float a = -(300f + k * 6.4f) * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); torn.Thorn(d * (Wide * 0.95f) + Vector3.up * (0.3f + 0.5f * (k % 2)), d * (0.5f + 0.9f * Forms.Hash(k)), new Vector3(0f, 0.3f, 0f), 0.14f); }
            Forms.Put(stump, "Torn Steel", torn, Yard.Armour(Yard.Dark, 1f));
            Forms.Put(stump, "Fire", new Sculpt().Box(Quaternion.Euler(0f, 325f, 0f) * new Vector3(Wide * 0.97f, 0.5f, 0f), new Vector3(0.12f, 0.4f, 3.6f), Quaternion.Euler(0f, 325f, 0f)), Look.Glow(Heat, 1.8f));
            stump.gameObject.SetActive(false);
        }

        static void RimTooth(Sculpt steel, Sculpt brass, Sculpt lit, float deg, int k)
        {
            Quaternion q = Quaternion.Euler(0f, deg, 0f);
            float len = k % 3 == 0 ? 1.5f : 0.9f;
            steel?.Box(q * new Vector3(Wide, 0.55f, 0f), new Vector3(0.9f, 1.9f, 2.3f), q).Box(q * new Vector3(Wide + 0.3f + len * 0.5f, 0.5f, 0f), new Vector3(len, 1f, 1.25f), q);
            brass.Box(q * new Vector3(Wide + 0.48f, 1.2f, 0f), new Vector3(0.12f, 0.2f, 2.1f), q).Box(q * new Vector3(Wide + 0.3f + len, 0.5f, 0f), new Vector3(0.24f, 1.2f, 1.4f), q);
            if (k % 2 == 0) lit.Box(q * new Vector3(Wide + 0.47f, 0.2f, 0.85f), new Vector3(0.08f, 0.14f, 0.3f), q).Box(q * new Vector3(Wide + 0.47f, 0.2f, -0.85f), new Vector3(0.08f, 0.14f, 0.3f), q);
        }

        MillFaces Shut(float[] grooves, float rate, float warn, float hold)
        {
            want = 0.75f; pace = 4.4f / warn; turning = rate * 1.6f;
            MillFaces f = MillFaces.Create(G.HazardRoot, grooves, rate, warn, hold);
            G.AddHazard(f);
            return f;
        }

        IEnumerator Draw(float seconds)
        {
            want = 4.4f; pace = 9f; turning = 0.5f;
            yield return Wait(0.35f);
            open.Show(seconds);
            AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? -1f : 1f, at = G.Player.Angle;
            // They swing wide first, so you see it coming.
            want = 5.6f; pace = 4f;
            Warn();
            yield return Wait(0.5f);
            if (!Halved)
            {
                float g = at + way * Random.Range(0.35f, 0.8f);
                yield return Until(Shut(new[] { g, g + Mathf.PI }, way * 0.62f, 1.35f, 2.6f));
            }
            else
            {
                // One groove, and then the only groove is across the ring.
                float g = at + way * 0.4f;
                yield return Until(Shut(new[] { g }, way * 0.5f, 1.25f, 1.9f));
                yield return Until(Shut(new[] { g + way * 0.5f * 1.9f + Mathf.PI }, -way * 0.7f, 1.15f, 2.1f));
            }
            yield return Draw(4.1f);
            // Grit from between the stones while they are apart.
            for (int i = 0; i < 3; i++)
            {
                float a = G.Player.Angle;
                for (int k = -1; k <= 1; k++) G.Shots.FireEnemy(CentrePos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), -2f), a + k * (Halved ? 0.5f : 0.62f) + 0.12f * (i % 2), 14f, 1.4f);
                Effects.I.Debris(CentrePos + Vector3.back * 3f, Stone * 1.8f, 5, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.4f);
                yield return Wait(1.05f);
            }
            yield return Wait(0.6f);
        }

        protected override void OnHalved()
        {
            Vector3 at = wedge.TransformPoint(Quaternion.Euler(0f, 325f, 0f) * new Vector3(Wide, 0.5f, 0f));
            Vfx.I.Fireball(at, 2.6f, Axle);
            Breakup.I.Wreck(wedge, at, (at - CentrePos).normalized * 4f, 1.4f, 2f, 0.5f, 26);
            wedge.gameObject.SetActive(false);
            stump.gameObject.SetActive(true);
            foreach (MeshRenderer h in heat) h.sharedMaterial = Look.Glow(Heat, 2.2f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
            Juice.I.Shake(0.7f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Dying) return;
            CoreOpen = open.Open(Core);
            float was = apart;
            apart = Mathf.MoveTowards(apart, want, dt * pace);
            if (was > 0.76f && apart <= 0.76f) { AudioHub.I.Play(Sfx.BigBoom, 0.6f, 0.5f); Juice.I.Shake(0.35f); }
            grit -= dt;
            if (apart < 1f && grit <= 0f)
            {
                grit = 0.06f;
                float a = Random.value * Tunnel.TwoPi;
                Effects.I.Sparks(CentrePos + new Vector3(Mathf.Cos(a) * Wide, Random.Range(-0.3f, 0.3f), -Mathf.Abs(Mathf.Sin(a)) * Wide), Axle, 2);
            }
            for (int i = 0; i < 2; i++)
            {
                float up = i == 0 ? 1f : -1f, lean = Mathf.Lerp(6f, 21f, Mathf.InverseLerp(0.75f, 4.4f, apart)), rock = (Halved && i == 0 ? 3.5f : 1.2f) * Mathf.Sin(FightTime * 1.3f + i);
                tilt[i].localPosition = new Vector3(0f, up * apart, 0f);
                tilt[i].localRotation = Quaternion.Euler(-up * lean, 0f, (i == 0 ? 0f : 180f) + rock);
                disc[i].Rotate(0f, (i == 0 ? 1f : -1f) * turning * Mathf.Rad2Deg * dt * up, 0f, Space.Self);
            }
            float k = Mathf.Clamp01(apart / 4.4f);
            shaft.localScale = new Vector3(1f, Mathf.Max(0.12f, k), 1f);
            shaft.localRotation = Quaternion.Euler(0f, FightTime * 90f, 0f);
        }

        protected override IEnumerator Die()
        {
            // The axle shears; then there is nothing between the stones, and they part.
            AudioHub.I.Play(Sfx.BigBoom, 1f, 1.1f);
            Vfx.I.Fireball(CentrePos + Vector3.back * 2f, 4.4f, Axle);
            Breakup.I.Wreck(shaft, CentrePos, Vector3.back * 3f, 1.7f, 1.8f, 0.4f, 30);
            shaft.gameObject.SetActive(false);
            Juice.I.Flash(new Color(1f, 0.8f, 0.5f), 0.4f);
            Juice.I.Shake(0.9f);
            foreach (MeshRenderer h in heat) h.sharedMaterial = Look.Glow(Heat * 0.5f, 0.7f);
            float next = 0.3f;
            for (float t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, e = Mathf.Min(1f, t * 0.6f);
                for (int i = 0; i < 2; i++)
                {
                    float up = i == 0 ? 1f : -1f;
                    tilt[i].localPosition += new Vector3(up * 0.5f, up * 1.5f, 1.1f) * (dt * e);
                    tilt[i].Rotate(new Vector3(-7f * up, 2f, 9f) * (dt * e), Space.World);
                    disc[i].Rotate(0f, 30f * (1f - t / 4.2f) * dt, 0f, Space.Self);
                }
                next -= dt;
                if (next <= 0f)
                {
                    next = 0.3f;
                    Transform d = disc[Random.Range(0, 2)];
                    float a = Random.value * Tunnel.TwoPi;
                    Vfx.I.Fireball(d.TransformPoint(new Vector3(Mathf.Cos(a) * 5f, 1f, Mathf.Sin(a) * 5f)), Random.Range(0.8f, 1.5f), Axle);
                    AudioHub.I.Play(Sfx.Boom, 0.45f, Random.Range(0.4f, 0.6f));
                }
                yield return null;
            }
        }
    }

    /// <summary>The Millstones' faces, shut on the ring from above and below. Then they turn, and carry their grooves round with them.</summary>
    public sealed class MillFaces : Standing
    {
        const float Inner = 0.62f, Half = 0.33f, Away = 1.95f;
        static readonly Color Rock = new Color(0.36f, 0.34f, 0.37f);
        float[] grooves;
        float rate;
        readonly Transform[] halves = new Transform[2];
        Transform model;
        MeshRenderer lamps;

        public static MillFaces Create(Transform parent, float[] grooves, float rate, float warn, float hold)
        {
            MillFaces f = New<MillFaces>(parent, "Mill Faces", warn, hold, true);
            f.grooves = Array.ConvertAll(grooves, Tunnel.Wrap); f.rate = rate;
            f.model = Smith.Node(f.transform, "Stones");
            f.model.localScale = Vector3.one * Tunnel.RingRadius;
            for (int h = 0; h < 2; h++)
            {
                Transform t = f.halves[h] = Smith.Node(f.model, h == 0 ? "Upper Face" : "Lower Face");
                Sculpt stone = new Sculpt(), hot = new Sculpt(), steel = new Sculpt();
                const int n = 26;
                for (int i = 0; i < n; i++)
                {
                    float a = h * Mathf.PI + i * Mathf.PI / n, b = a + Mathf.PI / n, m = (a + b) * 0.5f;
                    bool cut = f.InGroove(m, 0f);
                    Yard.Tooth(stone, a, b, cut ? 1.24f : Inner + 0.1f * Forms.Hash(i, h), cut ? 1.32f : 0.82f, 2.5f, 0.42f, i + h * 40);
                    if (!cut && i % 5 == 2) hot.Beam(Yard.At(m, 0.76f + 0.05f * (i % 3), -0.27f), Yard.At(m + 0.05f, 1.3f, -0.29f), 0.02f);
                    if (i % 4 == 1) steel.Box(Yard.At(m, 1.72f, -0.24f), new Vector3(0.5f, 0.2f, 0.12f), Forge.Turn(m * Mathf.Rad2Deg));
                }
                Forms.Put(t, "Stone", stone, Skins.Grown(Surface.Rock, Rock, 0.75f, 0.07f));
                Forms.Put(t, "Heat", hot, Look.Glow(new Color(1f, 0.3f, 0.06f), 1.4f));
                Forms.Put(t, "Bands", steel, Skins.Grown(Surface.Plate, Yard.Iron, 0.9f, 0.06f));
            }
            var lamp = new Sculpt();
            foreach (float g in f.grooves) for (int e = -1; e <= 1; e += 2) lamp.Beam(Yard.At(g + e * (Half + 0.045f), 0.8f, -0.31f), Yard.At(g + e * (Half + 0.045f), 1.22f, -0.31f), 0.026f);
            f.lamps = Forms.Put(f.model, "Groove Lamps", lamp, Look.Glow(Yard.Gold, 1.8f)).GetComponent<MeshRenderer>();
            f.Draw(0f);
            return f;
        }

        float Turned(float at) => rate * Mathf.Max(0f, at - WarnTime - 0.15f);
        bool InGroove(float a, float hull) { foreach (float g in grooves) if (Mathf.Abs(Tunnel.Delta(g, a)) < Half + 0.01f - hull) return true; return false; }
        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            return d > Inner + 0.04f - hull && !(d < 1.25f && InGroove(Mathf.Atan2(p.y, p.x) - Turned(at), hull / Mathf.Max(0.3f, d)));
        }

        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 1.05f || Age > LiveTo) return float.NaN;
            float best = float.NaN, d = 99f;
            foreach (float g in grooves) { float a = Tunnel.Wrap(g + Turned(Age + 0.1f)), k = Mathf.Abs(Tunnel.Delta(a, angle)); if (k < d) { d = k; best = a; } }
            return best;
        }

        protected override void Draw(float dt)
        {
            // Down hard at the last: the light in the grooves shows first where they will be.
            float off = Age < WarnTime ? Away * (1f - Mathf.Pow(Warned01, 2.6f)) : Away * Tunnel.EaseInOut(Left01);
            for (int h = 0; h < 2; h++) halves[h].localPosition = new Vector3(0f, (h == 0 ? 1f : -1f) * off, 0f);
            model.localRotation = Forge.Turn(Turned(Mathf.Min(Age, LiveTo)) * Mathf.Rad2Deg);
            lamps.enabled = Age < LiveTo && (Age > WarnTime || Blink);
            if (Live && Random.value < dt * 20f) { float a = Random.value * Tunnel.TwoPi; Effects.I.Sparks(Yard.At(a, Inner * 8f, -1f), Yard.Gold, 1); }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.45f); Juice.I.Shake(0.6f); Effects.I.Debris(new Vector3(7.5f, 0f, -1f), Rock * 1.6f, 5, 1.2f); Effects.I.Debris(new Vector3(-7.5f, 0f, -1f), Rock * 1.6f, 5, 1.2f); }
    }

    // ================================================================ 17

    /// <summary>
    /// THE IRONCLAD. A black armoured engine and seven hulls coupled behind it, curled round the lane on the last of the track.
    /// It runs to a timetable: round the ring at one speed, down on to it and up again, and you live between the hulls. The fuel
    /// hull opens its hatch once a lap, always at the top.
    /// </summary>
    public sealed class Ironclad : KitBoss
    {
        static readonly Color Black = new Color(0.2f, 0.195f, 0.235f), Grey = new Color(0.32f, 0.3f, 0.35f), Fuel = new Color(1f, 0.6f, 0.1f), Red = new Color(1f, 0.14f, 0.06f), Olive = new Color(0.3f, 0.29f, 0.3f);
        public const int Count = 8, FuelHull = 3, Lost = 5;
        public const float Apart = 0.88f, Half = 0.205f;
        readonly Transform[] hulls = new Transform[Count], guns = new Transform[2];
        readonly float[] depth = new float[Count];
        Transform hatch, flame, track, backlight;
        Part tank;
        Lap lap;
        float head = 2.2f, rate = 1.15f, wanted = 1.15f, dive = -1f, rise = -1f, spark, swing;
        bool leaving;

        /// <summary>Open only at the top of the lap.</summary>
        sealed class Lap : Lock
        {
            public bool Now;
            public override bool Open(Part p) => Now;
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Now ? ((Ironclad)boss).AimAt(p) : float.NaN;
        }

        protected override float Grade => 0.4f;
        protected override float Uptime => 0.2f;
        public override float Z => 13f;
        protected override bool HullTurns => false;

        // A hull is built at ring size: x out from the middle, y the way it runs, its flank toward the camera.
        static Vector3[] Frame(float y, float low, float high, float deep) => new[] { new Vector3(low, y, 0.7f * deep), new Vector3(low - 0.35f, y, 0f), new Vector3(low, y, -0.8f * deep), new Vector3(low + 0.7f, y, -deep), new Vector3(high - 0.4f, y, -deep), new Vector3(high, y, -0.6f * deep), new Vector3(high, y, 0.7f * deep) };

        protected override void Build()
        {
            _ = Body;
            Body.Solid = false;
            for (int i = 0; i < Count; i++)
            {
                hulls[i] = Smith.Node(Hull, i == 0 ? "Engine" : "Hull " + i);
                if (i == 0) Engine(hulls[0]); else Wagon(hulls[i], i);
            }
            Track();
            backlight = Around.Backlight(Hull, new Color(0.7f, 0.42f, 0.25f), 0.2f, 34f);
            tank = WeakPoint("Fuel Hatch", 0f, 0.34f, 100, Fuel, 1f, 0f, 1.9f);
            Lamp(tank.T, new Sculpt().Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.5f, 0.3f), new Vector2(0f, 0.36f) }, 10, new Vector3(0.05f, 0f, -1.75f), Quaternion.Euler(-90f, 0f, 0f)).Done("fuel mouth"), Vector3.zero);
            Guard(lap = new Lap(), tank);
            Core = new Part { Name = "Train", T = NewNode("Running Gear"), Hp = 1, Max = 1, Color = Fuel, Size = 0.6f };
            Pose(0f);
        }

        void Running(Transform t, float half)
        {
            Act01A.Weld(t, "clad-bogies" + half, Yard.Armour(Yard.Dark * 1.1f, 1.2f), s =>
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    s.Box(new Vector3(9.15f, e * half * 0.6f, 0f), new Vector3(0.7f, half * 0.62f, 1.9f));
                    for (int k = -1; k <= 1; k += 2) s.Lathe(new[] { new Vector2(0f, -1.15f), new Vector2(0.42f, -1.15f), new Vector2(0.42f, -0.85f), new Vector2(0.2f, -0.8f), new Vector2(0.2f, 0.8f), new Vector2(0.42f, 0.85f), new Vector2(0.42f, 1.15f), new Vector2(0f, 1.15f) }, 9, new Vector3(9.55f, e * half * 0.6f + k * 0.42f, 0f), Quaternion.Euler(90f, 0f, 0f));
                }
                s.Rod(new Vector3(8.4f, -half - 1.3f, 0f), new Vector3(8.4f, -half + 0.2f, 0f), 0.2f, 6).Beam(new Vector3(7.7f, -half - 1.2f, -0.5f), new Vector3(8.3f, -half + 0.2f, -0.5f), 0.12f).Beam(new Vector3(7.9f, -half - 1.2f, 0.5f), new Vector3(7.6f, -half + 0.2f, 0.5f), 0.12f);
            });
        }

        void Engine(Transform t)
        {
            var hull = new Sculpt(); var plate = new Sculpt(); var iron = new Sculpt(); var lit = new Sculpt();
            // A ram of a nose, a long armoured boiler, a cab with one slit.
            Forms.Loft(hull, new[] { Frame(-2.1f, 6.7f, 9f, 1.35f), Frame(-0.4f, 6.55f, 9f, 1.4f), Frame(1f, 6.9f, 9f, 1.25f), Frame(2.2f, 7.5f, 9f, 0.7f), Frame(2.9f, 8.3f, 8.9f, 0.12f) });
            for (int i = 0; i < 4; i++) plate.Box(new Vector3(7.75f - 0.05f * i, -1.5f + i * 0.92f, -1.42f + 0.05f * i * i), new Vector3(1.9f - 0.15f * i, 0.84f, 0.16f), Quaternion.Euler(-6f - 4f * i, 0f, 3f));
            for (int e = 0; e < 3; e++) iron.Beam(new Vector3(8.7f - 0.45f * e, 1.5f, -0.9f + 0.2f * e), new Vector3(8.75f - 0.16f * e, 3.3f - 0.18f * e, 0f), 0.2f);     // the plough
            iron.Box(new Vector3(6.1f, -1.5f, 0f), new Vector3(1f, 1.3f, 2f)).Box(new Vector3(5.62f, -1.5f, 0f), new Vector3(0.2f, 1.7f, 2.5f));
            for (int i = 0; i < 3; i++) iron.Lathe(new[] { new Vector2(0.2f, 0f), new Vector2(0.24f, 0.8f - 0.12f * i), new Vector2(0.34f, 0.9f - 0.12f * i), new Vector2(0.16f, 0.92f - 0.12f * i) }, 8, new Vector3(6.55f + 0.12f * i, -0.2f + 0.7f * i, 0f), Quaternion.Euler(0f, 0f, 90f));
            for (int e = -1; e <= 1; e += 2) iron.Rod(new Vector3(7.4f + e * 0.55f, -1.9f, -1.5f), new Vector3(7.45f + e * 0.4f, 1.5f, -1.4f), 0.13f, 6);
            lit.Box(new Vector3(6.1f, -0.83f, -0.5f), new Vector3(0.2f, 0.06f, 0.8f)).Box(new Vector3(6.1f, -1.5f, -1.03f), new Vector3(0.18f, 0.8f, 0.06f));
            Forms.Put(t, "Boiler", hull, Yard.Armour(Black, 1.9f));
            Forms.Put(t, "Belt", plate, Yard.Armour(Grey, 1.5f));
            Forms.Put(t, "Iron", iron, Yard.Armour(Yard.Dark * 1.3f, 1.2f));
            Forms.Put(t, "Slits", lit, Look.Glow(Red, 1.8f));
            Forms.Put(t, "Lamp", new Sculpt().Lathe(new[] { new Vector2(0f, 0.12f), new Vector2(0.34f, 0f), new Vector2(0f, -0.1f) }, 9, new Vector3(7.9f, 2.36f, -0.72f), Quaternion.Euler(-50f, 0f, 0f)), Look.Glow(new Color(1f, 0.85f, 0.6f), 2f));
            flame = Smith.Node(t, "Firebox");
            Forms.Put(flame, "Grate", new Sculpt().Box(new Vector3(7.6f, -2.14f, -0.7f), new Vector3(1f, 0.08f, 0.8f)).Box(new Vector3(8.3f, -1.1f, -1.42f), new Vector3(0.1f, 1.2f, 0.08f)), Look.Glow(new Color(1f, 0.38f, 0.08f), 2f));
            Running(t, 2.1f);
        }

        void Wagon(Transform t, int n)
        {
            int kind = n == FuelHull ? 0 : n == 1 || n == 6 ? 1 : 2 + n % 2;
            const float h = 1.6f;
            var hull = new Sculpt(); var plate = new Sculpt(); var iron = new Sculpt();
            Color paint = kind == 0 ? Olive : kind == 1 ? Black * 1.15f : n % 3 == 0 ? Grey : Black * 1.35f;
            if (kind == 0)
            {
                // The tank: three drums banded together, the hatch in the middle of its flank.
                for (int k = -1; k <= 1; k++) hull.Lathe(new[] { new Vector2(0f, -1.1f), new Vector2(1f, -0.95f), new Vector2(1.18f, -0.5f), new Vector2(1.18f, 0.5f), new Vector2(1f, 0.95f), new Vector2(0f, 1.1f) }, 12, new Vector3(7.75f, k * 1.05f, 0f), Quaternion.Euler(0f, 0f, 90f));
                for (int k = 0; k < 4; k++) plate.Lathe(new[] { new Vector2(1.1f, -0.14f), new Vector2(1.34f, -0.1f), new Vector2(1.34f, 0.1f), new Vector2(1.1f, 0.14f) }, 12, new Vector3(7.75f, (k - 1.5f) * 1.05f, 0f), Quaternion.identity);
                iron.Lathe(new[] { new Vector2(0.62f, 0f), new Vector2(0.95f, 0f), new Vector2(0.86f, 0.42f), new Vector2(0.66f, 0.42f) }, 10, new Vector3(7.75f, 0f, -1.2f), Quaternion.Euler(-90f, 0f, 0f));
                hatch = Smith.Node(t, "Hatch", new Vector3(7.05f, 0f, -1.66f));
                Forms.Put(hatch, "Lid", new Sculpt().Lathe(new[] { new Vector2(0f, 0.16f), new Vector2(0.5f, 0.14f), new Vector2(0.72f, 0f), new Vector2(0f, -0.04f) }, 10, new Vector3(0.7f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f)).Beam(new Vector3(0.1f, 0f, -0.12f), new Vector3(1.3f, 0f, -0.12f), 0.16f).Beam(new Vector3(0.7f, -0.6f, -0.12f), new Vector3(0.7f, 0.6f, -0.12f), 0.16f), Skins.Of(Surface.Hazard, new Color(0.5f, 0.36f, 0.1f), 1.1f, 0.12f));
            }
            else
            {
                Forms.Loft(hull, new[] { Frame(-h, 7.1f, 9f, 1f), Frame(-h + 0.4f, 6.75f, 9f, 1.25f), Frame(h - 0.4f, 6.75f, 9f, 1.25f), Frame(h, 7.1f, 9f, 1f) });
                for (int k = 0; k < 3; k++) plate.Box(new Vector3(7.85f, (k - 1) * 1.02f, -1.3f), new Vector3(1.75f, 0.92f, 0.14f), Quaternion.Euler(k == n % 3 ? 5f : -3f, 0f, 0f));
                if (kind == 1)
                {
                    Transform g = guns[n == 1 ? 0 : 1] = Smith.Node(t, "Gun", new Vector3(6.6f, 0f, -0.2f));
                    iron.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.9f, 0.35f), new Vector2(0f, 0.4f) }, 10, new Vector3(6.9f, 0f, -0.2f), Quaternion.Euler(0f, 0f, 90f));
                    Forms.Put(g, "Gunhouse", new Sculpt().Lump(Vector3.zero, new Vector3(0.62f, 0.72f, 0.72f), Quaternion.identity, 0.02f, 8, 5).Rod(new Vector3(-0.1f, -0.26f, -0.4f), new Vector3(-0.1f, -0.26f, -2.3f), 0.13f, 7).Rod(new Vector3(-0.1f, 0.26f, -0.4f), new Vector3(-0.1f, 0.26f, -2.3f), 0.13f, 7), Yard.Armour(Grey * 1.2f, 1.2f));
                }
                if (kind == 2) for (int k = -1; k <= 1; k++) iron.Box(new Vector3(6.6f, k * 0.95f, 0f), new Vector3(0.5f, 0.6f, 1.5f), Quaternion.Euler(0f, 0f, 8f * k));
                if (kind == 3) for (int k = -1; k <= 1; k += 2) iron.Rod(new Vector3(6.75f, k * 0.6f, -0.9f), new Vector3(6.75f, k * 0.6f, 0.9f), 0.42f, 8);
            }
            iron.Box(new Vector3(8.95f, 0f, -1.02f), new Vector3(0.34f, h * 2f, 0.34f));
            Forms.Put(t, "Hull", hull, Yard.Armour(paint, 1.8f));
            Forms.Put(t, "Belt", plate, kind == 0 ? Skins.Of(Surface.Hazard, new Color(0.42f, 0.27f, 0.08f), 1.6f, 0.08f) : Yard.Armour(paint * 0.74f, 1.4f));
            Forms.Put(t, "Iron", iron, Yard.Armour(Yard.Dark * 1.3f, 1.1f));
            Forms.Put(t, "Tail Lamps", new Sculpt().Box(new Vector3(8.95f, -h * 0.86f, -1.24f), new Vector3(0.2f, 0.26f, 0.1f)).Box(new Vector3(8.95f, h * 0.86f, -1.24f), new Vector3(0.2f, 0.26f, 0.1f)), Look.Glow(n == Count - 1 ? Red : new Color(1f, 0.68f, 0.25f), 1.6f));
            Running(t, h);
        }

        /// <summary>What is left of the line it runs on: a screw of girders winding away behind it into the dark.</summary>
        void Track()
        {
            track = Smith.Node(Hull, "Track");
            var steel = new Sculpt(); var lamps = new Sculpt();
            const int n = 74;
            for (int i = 0; i < n; i++)
            {
                if (i % 13 > 9) continue;       // broken in places
                float u = i / (float)n, v = (i + 1f) / n;
                Vector3 P(float k, float r) => Yard.At(-k * 14f, (9.1f + r) * Mathf.Lerp(0.86f, 0.32f, k), 3f + 46f * k);
                steel.Beam(P(u, 0f), P(v, 0f), 0.24f).Beam(P(u, 1f), P(v, 1f), 0.2f).Beam(P(u, 0f), P(v, 1f), 0.12f).Beam(P(u, 0f), P(u, 1f), 0.14f);
                if (i % 6 == 0) lamps.Box(P(u, -0.3f), Vector3.one * 0.22f);
            }
            Forms.Put(track, "Girders", steel, Yard.Armour(new Color(0.24f, 0.21f, 0.28f), 1.4f));
            Forms.Put(track, "Track Lamps", lamps, Look.Glow(new Color(1f, 0.55f, 0.2f), 1.4f));
        }

        // ---------------------------------------------------------------- where it is

        public bool Down => dive >= 0f;
        public float Rate => rate;
        public bool Here(int i) => !(Halved && i == Lost);
        public float AngleOf(int i, float ahead = 0f) => Tunnel.Wrap(head + rate * ahead - i * Apart);
        /// <summary>How deep a hull lies: in from the engine back, and out the same way. The last overlaps the engine, so it hangs behind it.</summary>
        public float DepthOf(int i, float ahead = 0f)
        {
            float back = i == Count - 1 ? 6f : 0f;
            if (dive < 0f) return Z + back * 0.6f;
            float d = Tunnel.EaseInOut((dive + ahead - i * 0.13f) / 1.7f), u = rise < 0f ? 0f : Tunnel.EaseInOut((rise + ahead - i * 0.08f) / 1.3f);
            return Mathf.Lerp(Z + back * 0.6f, back, d * (1f - u));
        }

        void Place(Transform t, float a, float z)
        {
            t.localPosition = new Vector3(0f, 0f, z - CurrentZ);
            t.localScale = Vector3.one * (Tunnel.ConeRadius(Mathf.Max(0f, z)) / Tunnel.RingRadius);
            t.localRotation = Forge.Turn(a * Mathf.Rad2Deg);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (leaving) return;
            if (State == St.Intro) { dive = rise = -1f; }
            if (State != St.Dying) { rate = Mathf.MoveTowards(rate, wanted, dt * 2.4f); head = Tunnel.Wrap(head + rate * dt); }
            if (dive >= 0f) dive += dt;
            if (rise >= 0f) rise += dt;
            spark -= dt;
            bool grind = spark <= 0f && State == St.Fight;
            if (grind) spark = 0.09f;
            int one = Random.Range(0, Count);
            for (int i = 0; i < Count; i++)
            {
                depth[i] = State == St.Fight ? DepthOf(i) : CurrentZ + (i == Count - 1 ? 3.6f : 0f);
                float a = AngleOf(i);
                Place(hulls[i], a, depth[i]);
                if (grind && i == one && Here(i)) Effects.I.Sparks(Tunnel.Point(a, depth[i], 1.17f), Fuel, 2);
            }
            track.localRotation = Forge.Turn(FightTime * 14f);
            float top = Tunnel.Delta(Mathf.PI * 0.5f, AngleOf(FuelHull));
            lap.Now = State == St.Fight && tank.Alive && Mathf.Abs(top) < 1.12f;
            swing = Mathf.MoveTowards(swing, lap.Now ? 1f : 0f, dt * 5f);
            hatch.localRotation = Quaternion.Euler(0f, 158f * swing, 0f);
            tank.Angle = AngleOf(FuelHull) - Spin;
            tank.RadiusScale = 0.97f;
            tank.ZOffset = depth[FuelHull] - CurrentZ;
            tank.T.localPosition = hulls[FuelHull].localPosition + hulls[FuelHull].localRotation * new Vector3(7.7f, 0f, 0f) * hulls[FuelHull].localScale.x;
            tank.T.localScale = Vector3.one * Mathf.Abs(hulls[FuelHull].localScale.x);
            flame.gameObject.SetActive(Mathf.PerlinNoise(FightTime * 6f, 0f) > 0.25f);
            Vector3 you = G.Player.Position;
            foreach (Transform g in guns) if (g != null) g.rotation = Quaternion.Slerp(g.rotation, Quaternion.LookRotation(g.position - you, g.right), 1f - Mathf.Exp(-dt * 7f));
        }

        // ---------------------------------------------------------------- the fight

        IEnumerator Salvo(int gun, int shots)
        {
            Transform g = guns[gun];
            for (int i = 0; i < shots && g != null; i++)
            {
                Vector3 at = g.TransformPoint(new Vector3(-0.1f, i % 2 == 0 ? 0.26f : -0.26f, -2.4f));
                if (PlayerReady) G.Shots.FireEnemy(at, G.Player.Angle, 15f, 1.1f);
                Vfx.I.Wake(at, Fuel, 1.8f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                yield return Wait(0.2f);
            }
        }

        protected override IEnumerator Round()
        {
            // A lap up on the line, guns bearing; then down on to the ring for another.
            float lapTime = Tunnel.TwoPi / Mathf.Abs(wanted);
            for (float t = 0f; t < lapTime * 0.95f;)
            {
                yield return Salvo(Random.Range(0, 2), Halved ? 4 : 3);
                yield return Wait(0.75f);
                t += (Halved ? 0.8f : 0.6f) + 0.75f;
            }
            Warn();
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.5f);
            dive = 0f; rise = -1f;
            G.AddHazard(TrainOnRing.Create(G.HazardRoot, this));
            yield return Wait(1.7f + (Halved ? 4.6f : 4f));
            rise = 0f;
            yield return Wait(2.1f);
            dive = rise = -1f;
        }

        protected override void OnLit(Part p, bool lit)
        {
            if (p == tank) AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.45f, lit ? 0.6f : 0.4f);
        }

        protected override void OnHalved()
        {
            // One hull goes out of the middle of it, and the whole train is thrown into reverse.
            Vector3 at = Tunnel.Point(AngleOf(Lost), depth[Lost]);
            Vfx.I.Fireball(at, 3.2f, Fuel);
            Breakup.I.Wreck(hulls[Lost], at, new Vector3(at.x, at.y, 0f).normalized * 5f, 1.5f, 2f, 0.6f, 34);
            hulls[Lost].gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f);
        }

        protected override IEnumerator HalfTime()
        {
            // It brakes, screaming, and backs round the other way, the engine pushing.
            AudioHub.I.Play(Sfx.Warning, 0.9f, 0.4f);
            float old = wanted;
            wanted = 0f;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { Effects.I.Sparks(Tunnel.Point(AngleOf(Random.Range(0, Count)), Z, 1.17f), Fuel, 2); yield return null; }
            wanted = -Mathf.Sign(old) * 1.35f;
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p) { if (p == tank) Strike(Core, 1f); }

        protected override IEnumerator Die()
        {
            // It takes the last bend too fast and leaves the line, engine first, straight on into the dark.
            leaving = true;
            float way = rate < 0f ? -1f : 1f, q = 0f, v = Mathf.Abs(rate), exit = AngleOf(way > 0f ? 0 : Count - 1) + way * 0.5f;
            AudioHub.I.Play(Sfx.Warning, 1f, 0.45f);
            var burst = new bool[Count];
            float[] from = (float[])depth.Clone();
            Vector3 bend = Yard.At(exit, 1f), dir = (new Vector3(-bend.y, bend.x, 0f) * (way * 0.5f) + bend * 0.12f + Vector3.forward * 0.9f).normalized;
            for (float t = 0f; t < 4.6f; t += Time.deltaTime)
            {
                v += Time.deltaTime * 2.2f;
                q += v * Time.deltaTime;
                for (int i = 0; i < Count; i++)
                {
                    if (!hulls[i].gameObject.activeSelf) continue;
                    float on = q - (way > 0f ? i : Count - 1 - i) * Apart - 0.5f;       // how far past the bend, in radians of track
                    if (on < 0f) { Place(hulls[i], exit + way * on, Mathf.Lerp(from[i], CurrentZ, Mathf.Clamp01(t * 1.4f))); continue; }
                    Vector3 p = dir * (on * R);
                    float k = R / Tunnel.RingRadius;
                    hulls[i].localScale = Vector3.one * k;
                    hulls[i].localRotation = Quaternion.LookRotation(Quaternion.AngleAxis(Mathf.Min(70f, on * 14f), dir) * Vector3.Cross(bend, dir * way), dir * way);
                    hulls[i].localPosition = Yard.At(exit, R) + p - hulls[i].localRotation * new Vector3(8f * k, 0f, 0f);
                    if (on > 0.4f && !burst[i])
                    {
                        burst[i] = true;
                        Vector3 at = CentrePos + Yard.At(exit, R) + p;
                        Vfx.I.Fireball(at, i == FuelHull ? 4f : 1.9f, Fuel);
                        AudioHub.I.Play(i == FuelHull ? Sfx.BigBoom : Sfx.Boom, 0.8f, 0.7f + 0.05f * i);
                        Juice.I.Shake(0.4f);
                    }
                    if (on > 0.5f && Random.value < 0.35f) Vfx.I.Burn(CentrePos + Yard.At(exit, R) + p, 4f, Random.Range(0.1f, 0.8f));
                }
                yield return null;
            }
        }

        /// <summary>The train as something to run into, while it is down on the ring.</summary>
        sealed class TrainOnRing : Hazard
        {
            Ironclad train;
            float hurt;
            public static TrainOnRing Create(Transform parent, Ironclad train)
            {
                var go = new GameObject("Train on the Ring");
                go.transform.SetParent(parent, false);
                var h = go.AddComponent<TrainOnRing>();
                h.train = train;
                return h;
            }

            bool Hit(Vector2 p, float z, float hull, float ahead)
            {
                float d = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(1f, d);
                if (d < 6.7f - hull) return false;
                for (int i = 0; i < Count; i++)
                    if (train.Here(i) && Mathf.Abs(train.DepthOf(i, ahead) - z) < 1.35f + hull * 0.6f && Mathf.Abs(Tunnel.Delta(train.AngleOf(i, ahead), a)) < (i == 0 ? 0.27f : Half) + w) return true;
                return false;
            }

            public override void Tick(float dt, Game game)
            {
                if (train == null || !train.Down || train.State != St.Fight) { Remove(); return; }
                hurt -= dt;
                PlayerShip ship = game.Player;
                if (ship.Alive && hurt <= 0f && Hit(ship.Position, ship.Position.z, HullHalf, 0f)) { hurt = 0.6f; game.PlayerCrash(); }
                Juice.I.Shake(0.012f);
            }

            public override bool Threatens(float angle, float within)
            {
                if (train == null || !train.Down) return false;
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Tunnel.RingRadius;
                // You go round with it, so what matters is where you are among the hulls when it is down.
                for (float t = 0f; t <= Mathf.Min(within, 0.2f); t += 0.1f) if (Hit(p, 0f, HullHalf + 0.1f, t)) return true;
                return false;
            }

            public override float LaneAt(float angle)
            {
                if (train == null || !train.Down || train.dive < 0.25f || train.rise > 0.9f) return float.NaN;
                float best = float.NaN, d = 99f;
                for (int i = 0; i < Count - 1; i++)
                {
                    float a = Tunnel.Wrap(train.AngleOf(i, 0.05f) - Apart * 0.5f), k = Mathf.Abs(Tunnel.Delta(a, angle));
                    if (k < d) { d = k; best = a; }
                }
                return best;
            }

            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }
    }

    // ================================================================ 18

    /// <summary>
    /// THE GEODE. A dull grey boulder the size of a house that comes apart down the middle, and inside it is a blazing violet
    /// hollow with one dark seed. It sounds a note and grows eight spokes of crystal out to your ring, so that you are shut in a
    /// cell; then the cell fills. Shoot out one of its walls: down the breach is the only line the seed can be hit from. It grows back.
    /// </summary>
    public sealed class Geode : KitBoss
    {
        static readonly Color Husk = new Color(0.29f, 0.285f, 0.31f), Seed = new Color(1f, 0.22f, 0.62f), Glow = new Color(0.55f, 0.16f, 1f);
        readonly Transform[] shell = new Transform[2], ring = new Transform[3];
        readonly List<MeshRenderer> hearts = new List<MeshRenderer>();
        Transform hollow, seed, backlight, blaze;
        CrystalSpokes spokes;
        Breach breach;
        float gape, want, sing;
        bool still;

        /// <summary>The seed feels only what comes down the line of a broken spoke.</summary>
        sealed class Breach : Lock
        {
            public CrystalSpokes Of;
            public bool Lying;
            float Line(float from) => Of == null || Of.Dead || Lying ? float.NaN : Of.Broken(from);
            public override bool Open(Part p) => !float.IsNaN(Line(0f));
            public override bool Accepts(Part p, float angle, KitBoss boss) { float l = Line(angle); return !float.IsNaN(l) && Mathf.Abs(Tunnel.Delta(l, angle)) < 0.3f; }
            public override float StandAt(Part p, KitBoss boss, ref bool roll) => Line(((Geode)boss).G.Player.Angle);
        }

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.56f;
        protected override bool HullTurns => false;
        protected override Surface Made => Surface.Rock;

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.45f, 0.2f, 0.95f), 0.36f, R * 4.2f);
            // The hollow: a deep bowl lined with crystal, all of it pointing at the seed.
            hollow = Smith.Node(Hull, "Hollow");
            Forms.Put(hollow, "Bowl", new Sculpt().Lathe(new[] { new Vector2(0f, 3f), new Vector2(2.6f, 2.4f), new Vector2(4.3f, 0.6f), new Vector2(4.9f, -1.6f), new Vector2(5.3f, -1.4f), new Vector2(4.9f, 1.2f), new Vector2(0f, 4f) }, 16, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)), Skins.Of(Surface.Rock, Husk * 0.6f, 2.4f, 0.05f));
            Sculpt lit = new Sculpt(), dim = new Sculpt(), hot = new Sculpt();
            for (int i = 0; i < 46; i++)
            {
                // Grown in from the walls at every length, thick at the root, leaning on the seed and out toward you.
                float h = Forms.Hash(i, 3), a = i * 2.399f + 0.5f * h, r = 1.6f + 3.1f * Mathf.Sqrt(i / 46f), len = 0.24f + 0.5f * h * h + (i % 7 == 0 ? 0.16f : 0f);
                Vector3 root = Yard.At(a, r, 2.7f - 0.75f * r), tip = Vector3.Lerp(root, new Vector3(0f, 0f, -2.2f), len) + Yard.At(a + 1.6f, 0.9f * (Forms.Hash(i, 6) - 0.5f));
                (i % 3 == 0 ? dim : i % 11 == 4 ? hot : lit).Spar(root, tip, 0.2f + 0.36f * Forms.Hash(i, 9), i);
            }
            Forms.Put(hollow, "Crystals", lit, Skins.Of(Surface.Ice, new Color(0.36f, 0.16f, 0.7f), 2.4f, 0.32f));
            Forms.Put(hollow, "Dark Crystals", dim, Skins.Of(Surface.Ice, Shards.Deep * 1.3f, 2.4f, 0.14f));
            hearts.Add(Forms.Put(hollow, "Lit Crystals", hot, Look.Glow(Glow, 1.5f)).GetComponent<MeshRenderer>());
            blaze = MeshKit.Child(hollow, "Blaze", Look.HaloCard, Look.Halo(new Color(0.6f, 0.2f, 1f), 0.9f), new Vector3(0f, 0f, 0.6f), Vector3.zero, 9f).transform;
            // Splinters hung round the seed in its own field, at every angle.
            for (int k = 0; k < 3; k++)
            {
                ring[k] = Smith.Node(hollow, "Splinters", new Vector3(0f, 0f, -1.4f - 0.6f * k));
                var s = new Sculpt();
                for (int i = 0; i < 4; i++) { float a = i * 1.7f + k * 2.1f, r = 1.7f + 0.8f * k + 0.5f * Forms.Hash(i, k); s.Spar(Yard.At(a, r), Yard.At(a + 0.12f, r + 0.5f + 0.4f * Forms.Hash(k, i), -0.5f), 0.1f + 0.05f * Forms.Hash(i + 2, k), i); }
                Forms.Put(ring[k], "Splinter Ring", s, Skins.Of(Surface.Ice, new Color(0.5f, 0.36f, 0.8f), 1f, 0.3f));
            }
            // The husk, in two halves that swing back: thick broken rock, plated outside by something that knew what it held.
            for (int e = 0; e < 2; e++)
            {
                float side = e == 0 ? -1f : 1f;
                Transform t = shell[e] = Smith.Node(Hull, e == 0 ? "Left Husk" : "Right Husk", new Vector3(side * 5.2f, 0f, 1f));
                Sculpt rock = new Sculpt(), edge = new Sculpt(), band = new Sculpt(), seam = new Sculpt();
                Vector3 Off(Vector3 v) => v - new Vector3(side * 5.2f, 0f, 1f);
                for (int i = 0; i < 9; i++)
                {
                    float a = (i / 8f - 0.5f) * Mathf.PI * 0.94f, c = Mathf.Cos(a), s = Mathf.Sin(a), j = Forms.Hash(i, e);
                    rock.Lump(Off(new Vector3(side * (0.9f + 3.9f * c), 5f * s, -0.9f + 0.6f * j)), new Vector3(1.75f + 0.5f * j, 1.7f + 0.4f * Forms.Hash(e, i), 2.6f), Quaternion.Euler(20f * j, 40f * i, 0f), 0.2f, 8, 6);
                    // The broken lip, lined with small crystal.
                    float x = 0.2f + 0.35f * Forms.Hash(i, 4), y = 5.2f * (i / 8f - 0.5f) * 1.9f;
                    if (Mathf.Abs(y) < 4.9f) edge.Spar(Off(new Vector3(side * (0.7f + x), y, -1.6f)), Off(new Vector3(side * x * 0.6f, y + 0.3f * (j - 0.5f), -2.3f - 0.8f * j)), 0.3f, i + e * 11);
                }
                for (int i = 0; i < 3; i++) rock.Lump(Off(new Vector3(side * 3.1f, (i - 1) * 3.1f, 0.4f)), new Vector3(2.9f, 2.7f, 3f), Quaternion.Euler(0f, 0f, 50f * i), 0.16f, 10, 7);
                for (int i = 0; i < 4; i++) rock.Lump(Off(new Vector3(side * (1.7f + 0.3f * (i % 2)), (i - 1.5f) * 2.1f, -2f)), new Vector3(1.75f, 1.45f, 1.5f), Quaternion.Euler(0f, 0f, 30f * i), 0.2f, 8, 5);
                for (int i = 0; i < 3; i++)
                {
                    // Iron hoops someone put round it, long since burst.
                    float y = (i - 1) * 2.9f, half = Mathf.Sqrt(Mathf.Max(1f, 27f - y * y));
                    band.Tube(new[] { Off(new Vector3(side * 1.1f, y, -3.35f + 0.3f * Mathf.Abs(i - 1))), Off(new Vector3(side * half * 0.62f, y + 0.1f, -3f)), Off(new Vector3(side * half * 1.05f, y, -1f)), Off(new Vector3(side * half, y, 1.4f)) }, new[] { 0.16f, 0.24f, 0.24f, 0.2f }, 5);
                    for (int k = 0; k < 3; k++) band.Box(Off(new Vector3(side * half * (0.45f + 0.24f * k), y, -3.15f + 0.75f * k)), new Vector3(0.4f, 0.75f, 0.4f), Quaternion.Euler(0f, side * 28f * k, 0f));
                }
                for (int i = 0; i < 6; i++) { float y = (i - 2.5f) * 1.5f; seam.Beam(Off(new Vector3(side * (1.6f + 0.6f * (i % 2)), y, -3.45f)), Off(new Vector3(side * (2.1f + 0.5f * ((i + 1) % 2)), y + 1.3f, -3.3f)), 0.07f); }
                Forms.Put(t, "Husk", rock, Skins.Of(Surface.Rock, Husk * (e == 0 ? 1f : 0.86f), 2.8f, 0.07f));
                Forms.Put(t, "Lip", edge, Skins.Of(Surface.Ice, new Color(0.36f, 0.19f, 0.68f), 1.2f, 0.25f));
                Forms.Put(t, "Hoops", band, Yard.Armour(new Color(0.24f, 0.19f, 0.16f), 1.3f));
                hearts.Add(Forms.Put(t, "Seams", seam, Look.Glow(Glow, 1.3f)).GetComponent<MeshRenderer>());
            }
            seed = NewNode("Seed");
            seed.localPosition = new Vector3(0f, 0f, -1.3f);
            Forms.Put(seed, "Seed Husk", new Sculpt().Spar(new Vector3(0f, -1.5f, 0f), new Vector3(0f, 1.6f, 0f), 0.95f, 3), Skins.Of(Surface.Ice, new Color(0.07f, 0.055f, 0.1f), 1f, 0.05f));
            var slits = new Sculpt();
            for (int k = 0; k < 5; k++) { float a = k * 1.256f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.92f; slits.Tube(new[] { o * 0.8f + Vector3.down * 1.1f, o, o * 0.86f + Vector3.up * 1f }, new[] { 0f, 0.17f, 0f }, 4); }
            Lamp(seed, slits.Done("seed slits"), Vector3.zero);
            Core = new Part { Name = "Seed", T = seed, Hp = 100, Max = 100, Color = Seed, Size = 2.2f };
            Guard(breach = new Breach(), Core);
        }

        void Note(float pitch, float loud = 0.8f) { AudioHub.I.Play(Sfx.Ping, loud, pitch); AudioHub.I.Play(Sfx.Ping, loud * 0.6f, pitch * 0.5f); sing = 1f; }

        protected override IEnumerator Round()
        {
            // The note, and the halves come open on it.
            Note(0.55f);
            want = 1f;
            Warn();
            yield return Wait(0.55f);
            Note(0.82f, 0.6f);
            spokes = CrystalSpokes.Create(G.HazardRoot, Z - 1f, G.Player.Angle, Halved ? 0.16f * (Random.value < 0.5f ? -1f : 1f) : 0f, Halved ? 6.6f : 7.2f, Halved ? 2.3f : 2.7f, 11);
            breach.Of = spokes;
            G.AddHazard(spokes);
            int t = 0;
            for (float s = 0f; s < (Halved ? 7.6f : 8.2f) && spokes != null && !spokes.Dead; s += 1.1f)
            {
                yield return Wait(1.1f);
                Note(t++ % 2 == 0 ? 0.55f : 0.66f, 0.35f);
                // Splinters down the lanes, more of them once it is hurt.
                if (s > 2.4f && t % (Halved ? 1 : 2) == 0) G.Shots.FireEnemy(CentrePos + Vector3.back * 2f, G.Player.Angle + Random.Range(-0.35f, 0.35f), 13f, 1.1f);
            }
            want = Halved ? 0.35f : 0.12f;
            yield return Wait(0.35f);
            yield return RingVolley(Halved ? 22 : 16, 62f, 13f);
            yield return Wait(0.8f);
        }

        protected override void OnLit(Part p, bool lit)
        {
            if (lit) Note(1.1f, 0.7f); else AudioHub.I.Play(Sfx.Hit, 0.4f, 0.5f);
        }

        protected override void OnHalved()
        {
            // The hoops burst and its left half cracks through.
            Vector3 at = CentrePos + new Vector3(-3.6f, 1f, -3f);
            Vfx.I.Fireball(at, 2f, Glow);
            Transform hoops = shell[0].Find("Hoops");
            if (hoops != null) { Breakup.I.Wreck(hoops, at, new Vector3(-3f, 2f, -4f), 1.6f, 1.8f, 0f, 20, 0f); hoops.gameObject.SetActive(false); }
            Effects.I.Debris(at, Husk * 1.8f, 14, 1.8f);
            foreach (MeshRenderer h in hearts) if (h.name == "Seams") h.sharedMaterial = Look.Glow(Seed, 2f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 1.2f);
            Juice.I.Shake(0.6f);
        }

        protected override void Pose(float dt)
        {
            if (still) return;
            Around.Fade(backlight, CurrentZ - Z);
            blaze.localScale = Vector3.one * (Mathf.Clamp01(1f - (CurrentZ - Z) / 28f) * (0.35f + 0.65f * gape) * (8.5f + 0.8f * Mathf.Sin(FightTime * 3f) + 3f * sing));
            gape = Mathf.MoveTowards(gape, State == St.Intro ? 0f : want, dt * 1.7f);
            float e = Tunnel.EaseInOut(gape), breathe = 1.5f * Mathf.Sin(FightTime * 1.4f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                shell[i].localRotation = Quaternion.Euler(0f, side * (-62f * e - breathe), side * (4f * e + (Halved && i == 0 ? 6f : 0f)));
                shell[i].localPosition = new Vector3(side * (5.2f + 1.1f * e), Halved && i == 0 ? -0.5f : 0f, 1f + 1.2f * e);
            }
            Hull.localRotation = Quaternion.Euler(3f * Mathf.Sin(FightTime * 0.5f), 4f * Mathf.Sin(FightTime * 0.37f), 7f * Mathf.Sin(FightTime * 0.23f));
            for (int k = 0; k < 3; k++) ring[k].localRotation = Quaternion.Euler(14f * Mathf.Sin(FightTime * 0.6f + k), 0f, FightTime * (k == 1 ? -38f : 26f + 9f * k));
            seed.localRotation = Quaternion.Euler(0f, FightTime * 40f, 9f);
            sing = Mathf.MoveTowards(sing, 0f, dt * 1.3f);
            foreach (MeshRenderer h in hearts) h.transform.localScale = Vector3.one * (1f + 0.05f * sing * Mathf.Sin(FightTime * 40f));
            if (State == St.Dying) return;
            CoreOpen = gape > 0.6f && breach.Open(Core);
        }

        protected override IEnumerator Die()
        {
            // The note climbs until nothing can hold it.
            want = 1f;
            float pitch = 0.5f, wait = 0f;
            for (float t = 0f; t < 2.7f; t += Time.deltaTime)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f)
                {
                    wait = Mathf.Lerp(0.24f, 0.06f, t / 2.7f);
                    pitch *= 1.075f;
                    Note(pitch, 0.75f);
                    Effects.I.Sparkle(CentrePos + Random.insideUnitSphere * 4f + Vector3.back * 2f, t > 1.4f ? Shards.Cyan : Glow, 5, 1.4f);
                    Juice.I.Shake(0.05f + 0.07f * t);
                }
                transform.localPosition = Random.insideUnitSphere * (0.05f * t);
                yield return null;
            }
            still = true;
            backlight.gameObject.SetActive(false);
            blaze.gameObject.SetActive(false);
            yield return Shatter(0.7f);
        }
    }

    /// <summary>
    /// Eight crystals from the Geode's heart out to the ring, one cell between each two of them. The cell you are in when they
    /// come fills with needles a little later. A wall that takes enough shots goes, and grows again after a while; what stood on
    /// its line is clear until then.
    /// </summary>
    public sealed class CrystalSpokes : Standing
    {
        const int Count = 8;
        const float Half = 0.062f, Regrow = 4.6f, Room = 0.23f, Cell = Mathf.PI / 8f;
        readonly Transform[] spoke = new Transform[Count];
        readonly float[] gone = new float[Count], hp = new float[Count];
        Transform needles, warning;
        float first, rate, fill, deep;
        int hits;
        bool filled;

        public static CrystalSpokes Create(Transform parent, float fromZ, float you, float rate, float hold, float fill, int hits)
        {
            CrystalSpokes s = New<CrystalSpokes>(parent, "Crystal Spokes", 1.05f, hold, true);
            s.first = you + Cell; s.rate = rate; s.fill = s.WarnTime + fill; s.hits = hits; s.deep = fromZ;
            for (int i = 0; i < Count; i++)
            {
                s.hp[i] = hits; s.gone[i] = -1f;
                Transform t = s.spoke[i] = Smith.Node(s.transform, "Spoke");
                int kind = i % 3;
                // In its own frame it lies in the plane of x (out) and z (toward you), root at the heart.
                Vector3 end = new Vector3(9.4f, 0f, -fromZ - 1.6f), root = end * 0.2f;       // clear of the seed, so you can see it
                Act01A.Weld(t, "spoke-" + kind, Skins.Of(Surface.Ice, new Color(0.34f, 0.18f, 0.64f), 2.2f, 0.22f), w =>
                {
                    w.Spar(root, end, 0.46f, kind + 5);
                    for (int k = 0; k < 6; k++) { Vector3 at = Vector3.Lerp(root, end, 0.3f + 0.12f * k); float e = k % 2 == 0 ? 1f : -1f; w.Spar(at, at + new Vector3(0.9f, e * (0.42f + 0.1f * Forms.Hash(k, kind)), -1.5f), 0.17f, k + kind * 7); }
                    w.Spar(new Vector3(8.7f, 0f, -fromZ + 0.2f), new Vector3(11.6f, 0.2f, -fromZ - 1.4f), 0.5f, kind + 31);
                });
                Act01A.Weld(t, "spoke-light-" + kind, Look.Glow(new Color(0.6f, 0.22f, 1f), 1.7f), w => { w.Spar(Vector3.Lerp(root, end, 0.35f) + new Vector3(-0.2f, 0f, -0.45f), Vector3.Lerp(root, end, 0.98f) + new Vector3(-0.3f, 0f, -0.42f), 0.1f, kind); });
                Act01A.Weld(t, "spoke-edge", Look.Glow(Yard.Hot * 0.9f + new Color(0f, 0f, 0.25f), 1.6f), w => { for (int e = -1; e <= 1; e += 2) w.Beam(new Vector3(6.6f, e * 0.4f, -fromZ + 1.2f), new Vector3(9.2f, e * 0.36f, -fromZ - 1.2f), 0.09f); });
            }
            s.needles = Smith.Node(s.transform, "Needles");
            var n = new Sculpt(); var glow = new Sculpt();
            for (int k = 0; k < 17; k++)
            {
                float a = (k / 16f - 0.5f) * 2f * (Cell - 0.12f), r = 5f + 5.4f * Forms.Hash(k, 3), wall = k % 2 == 0 ? 1f : -1f;
                Vector3 at = Yard.At(wall * (Cell - 0.05f), r, 1.2f - 2.4f * Forms.Hash(k, 5)), to = Yard.At(a * 0.6f - wall * 0.12f, r + 0.8f * (Forms.Hash(k) - 0.5f), at.z * 0.3f - 0.4f);
                (k % 4 == 0 ? glow : n).Spar(at, to, 0.2f, k);
            }
            Forms.Put(s.needles, "Needle Crystal", n, Skins.Of(Surface.Ice, new Color(0.42f, 0.22f, 0.76f), 1.4f, 0.3f));
            Forms.Put(s.needles, "Needle Light", glow, Look.Glow(Yard.Hot, 1.6f));
            s.needles.gameObject.SetActive(false);
            s.warning = Smith.Node(s.transform, "Warning");
            Forms.Put(s.warning, "Motes", Motes(), Look.Glow(new Color(1f, 0.3f, 0.5f), 1.8f));
            s.warning.gameObject.SetActive(false);
            s.Draw(0f);
            return s;
        }

        static Sculpt Motes() { var m = new Sculpt(); for (int k = 0; k < 11; k++) { float e = k % 2 == 0 ? 1f : -1f, r = 6.2f + 0.36f * k; m.Spar(Yard.At(e * (Cell - 0.07f), r, -0.3f), Yard.At(e * (Cell - 0.17f), r + 0.1f, -0.3f), 0.09f, k); } return m; }

        float Turned(float at) => rate * Mathf.Max(0f, at - WarnTime);
        float Line(int i, float at) => first + i * Mathf.PI / 4f + Turned(at);
        bool Stands(int i, float at) => gone[i] < 0f || at > gone[i] + Regrow;

        /// <summary>The line of the broken wall nearest this angle; NaN while they all stand.</summary>
        public float Broken(float from)
        {
            float best = float.NaN, d = 99f;
            for (int i = 0; i < Count; i++) if (gone[i] >= 0f && Age < LiveTo) { float a = Tunnel.Wrap(Line(i, Age)), k = Mathf.Abs(Tunnel.Delta(a, from)); if (k < d) { d = k; best = a; } }
            return best;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float d = p.magnitude;
            if (d < 0.3f) return false;
            float a = Mathf.Atan2(p.y, p.x), w = hull / Mathf.Max(0.3f, d);
            bool breach = false;
            for (int i = 0; i < Count; i++)
            {
                float off = Mathf.Abs(Tunnel.Delta(Line(i, at), a));
                if (Stands(i, at)) { if (off < Half + w) return true; }
                else if (off < Room) breach = true;
            }
            // The filled cell is the one before the first wall.
            return at >= fill && !breach && d > 0.6f && Mathf.Abs(Tunnel.Delta(first - Cell + Turned(at), a)) < Cell;
        }

        public override bool Threatens(float angle, float within) => Age > WarnTime - 0.5f && base.Threatens(angle, Mathf.Min(within, 0.5f));

        /// <summary>Up against the nearer wall, close enough to shoot it and clear of touching it.</summary>
        public override float LaneAt(float angle)
        {
            if (Age < WarnTime - 0.4f || Age > LiveTo - 0.8f || !float.IsNaN(Broken(angle))) return float.NaN;
            float best = float.NaN, d = 99f;
            for (int i = 0; i < Count; i++) { float off = Tunnel.Delta(Line(i, Age), angle); if (Mathf.Abs(off) < d) { d = Mathf.Abs(off); best = Tunnel.Wrap(Line(i, Age) + (off < 0f ? -1f : 1f) * 0.185f); } }
            return best;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Live || prevZ > 2.5f) return false;       // from close beside it, at the wall in front of you
            for (int i = 0; i < Count; i++)
            {
                if (!Stands(i, Age) || Mathf.Abs(Tunnel.Delta(Line(i, Age), angle)) > 0.235f) continue;
                Vector3 at = Tunnel.Point(Line(i, Age), 1.5f);
                Effects.I.Sparks(at, Shards.Cyan, 3);
                hp[i] -= damage;
                if (hp[i] > 0f) { AudioHub.I.Play(Sfx.Ping, 0.3f, 1.2f); return true; }
                gone[i] = Age; hp[i] = hits;
                Breakup.I.Wreck(spoke[i], at, Vector3.back * 2f, 1.5f, 1.4f, 0f, 16, 0f);
                Effects.I.Sparkle(at, Shards.Cyan, 12, 1.5f);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.6f);
                Juice.I.Shake(0.25f);
                game.AddScore(250, at);
                return true;
            }
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                float g = Age < WarnTime ? Mathf.Pow(Warned01, 1.6f) : 1f - Left01, back = gone[i] < 0f ? 1f : Mathf.Clamp01((Age - gone[i] - Regrow + 1.1f) / 1.1f);
                if (gone[i] >= 0f && Age > gone[i] + Regrow) gone[i] = -1f;
                g *= back;
                if (spoke[i].gameObject.activeSelf != g > 0.01f) spoke[i].gameObject.SetActive(g > 0.01f);
                float thick = Mathf.Lerp(0.3f, 1f, g) * (Left01 > 0f ? 1f - Left01 : 1f);
                spoke[i].localPosition = new Vector3(0f, 0f, deep);
                spoke[i].localRotation = Forge.Turn(Line(i, Age) * Mathf.Rad2Deg);
                spoke[i].localScale = new Vector3(g, thick, g);
            }
            float mid = (first - Cell + Turned(Age)) * Mathf.Rad2Deg, k = Mathf.Clamp01((Age - fill + 0.3f) / 0.3f) * (1f - Left01);
            bool warn = Age > fill - 1.5f && Age < fill && Mathf.Repeat(Age * 7f, 1f) < 0.6f;
            if (warning.gameObject.activeSelf != warn) warning.gameObject.SetActive(warn);
            warning.localRotation = needles.localRotation = Forge.Turn(mid);
            if (needles.gameObject.activeSelf != k > 0f) needles.gameObject.SetActive(k > 0f);
            needles.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, k)) * Mathf.Lerp(0.86f, 1f, k);
            if (filled || Age < fill) return;
            filled = true;
            AudioHub.I.Play(Sfx.Boom, 0.7f, 1.4f);
            Juice.I.Shake(0.3f);
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.Hit, 0.9f, 1.5f); Juice.I.Shake(0.3f); }
        protected override void OnDestroy() { foreach (string n in new[] { "Needle Crystal", "Needle Light", "Motes" }) foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) if (f.name == n) Destroy(f.sharedMesh); }
    }

    // ================================================================ 19

    /// <summary>
    /// THE HOLDOUT. A siege machine on two braced legs with a reactor for a body, a hammer for each hand and a blank plate where
    /// a face would be. Nobody told it the war was over. It beats the deck in strict time and each blow sends a ring of broken
    /// plate out through yours: only a roll on the beat passes. While both hammers are up the face stands open.
    /// </summary>
    public sealed class Holdout : KitBoss
    {
        static readonly Color Steel = new Color(0.25f, 0.245f, 0.275f), Worn = new Color(0.3f, 0.2f, 0.13f), Bone = new Color(0.37f, 0.36f, 0.35f), Reactor = new Color(1f, 0.36f, 0.1f), White = new Color(0.9f, 0.95f, 1f);
        /// <summary>One blow to the next: long enough for the roll to come back.</summary>
        const float Beat = 3.25f, Big = 1.28f;
        readonly Transform[] arm = new Transform[2], fore = new Transform[2], plate = new Transform[2], legs = new Transform[2];
        readonly float[] lift = new float[2], want = new float[2], quick = { 4f, 4f };
        readonly List<MeshRenderer> eyes = new List<MeshRenderer>();
        Transform frame, drum, backlight, pack;
        Timed face;
        float gape, slump, jolt;
        int beats;

        protected override float Grade => 0.45f;
        protected override float Uptime => 0.47f;
        protected override bool HullTurns => false;

        protected override void Build()
        {
            Body.Radius = R * 0.8f;
            backlight = Around.Backlight(Hull, new Color(0.6f, 0.62f, 0.85f), 0.32f, R * 4.4f);
            frame = Smith.Node(Hull, "Frame", new Vector3(0f, 0.9f, 0f));
            // The body: a reactor drum lying toward you, hooped, with the shoulders bolted across it.
            Sculpt body = new Sculpt(), hoops = new Sculpt(), worn = new Sculpt(), iron = new Sculpt(), lit = new Sculpt();
            body.Lathe(new[] { new Vector2(0f, 2.6f), new Vector2(2f, 2.4f), new Vector2(2.7f, 1.4f), new Vector2(2.75f, -1.1f), new Vector2(2.3f, -1.7f), new Vector2(1.75f, -1.75f) }, 14, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 4; k++) hoops.Lathe(new[] { new Vector2(2.6f, -0.2f), new Vector2(3.05f, -0.16f), new Vector2(3.05f, 0.16f), new Vector2(2.6f, 0.2f) }, 14, new Vector3(0f, 0f, 1.5f - k * 0.86f), Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; hoops.Box(Yard.At(a, 2.5f, -1.45f), new Vector3(0.6f, 0.5f, 0.5f), Forge.Turn(a * Mathf.Rad2Deg)); }
            for (int s = -1; s <= 1; s += 2)
            {
                // Shoulder housings like gun turrets, plated in courses.
                worn.Lump(new Vector3(s * 3.9f, 1.7f, 0.1f), new Vector3(1.45f, 1.35f, 1.5f), Quaternion.identity, 0.03f, 10, 6);
                for (int k = 0; k < 3; k++) body.Box(new Vector3(s * (3.3f + 0.75f * k), 3f - 0.5f * k, -0.5f), new Vector3(1.05f, 0.34f, 2.5f - 0.3f * k), Quaternion.Euler(-6f, 0f, -s * (12f + 22f * k)));
                iron.Beam(new Vector3(s * 2f, 1.2f, -0.6f), new Vector3(s * 3.6f, 1.7f, -0.4f), 0.9f).Beam(new Vector3(s * 1.8f, -1.6f, 0f), new Vector3(s * 3.3f, 0.9f, 0f), 0.5f);
                for (int k = 0; k < 3; k++) iron.Rod(new Vector3(s * (0.8f + 0.5f * k), 2.5f, 1f + 0.3f * k), new Vector3(s * (1f + 0.6f * k), 4.4f - 0.5f * k, 1.6f + 0.3f * k), 0.24f, 7);
                for (int k = 0; k < 2; k++) lit.Box(new Vector3(s * (3.55f + 0.7f * k), 2.1f - 0.3f * k, -1.44f), new Vector3(0.34f, 0.13f, 0.1f), Quaternion.Euler(0f, 0f, -s * 14f));
            }
            // Hips, and the ammunition hoist down its middle.
            iron.Box(new Vector3(0f, -2.9f, 0.4f), new Vector3(3.4f, 0.9f, 1.8f)).Box(new Vector3(0f, -3.4f, 0.1f), new Vector3(1.5f, 1f, 1.7f));
            for (int k = 0; k < 4; k++) iron.Box(new Vector3(0f, -2.3f - 0.42f * k, -0.75f), new Vector3(1.2f - 0.1f * k, 0.26f, 0.5f));
            drum = Smith.Node(frame, "Reactor Body");
            Forms.Put(drum, "Body", body, Yard.Armour(Steel, 2.2f));
            Forms.Put(drum, "Hoops", hoops, Yard.Armour(Steel * 0.66f, 1.4f));
            Forms.Put(drum, "Shoulders", worn, Yard.Armour(Worn, 1.8f));
            Forms.Put(drum, "Iron", iron, Yard.Armour(Yard.Dark * 1.35f, 1.4f));
            eyes.Add(Forms.Put(drum, "Slits", lit, Look.Glow(Reactor, 1.7f)).GetComponent<MeshRenderer>());
            // Unit markings: a white bar across each pauldron, worn through.
            Forms.Put(drum, "Markings", new Sculpt().Box(new Vector3(-3.7f, 2.92f, -1.35f), new Vector3(0.2f, 0.06f, 0.9f), Quaternion.Euler(-6f, 0f, 24f)).Box(new Vector3(-3.35f, 3.05f, -1.35f), new Vector3(0.2f, 0.06f, 0.9f), Quaternion.Euler(-6f, 0f, 16f)), Look.Lit(new Color(0.6f, 0.6f, 0.62f), 0.15f));
            pack = Smith.Node(drum, "Spent Racks", new Vector3(0f, 3.2f, 1.6f));
            Forms.Put(pack, "Racks", new Sculpt().Box(Vector3.zero, new Vector3(3.6f, 1f, 1.4f)).Rod(new Vector3(-1.2f, 0.4f, -0.4f), new Vector3(-1.5f, 2.4f, 0.3f), 0.09f, 5).Rod(new Vector3(1.4f, 0.4f, 0f), new Vector3(1.6f, 3.1f, 0.4f), 0.07f, 5), Yard.Armour(Steel * 0.8f, 1.3f));

            // The face: a blank armoured plate in two leaves.
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                plate[i] = Smith.Node(drum, "Face", new Vector3(s * 1.75f, 0f, -1.85f));
                var leaf = new Sculpt();
                Vector3[] F(float z, float k) => new[] { new Vector3(0f, 1.1f * k, z), new Vector3(-s * 0.7f, 1.75f * k, z), new Vector3(-s * 1.73f, 1.9f * k, z), new Vector3(-s * 1.73f, -1.9f * k, z), new Vector3(-s * 0.7f, -1.75f * k, z), new Vector3(0f, -1.1f * k, z) };
                Forms.Loft(leaf, new[] { F(0.1f, 1f), F(-0.35f, 0.94f), F(-0.62f, 0.62f) });
                Forms.Put(plate[i], "Leaf", leaf, Yard.Armour(Bone, 1.9f));
                Forms.Put(plate[i], "Rivets", new Sculpt().Box(new Vector3(-s * 0.95f, 1.28f, -0.52f), new Vector3(1.1f, 0.12f, 0.16f)).Box(new Vector3(-s * 0.95f, -1.28f, -0.52f), new Vector3(1.1f, 0.12f, 0.16f)).Box(new Vector3(-s * 0.4f, 0f, -0.55f), new Vector3(0.14f, 1.8f, 0.14f)), Yard.Armour(Worn * 0.8f, 1f));
            }
            Hull.localScale = Vector3.one * Big;
            Transform heart = NewNode("Reactor Face");
            heart.localScale = Vector3.one * Big;
            heart.localPosition = new Vector3(0f, 0.9f, -1.65f);
            Lamp(heart, new Sculpt().Lathe(new[] { new Vector2(0f, 0.34f), new Vector2(0.34f, 0.24f), new Vector2(0.44f, 0f), new Vector2(0f, -0.1f) }, 12, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)).Done("reactor eye"), Vector3.zero);
            // Behind the plate, a furnace grate: slats of fire between steel.
            var bars = new Sculpt();
            for (int k = -2; k <= 2; k++) bars.Box(new Vector3(0f, k * 0.56f, 0.06f), new Vector3(2.9f - 0.42f * k * k * 0.9f, 0.2f, 0.2f));
            Lamp(heart, bars.Done("reactor bars"), Vector3.zero);
            Forms.Put(heart, "Grate", new Sculpt().Box(new Vector3(-0.72f, 0f, -0.06f), new Vector3(0.18f, 2.7f, 0.24f)).Box(new Vector3(0.72f, 0f, -0.06f), new Vector3(0.18f, 2.7f, 0.24f)).Lathe(new[] { new Vector2(0.46f, 0f), new Vector2(0.72f, 0f), new Vector2(0.62f, 0.3f), new Vector2(0.48f, 0.3f) }, 12, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)), Yard.Armour(Yard.Dark * 1.4f, 1f));
            Core = new Part { Name = "Reactor", T = heart, Hp = 100, Max = 100, Color = Reactor, Size = 2.4f };
            Guard(face = new Timed(1.9f), Core);
            for (int i = 0; i < 2; i++) { Leg(i, i == 0 ? -1f : 1f); Arm(i, i == 0 ? -1f : 1f); }
        }

        void Leg(int i, float s)
        {
            Transform t = legs[i] = Smith.Node(Hull, "Leg", new Vector3(s * 1.7f, -2f, 0.4f));
            Sculpt steel = new Sculpt(), iron = new Sculpt(), worn = new Sculpt();
            Vector3 knee = new Vector3(s * 1.9f, -1.7f, -0.9f), foot = new Vector3(s * 2.3f, -4.8f, 0.2f);
            iron.Lump(Vector3.zero, Vector3.one * 0.85f, Quaternion.identity, 0f, 9, 6).Lump(knee, Vector3.one * 0.72f, Quaternion.identity, 0f, 9, 6);
            steel.Wedge(Vector3.zero, knee, 0.75f, 0.62f, 0.7f, 0.6f).Wedge(knee + new Vector3(0f, 0.3f, -0.1f), foot, 0.6f, 0.85f, 0.7f, 0.75f);
            worn.Box(knee + new Vector3(0f, 0f, -0.55f), new Vector3(1.2f, 1.3f, 0.36f), Quaternion.Euler(12f, 0f, s * 6f));
            iron.Rod(new Vector3(s * 0.2f, -0.2f, 0.9f), foot + new Vector3(0f, 1f, 0.8f), 0.2f, 6);
            // A foot like a bridge pier, three spades dug in, and a brace out behind.
            steel.Box(foot + new Vector3(0f, -0.3f, 0f), new Vector3(2.3f, 0.8f, 2.4f));
            for (int k = -1; k <= 1; k++) iron.Wedge(foot + new Vector3(k * 0.8f, -0.4f, -1f), foot + new Vector3(k * 1.1f, -1.3f, -1.9f), 0.3f, 0.08f, 0.3f, 0.1f);
            iron.Beam(foot + new Vector3(s * 0.4f, 1.6f, 0.4f), foot + new Vector3(s * 2.6f, -0.8f, 1.6f), 0.34f).Box(foot + new Vector3(s * 2.7f, -0.9f, 1.6f), new Vector3(1.1f, 0.4f, 1.1f));
            Forms.Put(t, "Armour", steel, Yard.Armour(Steel * 0.9f, 1.8f));
            Forms.Put(t, "Joints", iron, Yard.Armour(Yard.Dark * 1.35f, 1.3f));
            Forms.Put(t, "Knee", worn, Yard.Armour(Worn, 1.4f));
        }

        void Arm(int i, float s)
        {
            // Built hanging along +x for the right and turned over for the left: shoulder, ram, and the hammer on the end of it.
            Transform a = arm[i] = Smith.Node(frame, "Arm", new Vector3(s * 4.3f, 1.7f, -0.3f));
            Sculpt steel = new Sculpt(), iron = new Sculpt();
            iron.Lump(Vector3.zero, Vector3.one * 0.85f, Quaternion.identity, 0f, 9, 6).Rod(new Vector3(0.3f, 0.52f, 0f), new Vector3(2f, 0.4f, 0f), 0.2f, 6).Rod(new Vector3(0.3f, -0.52f, 0f), new Vector3(2f, -0.4f, 0f), 0.2f, 6);
            steel.Wedge(new Vector3(0.4f, 0f, 0f), new Vector3(2.4f, 0f, 0f), 0.52f, 0.66f, 0.6f, 0.7f);
            Forms.Put(a, "Upper", steel, Yard.Armour(Steel, 1.6f));
            Forms.Put(a, "Joint", iron, Yard.Armour(Yard.Dark * 1.35f, 1.2f));
            Transform f = fore[i] = Smith.Node(a, "Hammer", new Vector3(2.4f, 0f, 0f));
            Sculpt shaft = new Sculpt(), head = new Sculpt(), band = new Sculpt(), hot = new Sculpt();
            shaft.Lump(Vector3.zero, Vector3.one * 0.7f, Quaternion.identity, 0f, 9, 6).Rod(Vector3.zero, new Vector3(3f, 0f, 0f), 0.36f, 8).Rod(new Vector3(0.2f, 0.5f, 0.2f), new Vector3(2.4f, 0.44f, 0.2f), 0.13f, 6);
            Vector3[] H(float y, float k) => new[] { new Vector3(3.5f - 1.05f * k, y, 1.1f * k), new Vector3(3.5f - 1.05f * k, y, -1.1f * k), new Vector3(3.5f - 0.4f * k, y, -1.45f * k), new Vector3(3.5f + 0.6f * k, y, -1.45f * k), new Vector3(3.5f + 1.05f * k, y, -0.9f * k), new Vector3(3.5f + 1.05f * k, y, 1.1f * k) };
            Forms.Loft(head, new[] { H(-1.9f, 0.8f), H(-1.7f, 1f), H(-0.8f, 0.94f), H(-0.6f, 0.76f), H(0.7f, 0.76f), H(0.9f, 0.9f), H(1.6f, 0.84f), H(1.75f, 0.6f) });
            for (int k = -1; k <= 1; k += 2) band.Box(new Vector3(3.5f, k * 1.15f - 0.1f, 0f), new Vector3(2.16f, 0.26f, 2.7f));
            hot.Box(new Vector3(3.5f, 0.05f, -1.14f), new Vector3(1f, 0.2f, 0.1f)).Box(new Vector3(3.5f, -0.24f, -1.14f), new Vector3(1f, 0.08f, 0.1f));
            Forms.Put(f, "Shaft", shaft, Yard.Armour(Yard.Dark * 1.5f, 1.2f));
            Forms.Put(f, "Head", head, Yard.Armour(Steel * 1.1f, 1.9f));
            Forms.Put(f, "Bands", band, Yard.Armour(Worn, 1.2f));
            eyes.Add(Forms.Put(f, "Charge", hot, Look.Glow(Reactor, 1.7f)).GetComponent<MeshRenderer>());
        }

        Vector3 Head(int i) => fore[i].TransformPoint(new Vector3(3.5f, -1.8f, 0f));

        void Land(int i, float power)
        {
            Vector3 at = Head(i);
            jolt = 1f;
            Effects.I.Debris(at, Steel * 1.6f, 7, 1.4f);
            Vfx.I.Wake(at, Reactor, 4.5f);
            Effects.I.Sparks(at, Yard.Gold, 6);
            AudioHub.I.Play(Sfx.BigBoom, 0.75f * power, 0.55f);
            Juice.I.Shake(0.5f * power);
        }

        /// <summary>Both up, the face open between them, and down together on the beat.</summary>
        IEnumerator Strike()
        {
            beats++;
            want[0] = want[1] = 1f; quick[0] = quick[1] = 3.6f;
            AudioHub.I.Play(Sfx.Flick, 0.7f, 0.5f);
            yield return Wait(0.3f);
            face.Show(1.75f);
            for (int k = 0; k < 3; k++) { yield return Wait(0.5f); AudioHub.I.Play(Sfx.Ping, 0.55f, k == 2 ? 0.9f : 0.6f); }     // the count
            yield return Wait(0.2f);
            want[0] = want[1] = 0f; quick[0] = quick[1] = 11f;
            yield return Wait(0.11f);
            Land(0, 1f); Land(1, 1f);
            G.AddHazard(BeatRing.Create(G.HazardRoot, Z - 1f, 0.78f));
        }

        IEnumerator Slam(int i, float angle)
        {
            want[i] = 1.3f; quick[i] = 6f;
            HammerFall h = HammerFall.Create(G.HazardRoot, angle, 0.95f, 0.45f);
            G.AddHazard(h);
            yield return Wait(0.8f);
            want[i] = -0.25f; quick[i] = 12f;
            yield return Wait(0.15f);
            jolt = 0.7f;
            yield return Wait(0.35f);
            want[i] = 0f; quick[i] = 4f;
        }

        protected override IEnumerator Round()
        {
            for (int n = 0; n < 3; n++)
            {
                float from = FightTime;
                yield return Strike();
                if (Halved)
                {
                    // No rest after the ring: one hammer comes for where you landed.
                    yield return Wait(0.62f + 0.35f);
                    StartCoroutine(Slam(n % 2, G.Player.Angle));
                }
                while (FightTime - from < Beat) yield return null;
            }
            yield return Wait(0.2f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                StartCoroutine(Slam(n % 2, G.Player.Angle + (n % 2 == 0 ? 0f : 0.14f)));
                yield return Wait(Halved ? 0.8f : 0.95f);
            }
            face.Show(1.2f);
            yield return Wait(1f);
        }

        protected override void OnLit(Part p, bool lit) => AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.5f, 0.45f);

        protected override void OnHalved()
        {
            // One leaf of the face goes for good, and the racks on its back.
            Vector3 at = plate[0].position;
            Vfx.I.Fireball(at, 2f, Reactor);
            Breakup.I.Wreck(pack, pack.position, new Vector3(0f, 5f, 0f), 1.4f, 1.8f, 0.5f, 18);
            pack.gameObject.SetActive(false);
            foreach (MeshRenderer e in eyes) e.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.06f), 2.1f);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.8f);
            Juice.I.Shake(0.7f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State != St.Dying) CoreOpen = face.Open(Core);
            gape = Mathf.MoveTowards(gape, State == St.Dying ? 1f : CoreOpen ? 1f : Halved ? 0.16f : 0f, dt * 4f);
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 3.4f);
            float raise = Mathf.Max(0f, (lift[0] + lift[1]) * 0.5f), step = Mathf.Sin(FightTime * 1.2f);
            frame.localPosition = new Vector3(0.12f * step, 0.9f + 0.45f * raise - 0.6f * jolt - slump * 1.7f, -0.2f * jolt);
            frame.localRotation = Quaternion.Euler(-7f * raise + 9f * jolt + 15f * slump, 0f, 1.6f * step + (lift[1] - lift[0]) * 5f + 7f * slump);
            Core.T.localPosition = (frame.localPosition + frame.localRotation * new Vector3(0f, 0f, -1.65f)) * Big;
            Core.T.localRotation = frame.localRotation;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                lift[i] = Mathf.MoveTowards(lift[i], want[i], dt * quick[i]);
                float up = Mathf.LerpUnclamped(-52f, 58f, lift[i]), bend = Mathf.LerpUnclamped(-34f, 38f, lift[i]);
                arm[i].localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, up);
                fore[i].localRotation = Quaternion.Euler(0f, 0f, bend);
                plate[i].localRotation = Quaternion.Euler(0f, -s * 118f * gape, 0f);
                legs[i].localRotation = Quaternion.Euler(0f, 0f, -s * (3f * jolt + 5f * slump));
            }
        }

        protected override IEnumerator Die()
        {
            face.Hide();
            Vector3 at = CentrePos + new Vector3(0f, 0.9f, -2.5f);
            Vfx.I.Fireball(at, 3f, Reactor);
            for (int i = 0; i < 2; i++) { Breakup.I.Wreck(plate[i], at, new Vector3(i == 0 ? -4f : 4f, 1f, -4f), 1.4f, 1.8f, 0f, 9); plate[i].gameObject.SetActive(false); }
            Core.T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Flash(Color.white, 0.4f);
            // Four more blows, each slower than the last. Nothing comes out of them.
            for (int n = 0; n < 4; n++)
            {
                float slow = 1f + 0.55f * n;
                want[0] = want[1] = 0.95f - 0.22f * n; quick[0] = quick[1] = 3.4f / slow;
                yield return Wait(0.34f * slow);
                want[0] = want[1] = 0f; quick[0] = quick[1] = 8f / slow;
                yield return Wait(0.13f * slow);
                Land(0, 0.9f - 0.2f * n); Land(1, 0.9f - 0.2f * n);
                Vfx.I.Fireball(CentrePos + new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, 3f), -2f), 1.1f, Reactor);
                foreach (MeshRenderer e in eyes) e.sharedMaterial = Look.Glow(new Color(1f, 0.16f, 0.06f), Mathf.Max(0.15f, 1.5f - 0.45f * n));
                yield return Wait(0.1f * slow);
            }
            foreach (MeshRenderer e in eyes) e.sharedMaterial = Look.Lit(new Color(0.05f, 0.04f, 0.04f));
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { slump = Tunnel.EaseInOut(t / 1.1f); yield return null; }
            yield return Wait(0.5f);
        }
    }

    /// <summary>What the hammers knock out of the deck: a ring of broken plate with fire behind it, out through yours. There is
    /// nowhere on the ring to stand. A roll in the air as it passes goes over it.</summary>
    public sealed class BeatRing : Standing
    {
        const float Thick = 0.1f;
        const int Count = 40;
        readonly Transform[] bits = new Transform[Count];
        float fromZ, travel;

        public static BeatRing Create(Transform parent, float fromZ, float travel)
        {
            BeatRing b = New<BeatRing>(parent, "Beat Ring", travel - Thick, Thick * 2f, false);
            b.fromZ = fromZ; b.travel = travel;
            for (int i = 0; i < Count; i++)
            {
                Transform t = b.bits[i] = Smith.Node(b.transform, "Broken Plate");
                int k = i % 5;
                Act01A.Weld(t, "beat-plate-" + k, Yard.Armour(new Color(0.3f, 0.28f, 0.29f), 1.2f), s => s.Box(new Vector3(0.3f * (k % 2), 0f, 0f), new Vector3(1.1f + 0.4f * Forms.Hash(k), 0.9f + 0.3f * Forms.Hash(k, 2), 0.18f), Quaternion.Euler(24f * (k - 2), 31f * (k - 2), 17f * k)).Box(new Vector3(-0.5f, 0.3f, 0.2f), new Vector3(0.5f, 0.4f, 0.12f), Quaternion.Euler(50f * k, 20f, 0f)));
                Act01A.Weld(t, "beat-fire-" + k, Look.Glow(new Color(1f, 0.34f + 0.08f * (k % 2), 0.08f), 1.9f), s => s.Tube(new[] { new Vector3(-0.1f, 0f, 0.1f), new Vector3(-0.9f, 0.1f * (k - 2), 0.8f), new Vector3(-2.5f - 0.4f * (k % 3), 0.2f * (k - 2), 2.4f) }, new[] { 0.3f, 0.26f, 0f }, 5));
            }
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.5f;

        public override bool Threatens(float angle, float within)
        {
            float left = travel - Age;
            return left > -Thick && left < 0.35f && Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, angle)) < 1.7f;
        }

        protected override void Draw(float dt)
        {
            float k = Age / travel, z = k < 1f ? fromZ * (1f - k) : -(k - 1f) * 11f, r = Mathf.Lerp(2f, 8f, Mathf.Clamp01(k)) + Mathf.Max(0f, k - 1f) * 9f, size = Mathf.Lerp(0.4f, 1f, k) * (1f - Left01);
            for (int i = 0; i < Count; i++)
            {
                float a = i * Tunnel.TwoPi / Count + 0.05f * Forms.Hash(i), j = Forms.Hash(i, 3) - 0.5f;
                bits[i].localPosition = Yard.At(a, r + 0.7f * j, z + 1.2f * j);
                bits[i].localRotation = Forge.Turn(a * Mathf.Rad2Deg) * Quaternion.Euler(Age * 200f * j, 0f, 0f);
                bits[i].localScale = Vector3.one * Mathf.Max(0.01f, size);
            }
        }

        protected override void OnStrike() { AudioHub.I.Play(Sfx.WallPass, 1f, 0.7f); Juice.I.Shake(0.35f); }
        protected override void OnDestroy() { }
    }

    /// <summary>One hammer brought down on the ring where you were: shadow first, then four hundred tons of it.</summary>
    public sealed class HammerFall : Standing
    {
        const float Half = 0.27f;
        float angle;
        Transform hammer;
        readonly List<MeshRenderer> marks = new List<MeshRenderer>();

        public static HammerFall Create(Transform parent, float angle, float warn, float hold)
        {
            HammerFall h = New<HammerFall>(parent, "Hammer Fall", warn, hold, true);
            h.angle = Tunnel.Wrap(angle);
            // Brackets where it will land, not a ring.
            for (int e = -1; e <= 1; e += 2) h.marks.Add(Forms.Put(h.transform, "Bracket", new Sculpt().Beam(Yard.At(angle + e * Half, 6.9f), Yard.At(angle + e * Half, 9f), 0.16f).Beam(Yard.At(angle + e * Half, 9f), Yard.At(angle + e * Half * 0.6f, 9.1f), 0.16f).Beam(Yard.At(angle + e * Half, 6.9f), Yard.At(angle + e * Half * 0.6f, 6.85f), 0.16f), Look.Glow(Look.Danger, 2f)).GetComponent<MeshRenderer>());
            Transform t = h.hammer = Smith.Node(h.transform, "Hammer");
            Act01A.Weld(t, "slam-head", Yard.Armour(new Color(0.27f, 0.265f, 0.3f), 2.2f), s =>
            {
                Vector3[] H(float x, float k) => new[] { new Vector3(x, 2.05f * k, 1.7f * k), new Vector3(x, 2.05f * k, -1.2f * k), new Vector3(x, 1.2f * k, -1.8f * k), new Vector3(x, -1.2f * k, -1.8f * k), new Vector3(x, -2.05f * k, -1.2f * k), new Vector3(x, -2.05f * k, 1.7f * k) };
                Forms.Loft(s, new[] { H(5.7f, 0.86f), H(6f, 1f), H(7.3f, 0.98f), H(7.6f, 0.84f), H(9.6f, 0.84f), H(10f, 1f), H(11.2f, 0.94f), H(11.5f, 0.7f) });
            });
            Act01A.Weld(t, "slam-band", Yard.Armour(new Color(0.3f, 0.2f, 0.13f), 1.4f), s => s.Box(new Vector3(7.9f, 0f, 0f), new Vector3(0.4f, 3.9f, 3.4f)).Box(new Vector3(9.3f, 0f, 0f), new Vector3(0.4f, 3.9f, 3.4f)));
            Act01A.Weld(t, "slam-shaft", Yard.Armour(Yard.Dark * 1.5f, 1.4f), s => s.Rod(new Vector3(8.6f, 0f, 1f), new Vector3(20f, 0f, 9f), 0.8f, 8).Rod(new Vector3(9f, 1.1f, 1.2f), new Vector3(20f, 1f, 9f), 0.24f, 6));
            Act01A.Weld(t, "slam-charge", Look.Glow(new Color(1f, 0.3f, 0.08f), 1.8f), s => s.Box(new Vector3(8.6f, 0f, -1.56f), new Vector3(0.24f, 2f, 0.1f)).Box(new Vector3(8.25f, 0f, -1.56f), new Vector3(0.1f, 2f, 0.1f)));
            h.Draw(0f);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float at) { float d = p.magnitude; return d > 0.7f - hull && Mathf.Abs(Tunnel.Delta(angle, Mathf.Atan2(p.y, p.x))) < Half + hull / Mathf.Max(0.3f, d); }

        protected override void Draw(float dt)
        {
            float k = Mathf.Clamp01((Age - WarnTime + 0.3f) / 0.3f), off = Mathf.Lerp(15f, 0f, k * k) + 17f * Left01 * Left01;
            hammer.gameObject.SetActive(Age > WarnTime - 0.42f);
            hammer.localRotation = Forge.Turn(angle * Mathf.Rad2Deg);
            hammer.localPosition = hammer.localRotation * new Vector3(off, 0f, 0f);
            foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink;
        }

        protected override void OnStrike()
        {
            Vector3 at = Yard.At(angle, 6f, -1f);
            Effects.I.Debris(at, new Color(0.5f, 0.48f, 0.5f), 8, 1.3f);
            Effects.I.Sparks(at, Yard.Gold, 6);
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 0.7f);
            Juice.I.Shake(0.45f);
        }

        protected override void OnDestroy() { foreach (MeshRenderer m in marks) if (m != null) Destroy(m.GetComponent<MeshFilter>().sharedMesh); }
    }

    // ================================================================ 20

    /// <summary>
    /// TWIN DREADNOUGHTS. The two flagships of the war, one in violet crystal and one in grey iron, driven through each other at
    /// the bow and burning there in a broken cross. Neither has stopped firing. Their broadsides cross your ring at whatever
    /// height you hold, and land on the other ship: so each can only be holed by its enemy. Hole both, and the magazine they now share lies open.
    /// </summary>
    public sealed class TwinDreadnoughts : KitBoss
    {
        static readonly Color Violet = new Color(0.25f, 0.155f, 0.43f), Iron = new Color(0.235f, 0.24f, 0.265f), Rust = new Color(0.29f, 0.17f, 0.11f), Magazine = new Color(1f, 0.44f, 0.08f), Rim = new Color(0.6f, 0.3f, 1f);
        static readonly float[] Angles = { -21f, 25f };
        const float Stern = 9.6f, Bow = -3.4f;
        readonly Transform[] ship = new Transform[2], jaw = new Transform[4];
        readonly Transform[,] armour = new Transform[2, 3], holes = new Transform[2, 3], guns = new Transform[2, 3];
        readonly float[] shudder = new float[2], recoil = new float[2];
        readonly int[] holed = new int[2];
        Transform backlight, magazine;
        Timed open;
        float gape, burn;

        protected override float Grade => 0.8f;
        protected override float Uptime => 0.46f;

        protected override void Build()
        {
            Body.Radius = R * 0.84f;
            backlight = Around.Backlight(Hull, new Color(0.6f, 0.35f, 0.75f), 0.36f, R * 5f);
            for (int i = 0; i < 2; i++)
            {
                ship[i] = Smith.Node(Hull, i == 0 ? "Crystal Dreadnought" : "Iron Dreadnought", new Vector3(0f, 0f, i == 0 ? 0.9f : -0.5f));
                ship[i].localScale = Vector3.one * 1.42f;
                if (i == 0) CrystalShip(ship[0]); else IronShip(ship[1]);
                for (int k = 0; k < 3; k++) Section(i, k);
            }
            Crush();
            magazine = NewNode("Magazine");
            magazine.localPosition = new Vector3(0f, 0f, -2.4f);
            // Racks of charges, burning from the inside.
            var racks = new Sculpt();
            for (int k = 0; k < 7; k++) { float a = k == 6 ? 0f : k * Mathf.PI / 3f, r = k == 6 ? 0f : 0.72f; racks.Lathe(new[] { new Vector2(0f, 0.4f), new Vector2(0.24f, 0.2f), new Vector2(0.31f, -0.3f), new Vector2(0f, -0.4f) }, 7, Yard.At(a, r), Quaternion.Euler(-90f, 0f, 0f)); }
            Lamp(magazine, racks.Done("charges"), Vector3.zero);
            Core = new Part { Name = "Shared Magazine", T = magazine, Hp = 100, Max = 100, Color = Magazine, Size = 3f };
            Guard(open = new Timed(5f), Core);
        }

        static float S(int i) => i == 0 ? -1f : 1f;

        /// <summary>One frame of a hull that lies along x: half as tall above its waterline as h, below as k, d deep.</summary>
        static Vector3[] Frame(float x, float h, float k, float d, float y = 0f) => new[] { new Vector3(x, y + h, d * 0.55f), new Vector3(x, y + h, -d * 0.55f), new Vector3(x, y + h * 0.35f, -d), new Vector3(x, y - k * 0.3f, -d * 0.94f), new Vector3(x, y - k, -d * 0.3f), new Vector3(x, y - k, d * 0.3f), new Vector3(x, y - k * 0.3f, d * 0.94f), new Vector3(x, y + h * 0.35f, d) };

        void CrystalShip(Transform t)
        {
            Sculpt hull = new Sculpt(), dark = new Sculpt(), crystal = new Sculpt(), lit = new Sculpt(), city = new Sculpt();
            // Long, high-shouldered, its stern swept up like a horn.
            Forms.Loft(hull, new[] { Frame(3.2f, 0.2f, 0.12f, 0.2f, -0.3f), Frame(1.4f, 0.8f, 0.7f, 0.9f), Frame(-1.6f, 1.15f, 1.05f, 1.35f), Frame(-5.4f, 1.25f, 1.1f, 1.5f), Frame(-8f, 1.15f, 0.8f, 1.2f, 0.35f), Frame(-Stern, 0.7f, 0.35f, 0.7f, 1.05f) });
            for (int k = 0; k < 13; k++)
            {
                // Crystal armour: grown along the back like a mane, the tallest amidships.
                float x = -0.6f - k * 0.7f, h = Mathf.Sin(Mathf.InverseLerp(-0.6f, -9f, x) * Mathf.PI) * 1.5f + 0.5f, j = Forms.Hash(k, 2);
                crystal.Spar(new Vector3(x, 0.9f, -0.2f + 0.6f * (j - 0.5f)), new Vector3(x - 0.7f - 0.6f * j, 1.2f + h * (0.8f + 0.5f * j), 0.3f * (j - 0.5f)), 0.24f + 0.12f * j, k);
                if (k % 2 == 0) crystal.Spar(new Vector3(x, -0.8f, -0.4f), new Vector3(x - 0.9f, -1.5f - 0.7f * j, -0.6f), 0.24f, k + 30);
            }
            for (int k = 0; k < 4; k++) dark.Tube(new[] { new Vector3(-7.4f + 0.2f * k, 0.6f - 0.4f * k, 0.3f), new Vector3(-9.3f, 1.2f - 0.6f * k, 0.6f), new Vector3(-10.9f + 0.4f * k, 2.4f - 1.05f * k, 0.9f) }, new[] { 0.4f, 0.28f, 0f }, 6);
            city.Box(new Vector3(-6.3f, 1.9f, 0.1f), new Vector3(1.8f, 1.6f, 1f), Quaternion.Euler(0f, 0f, 8f)).Box(new Vector3(-6.7f, 3f, 0.1f), new Vector3(0.9f, 1.4f, 0.7f), Quaternion.Euler(0f, 0f, 8f)).Box(new Vector3(-4.7f, 1.6f, 0.1f), new Vector3(1f, 1f, 0.9f));
            dark.Beam(new Vector3(-6.8f, 3.4f, 0.1f), new Vector3(-7.2f, 5.1f, 0.2f), 0.13f).Beam(new Vector3(-7.7f, 4.1f, 0.1f), new Vector3(-6.3f, 4.4f, 0.1f), 0.08f);
            for (int k = 0; k < 3; k++) lit.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.26f, 0.05f), new Vector2(0f, 1.5f - 0.2f * k) }, 8, new Vector3(-Stern - 0.05f, 1.3f - 0.42f * k, 0.1f), Quaternion.Euler(0f, 0f, 90f));
            for (int k = 0; k < 7; k++) lit.Box(new Vector3(-1.4f - 1.05f * k, -0.05f, -1.42f), new Vector3(0.46f, 0.07f, 0.1f));
            Forms.Put(t, "Hull", hull, Yard.Armour(Violet, 2.1f, new Color(0.6f, 0.35f, 1f) * 0.8f));
            Forms.Put(t, "Crystal Armour", crystal, Skins.Of(Surface.Ice, new Color(0.4f, 0.22f, 0.74f), 1.5f, 0.24f));
            Forms.Put(t, "Spines", dark, Yard.Armour(Violet * 0.55f, 1.4f));
            Forms.Put(t, "Citadel", city, Skins.Of(Surface.Windows, new Color(0.16f, 0.11f, 0.26f), 1.9f, 0.06f, new Color(0.75f, 0.5f, 1f) * 0.8f));
            Forms.Put(t, "Lights", lit, Look.Glow(Rim, 1.6f));
            for (int k = 0; k < 3; k++) guns[0, k] = Turret(t, new Vector3(-2.3f - 1.6f * k, 1.25f, -1.05f), Yard.Armour(Violet * 1.2f, 1f), 0.8f, 2);
        }

        void IronShip(Transform t)
        {
            Sculpt hull = new Sculpt(), belt = new Sculpt(), dark = new Sculpt(), lit = new Sculpt(), city = new Sculpt(), rust = new Sculpt();
            // A slab: ram bow, stepped belts, a tower like a cliff, funnels.
            Forms.Loft(hull, new[] { Frame(-3.4f, 0.3f, 0.9f, 0.15f, -0.2f), Frame(-1.6f, 0.95f, 1.2f, 0.95f), Frame(1.2f, 1.1f, 1.3f, 1.5f), Frame(8.2f, 1.1f, 1.25f, 1.55f), Frame(Stern, 0.85f, 0.8f, 1.1f) });
            for (int k = 0; k < 9; k++) (k % 4 == 2 ? rust : belt).Box(new Vector3(0.6f + 1.02f * k, -0.55f - 0.04f * (k % 3), -1.6f), new Vector3(0.96f, 0.9f, 0.2f), Quaternion.Euler(k % 3 == 0 ? 6f : 0f, 0f, 0f));
            belt.Box(new Vector3(4.6f, 1.15f, 0f), new Vector3(8.4f, 0.24f, 2.3f));
            city.Box(new Vector3(5.4f, 2f, 0.1f), new Vector3(2.4f, 1.7f, 1.4f)).Box(new Vector3(5.2f, 3.3f, 0.1f), new Vector3(1.5f, 1.2f, 1.1f)).Box(new Vector3(5.1f, 4.3f, 0.1f), new Vector3(0.9f, 0.9f, 0.8f)).Box(new Vector3(7.6f, 1.7f, 0.1f), new Vector3(1.2f, 1f, 1.2f));
            belt.Box(new Vector3(5.1f, 3.95f, 0.1f), new Vector3(2f, 0.2f, 1.4f)).Box(new Vector3(5.1f, 4.85f, 0.1f), new Vector3(1.4f, 0.2f, 1.1f));
            for (int k = 0; k < 2; k++) { dark.Lathe(new[] { new Vector2(0.42f, 0f), new Vector2(0.36f, 1.7f - 0.3f * k), new Vector2(0.46f, 1.85f - 0.3f * k), new Vector2(0.2f, 1.8f - 0.3f * k) }, 9, new Vector3(6.9f + 0.95f * k, 1.6f, 0.2f), Quaternion.Euler(0f, 0f, -12f)); }
            dark.Beam(new Vector3(5.1f, 4.9f, 0.1f), new Vector3(5.2f, 7f, 0.1f), 0.12f).Beam(new Vector3(4.4f, 5.9f, 0.1f), new Vector3(5.9f, 5.9f, 0.1f), 0.09f).Beam(new Vector3(4.6f, 6.4f, 0.1f), new Vector3(5.7f, 6.4f, 0.1f), 0.07f);
            for (int k = -1; k <= 1; k++) dark.Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.4f, 0.6f), new Vector2(0.3f, 0.6f), new Vector2(0.18f, 0.2f) }, 9, new Vector3(Stern - 0.05f, k * 0.52f, 0f), Quaternion.Euler(0f, 0f, -90f));
            for (int k = -1; k <= 1; k++) lit.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.25f, 0.05f), new Vector2(0f, 1f) }, 8, new Vector3(Stern + 0.3f, k * 0.52f, 0f), Quaternion.Euler(0f, 0f, -90f));
            for (int k = 0; k < 8; k++) if (k != 3) lit.Box(new Vector3(0.9f + 0.98f * k, 0.32f, -1.42f), new Vector3(0.34f, 0.1f, 0.1f));
            for (int k = 0; k < 6; k++) { float a = 3.5f + k * 0.26f; dark.Wedge(new Vector3(-2.6f - 0.1f * k, -0.7f + 0.22f * k, 0f), new Vector3(-3.6f - 0.3f * Mathf.Sin(a), -0.9f + 0.26f * k, -0.2f), 0.2f, 0.05f, 0.3f, 0.08f); }     // the ram, splayed
            Forms.Put(t, "Hull", hull, Yard.Armour(Iron, 2.3f, new Color(0.45f, 0.7f, 1f) * 0.7f));
            Forms.Put(t, "Belt", belt, Yard.Armour(Iron * 0.72f, 1.6f));
            Forms.Put(t, "Rusted Belt", rust, Yard.Armour(Rust, 1.4f));
            Forms.Put(t, "Tower", city, Skins.Of(Surface.Windows, new Color(0.17f, 0.18f, 0.2f), 1.9f, 0.05f, new Color(1f, 0.8f, 0.5f) * 0.9f));
            Forms.Put(t, "Ironwork", dark, Yard.Armour(Yard.Dark * 1.4f, 1.3f));
            Forms.Put(t, "Lights", lit, Look.Glow(new Color(0.45f, 0.78f, 1f), 1.7f));
            for (int k = 0; k < 3; k++) guns[1, k] = Turret(t, new Vector3(k == 2 ? 8.9f : 1.5f + 1.5f * k, k == 1 ? 1.75f : 1.35f, -0.4f), Yard.Armour(Iron * 1.2f, 1f), 1f, 3);
        }

        static Transform Turret(Transform on, Vector3 at, Material m, float size, int barrels)
        {
            Transform t = Smith.Node(on, "Turret", at);
            var s = new Sculpt().Lathe(new[] { new Vector2(0.62f, -0.4f), new Vector2(0.58f, 0f), new Vector2(0f, 0.05f) }, 10, Vector3.zero, Quaternion.identity);
            // Barrels along its own -x: across toward the enemy, whichever side it is on.
            Forms.Loft(s, new[] { new[] { new Vector3(0.6f, 0f, 0.55f), new Vector3(0.6f, 0f, -0.55f), new Vector3(0.6f, 0.55f, -0.5f), new Vector3(0.6f, 0.55f, 0.5f) }, new[] { new Vector3(-0.45f, 0f, 0.6f), new Vector3(-0.45f, 0f, -0.6f), new Vector3(-0.3f, 0.5f, -0.5f), new Vector3(-0.3f, 0.5f, 0.5f) }, new[] { new Vector3(-0.75f, 0.05f, 0.4f), new Vector3(-0.75f, 0.05f, -0.4f), new Vector3(-0.7f, 0.25f, -0.35f), new Vector3(-0.7f, 0.25f, 0.35f) } });
            for (int k = 0; k < barrels; k++) { float z = (k - (barrels - 1) * 0.5f) * 0.3f; s.Rod(new Vector3(-0.6f, 0.22f, z), new Vector3(-2f, 0.3f, z), 0.075f, 6).Rod(new Vector3(-1.86f, 0.29f, z), new Vector3(-2.08f, 0.3f, z), 0.11f, 6); }
            Forms.Put(t, "Gunhouse", s, m);
            t.localScale = Vector3.one * size;
            return t;
        }

        /// <summary>A stretch of side armour that the enemy's shells can take off, and what is behind it.</summary>
        void Section(int i, int k)
        {
            float s = S(i), x = s * (3f + 2.15f * k);
            Transform a = armour[i, k] = Smith.Node(ship[i], "Side Armour", new Vector3(x, 0f, -1.5f)), h = holes[i, k] = Smith.Node(ship[i], "Hole", new Vector3(x, 0f, -1.5f));
            var plate = new Sculpt();
            if (i == 0) for (int n = 0; n < 5; n++) plate.Spar(new Vector3(-0.85f + 0.4f * n, -0.75f, 0f), new Vector3(-0.7f + 0.36f * n, 0.75f - 0.12f * (n % 2), -0.3f), 0.27f, n + k * 6);
            else { for (int n = 0; n < 2; n++) plate.Box(new Vector3(-0.5f + n, 0.05f, -0.12f - 0.05f * n), new Vector3(0.96f, 1.5f, 0.24f)); plate.Box(new Vector3(0f, 0.55f, -0.3f), new Vector3(1.7f, 0.14f, 0.14f)).Box(new Vector3(0f, -0.4f, -0.3f), new Vector3(1.7f, 0.14f, 0.14f)); }
            Forms.Put(a, "Plate", plate, i == 0 ? Skins.Of(Surface.Ice, new Color(0.34f, 0.18f, 0.64f), 1.2f, 0.2f) : Yard.Armour(Iron * 1.25f, 1.4f));
            Sculpt ribs = new Sculpt(), fire = new Sculpt(), black = new Sculpt();
            black.Lump(Vector3.zero, new Vector3(1.05f, 0.8f, 0.2f), Quaternion.identity, 0.24f, 9, 5);
            for (int n = 0; n < 9; n++) { float q = n * 0.7f; ribs.Thorn(Yard.At(q, 0.95f), Yard.At(q + 0.2f, -0.3f - 0.3f * Forms.Hash(n, k)), new Vector3(0f, 0f, -0.35f), 0.12f); }
            for (int n = 0; n < 3; n++) ribs.Beam(new Vector3(-0.6f + 0.6f * n, -0.7f, -0.12f), new Vector3(-0.5f + 0.55f * n, 0.7f, -0.12f), 0.09f);
            for (int n = 0; n < 5; n++) fire.Box(new Vector3(-0.6f + 0.3f * n, 0.4f * Mathf.Sin(n * 2.4f), -0.2f), new Vector3(0.3f, 0.12f, 0.08f), Forge.Turn(n * 47f));
            Forms.Put(h, "Dark", black, Look.Lit(new Color(0.02f, 0.018f, 0.025f)));
            Forms.Put(h, "Frames", ribs, Yard.Armour(Yard.Dark * 1.3f, 0.9f));
            Forms.Put(h, "Fire", fire, Look.Glow(new Color(1f, 0.38f, 0.08f), 1.9f));
            h.gameObject.SetActive(false);
        }

        /// <summary>Where they went through each other: plate folded back like petals, and four great slabs of it lying over the magazine.</summary>
        void Crush()
        {
            Sculpt violet = new Sculpt(), iron = new Sculpt(), hot = new Sculpt();
            for (int k = 0; k < 16; k++)
            {
                float a = k * Tunnel.TwoPi / 16f + 0.2f, j = Forms.Hash(k, 8);
                (k % 2 == 0 ? violet : iron).Wedge(Yard.At(a, 1.25f, -1.3f), Yard.At(a + 0.3f * (j - 0.5f), 2.3f + 1.3f * j, -2.2f - 1.1f * Forms.Hash(k, 9)), 0.5f, 0.12f, 0.2f, 0.06f);
                if (k % 3 == 0) hot.Beam(Yard.At(a + 0.2f, 1.5f, -1.9f), Yard.At(a + 0.3f, 2.4f, -2.2f), 0.09f);
            }
            iron.Lathe(new[] { new Vector2(1.3f, 0f), new Vector2(1.75f, 0f), new Vector2(1.6f, 0.9f), new Vector2(1.35f, 0.9f) }, 11, new Vector3(0f, 0f, -1.3f), Quaternion.Euler(-90f, 0f, 0f));
            Forms.Put(Hull, "Crushed Crystal Plate", violet, Yard.Armour(Violet * 1.1f, 1.2f));
            Forms.Put(Hull, "Crushed Iron Plate", iron, Yard.Armour(Iron * 0.85f, 1.2f));
            Forms.Put(Hull, "Hot Edges", hot, Look.Glow(Yard.Hot, 1.7f));
            for (int k = 0; k < 4; k++)
            {
                Transform t = jaw[k] = Smith.Node(Hull, "Slab");
                t.localRotation = Forge.Turn(k * 90f + 40f);
                Forms.Put(t, "Plate", new Sculpt().Wedge(new Vector3(-0.1f, 0f, -2.85f), new Vector3(1.75f, 0f, -2.6f), 0.35f, 1.35f, 0.16f, 0.24f).Box(new Vector3(0.9f, 0f, -2.95f), new Vector3(1f, 0.2f, 0.16f)), k % 2 == 0 ? Yard.Armour(Violet * 1.15f, 1.3f) : Yard.Armour(Iron, 1.3f));
            }
        }

        // ---------------------------------------------------------------- the fight

        /// <summary>The way a side's shells fly, across the view, with the cross as it lies now.</summary>
        float Way(int from) => Spin + (from == 0 ? 0f : Mathf.PI) + 0.03f;

        /// <summary>A broadside from one ship, at the height you hold now.</summary>
        ShellRow Broadside(int from, float extra = 0f, float warn = 1.2f)
        {
            float way = Way(from);
            Vector2 n = new Vector2(-Mathf.Sin(way), Mathf.Cos(way));
            float off = Mathf.Clamp(Vector2.Dot(G.Player.Position, n) / Tunnel.RingRadius, -0.74f, 0.74f) + extra;
            int to = 1 - from, k = holed[to] % 3;
            recoil[from] = -1f;
            ShellRow row = ShellRow.Create(G.HazardRoot, from, way, off, warn, () => ship[from].TransformPoint(new Vector3(S(from) * 3.6f, 1.4f, -1.4f)), () => ship[to].TransformPoint(new Vector3(S(to) * (3f + 2.15f * k), 0f, -1.6f)), () => Holed(to), () => { recoil[from] = 1f; for (int g = 0; g < 3; g++) Vfx.I.Wake(guns[from, g].TransformPoint(new Vector3(-2.2f, 0.3f, 0f)), from == 0 ? Rim : new Color(0.45f, 0.75f, 1f), 3.4f); });
            G.AddHazard(row);
            return row;
        }

        void Holed(int i)
        {
            if (State != St.Fight) return;
            int k = holed[i]++ % 3;
            Vector3 at = ship[i].TransformPoint(new Vector3(S(i) * (3f + 2.15f * k), 0f, -1.8f));
            shudder[i] = 1f;
            Vfx.I.Fireball(at, 2.5f, Magazine);
            if (armour[i, k].gameObject.activeSelf)
            {
                Breakup.I.Wreck(armour[i, k], at, new Vector3(S(i) * 2f, 1f, -5f), 1.4f, 1.7f, 0.4f, 12);
                armour[i, k].gameObject.SetActive(false);
                holes[i, k].gameObject.SetActive(true);
            }
            else Effects.I.Debris(at, i == 0 ? Violet * 2f : Iron * 2f, 8, 1.2f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.75f);
            Juice.I.Shake(0.5f);
        }

        protected override IEnumerator Round()
        {
            if (!Halved)
            {
                int first = Random.Range(0, 2);
                Broadside(first);
                yield return Wait(1.55f);
                ShellRow last = Broadside(1 - first);
                yield return Until(last);
            }
            else
            {
                // Both at once now, one row where you are and one beside it; then again, across the first.
                float beside = Vector2.Dot(G.Player.Position, new Vector2(-Mathf.Sin(Way(0)), Mathf.Cos(Way(0)))) > 0f ? -0.8f : 0.8f;
                Broadside(0, 0f, 1.25f);
                ShellRow row = Broadside(1, -beside, 1.25f);
                yield return Wait(1.7f);
                row = Broadside(Random.Range(0, 2), 0f, 1.1f);
                yield return Until(row);
            }
            open.Show(Halved ? 4.6f : 5f);
            yield return Wait(0.5f);
            for (float t = 0f; t < (Halved ? 3.7f : 4.1f);)
            {
                // The small guns of both ships, at whatever is in front of them.
                int i = Random.Range(0, 2), k = Random.Range(0, 3);
                for (int n = 0; n < (Halved ? 3 : 2); n++)
                {
                    Vector3 at = ship[i].TransformPoint(new Vector3(S(i) * (2.4f + 2f * k), 0.4f, -1.8f));
                    if (PlayerReady) G.Shots.FireEnemy(at, G.Player.Angle + (n - 0.5f) * 0.3f, 14.5f, 1.1f);
                    Vfx.I.Wake(at, i == 0 ? Rim : new Color(0.45f, 0.75f, 1f), 1.8f);
                    yield return Wait(0.16f);
                }
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.6f);
                yield return Wait(0.6f);
                t += Halved ? 1.08f : 0.92f;
            }
            yield return Wait(0.3f);
        }

        protected override void OnLit(Part p, bool lit)
        {
            AudioHub.I.Play(lit ? Sfx.PowerUp : Sfx.Hit, 0.6f, 0.42f);
            if (lit) Juice.I.Shake(0.2f);
        }

        protected override void OnHalved()
        {
            // Their backs break a little further, and the whole wreck begins to turn.
            for (int i = 0; i < 2; i++) { shudder[i] = 1.6f; Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * 1.6f, 0.6f, -1.6f)), 2.6f, Magazine); }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Shake(0.9f);
            SpinSpeed = 0.13f;
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (State == St.Intro || (State == St.Fight && !Halved)) SpinSpeed = 0f;
            if (State != St.Dying) CoreOpen = open.Open(Core);
            gape = Mathf.MoveTowards(gape, CoreOpen || State == St.Dying ? 1f : 0f, dt * 2.6f);
            for (int k = 0; k < 4; k++) { float a = k * 90f + 40f; jaw[k].localRotation = Forge.Turn(a + 14f * gape); jaw[k].localPosition = Yard.At(a * Mathf.Deg2Rad, 1.55f * Tunnel.EaseOut(gape), 0.25f * gape); }
            burn -= dt;
            bool now = burn <= 0f && CurrentZ < 60f;
            if (now) burn = 0.05f;
            for (int i = 0; i < 2; i++)
            {
                shudder[i] = Mathf.MoveTowards(shudder[i], 0f, dt * 2.2f);
                recoil[i] = Mathf.MoveTowards(recoil[i], 0f, dt * 2f);
                float s = S(i), sway = Mathf.Sin(FightTime * 0.8f + i * 2f), bent = Halved ? 5f : 0f;
                if (State != St.Dying)
                {
                    ship[i].localRotation = Quaternion.Euler(-9f + 2f * sway, s * -7f, Angles[i] + s * bent + 1.3f * sway + shudder[i] * 2.4f * Mathf.Sin(FightTime * 46f));
                    ship[i].localPosition = new Vector3(s * (-0.25f * Mathf.Max(0f, recoil[i]) * -1f), 0f, i == 0 ? 0.9f : -0.5f);
                }
                for (int k = 0; k < 3; k++)
                {
                    // Every gun points across at the enemy; they lift as they lay.
                    guns[i, k].localRotation = Quaternion.Euler(0f, i == 0 ? 180f : 0f, 0f) * Quaternion.Euler(0f, 0f, -6f - 8f * Mathf.Max(0f, -recoil[i]) + 2f * Mathf.Sin(FightTime + k));
                    if (now && holes[i, k].gameObject.activeSelf && Random.value < 0.5f) Vfx.I.Burn(holes[i, k].position + Vector3.back * 0.4f, 3f, Random.Range(0.1f, 0.8f));
                }
            }
            if (now && Random.value < 0.6f) Vfx.I.Burn(CentrePos + (Vector3)(Random.insideUnitCircle * 1.9f) + Vector3.back * 2.4f, 2.6f, Random.Range(0.1f, 0.8f));
        }

        protected override IEnumerator Die()
        {
            SpinSpeed = 0.05f;
            // The fire runs along both hulls and back to the magazine.
            AudioHub.I.Play(Sfx.Warning, 1f, 0.4f);
            for (int n = 0; n < 9; n++)
            {
                for (int i = 0; i < 2; i++) Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * (8.6f - n), 0.2f, -1.6f)), 1.2f + 0.12f * n, i == 0 ? Rim : Magazine);
                AudioHub.I.Play(Sfx.Boom, 0.6f, 0.6f + 0.06f * n);
                Juice.I.Shake(0.2f);
                yield return Wait(0.13f);
            }
            Lifeboats.Create(G, CentrePos);
            Vfx.I.Fireball(CentrePos + Vector3.back * 2f, 6f, Magazine);
            Vfx.I.Warp(CentrePos, Magazine, 8f);
            Effects.I.Burst(CentrePos, Magazine, 4f, 30, false);
            magazine.gameObject.SetActive(false);
            foreach (string part in new[] { "Crushed Crystal Plate", "Crushed Iron Plate", "Hot Edges" }) { Transform t = Hull.Find(part); if (t != null) { Breakup.I.Wreck(t, CentrePos, Vector3.back * 5f, 1.9f, 2f, 0.5f, 18); t.gameObject.SetActive(false); } }
            foreach (Transform j in jaw) { Breakup.I.Wreck(j, CentrePos, Vector3.back * 4f, 1.8f, 1.8f, 0.4f, 6); j.gameObject.SetActive(false); }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.45f);
            Juice.I.Flash(new Color(1f, 0.85f, 0.6f), 0.6f);
            Juice.I.Shake(1f);
            Juice.I.HitStop(0.1f);
            // And they come apart: forty years, and each goes its own way in the end.
            float next = 0f;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime, e = Mathf.Min(1f, t * 0.8f);
                for (int i = 0; i < 2; i++)
                {
                    float s = S(i);
                    ship[i].localPosition += new Vector3(s * 2.3f, i == 0 ? 0.9f : -0.8f, 2f) * (dt * e);
                    ship[i].Rotate(new Vector3(5f, 3f * s, -s * 11f) * (dt * e), Space.World);
                }
                next -= dt;
                if (next <= 0f)
                {
                    next = 0.17f;
                    int i = Random.Range(0, 2);
                    Vfx.I.Fireball(ship[i].TransformPoint(new Vector3(S(i) * Random.Range(0f, 8.5f), Random.Range(-0.8f, 1.6f), -1.5f)), Random.Range(0.9f, 1.9f), Magazine);
                    AudioHub.I.Play(Sfx.Boom, 0.45f, Random.Range(0.5f, 0.9f));
                }
                yield return null;
            }
        }
    }

    /// <summary>A line of heavy shells from one ship's side to the other's, level with the ring as it crosses: lit first along the
    /// line it will take, then solid from end to end. It goes on and strikes the other ship.</summary>
    public sealed class ShellRow : Standing
    {
        const float Half = 0.155f, Pace = 4.7f, Edge = 1.35f, Apart = 0.56f, Fly = 0.24f;
        const int Count = 4;
        readonly Transform[] shells = new Transform[Count];
        Transform line;
        Func<Vector3> gun, target;
        Action hit, fired;
        Vector2 d, n;
        float off;
        bool shot, landed;

        public static ShellRow Create(Transform parent, int side, float way, float off, float warn, Func<Vector3> gun, Func<Vector3> target, Action hit, Action fired)
        {
            ShellRow r = New<ShellRow>(parent, "Shell Row", warn, (Edge * 2f + Apart * (Count - 1)) / Pace, true);
            r.d = new Vector2(Mathf.Cos(way), Mathf.Sin(way)); r.n = new Vector2(-r.d.y, r.d.x); r.off = off;
            r.gun = gun; r.target = target; r.hit = hit; r.fired = fired;
            for (int i = 0; i < Count; i++) { r.shells[i] = Broadsides.Shell(r.transform, side); r.shells[i].localScale = Vector3.one * (Tunnel.RingRadius * 1.08f); r.shells[i].gameObject.SetActive(false); }
            r.line = Smith.Node(r.transform, "Line of Fire");
            r.line.localRotation = Forge.Turn(way * Mathf.Rad2Deg);
            // Dashes down both sides of the lane it will take, pointed the way it will come.
            Act01A.Weld(r.line, "row-dashes", Look.Glow(Look.Danger, 1.9f), s =>
            {
                for (int e = -1; e <= 1; e += 2) for (int k = 0; k < 9; k++) { float x = (k - 4) * 2.3f; s.Beam(new Vector3(x - 0.5f, e * Half * 8f, 0f), new Vector3(x + 0.5f, e * Half * 8f, 0f), 0.13f).Beam(new Vector3(x + 0.5f, e * Half * 8f, 0f), new Vector3(x + 0.1f, e * (Half * 8f - 0.32f), 0f), 0.11f); }
            });
            r.line.localPosition = (Vector3)(r.n * (off * Tunnel.RingRadius));
            return r;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float x = Vector2.Dot(p, d), y = Vector2.Dot(p, n), front = -Edge + Pace * (at - WarnTime);
            return x < front + 0.3f + hull && x > front - Apart * (Count - 1) - 0.25f - hull && Mathf.Abs(y - off) < Half + hull;
        }

        protected override void Draw(float dt)
        {
            line.gameObject.SetActive(Age < WarnTime - 0.05f && Blink);
            if (!shot && Age > WarnTime - Fly) { shot = true; fired?.Invoke(); AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1f); Juice.I.Shake(0.3f); }
            Vector3 from = (Vector3)((d * -Edge + n * off) * Tunnel.RingRadius), to = (Vector3)((d * Edge + n * off) * Tunnel.RingRadius);
            float across = Edge * 2f / Pace;
            for (int i = 0; i < Count; i++)
            {
                float t = Age - WarnTime - i * Apart / Pace;
                bool on = t > -Fly && t < across + Fly;
                if (shells[i].gameObject.activeSelf != on) shells[i].gameObject.SetActive(on);
                if (!on) { if (t >= across + Fly && !landed) { landed = true; hit?.Invoke(); } continue; }
                Vector3 a = gun(), b = target(), was = shells[i].position;
                Vector3 p = t < 0f ? Vector3.Lerp(a, from, 1f + t / Fly) : t < across ? Vector3.Lerp(from, to, t / across) : Vector3.Lerp(to, b, (t - across) / Fly);
                Vector3 v = t < 0f ? from - a : t < across ? to - from : b - to;
                shells[i].position = p;
                shells[i].rotation = Quaternion.LookRotation(-v);
                _ = was;
            }
        }

        protected override void OnStrike() => AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
        protected override void OnDestroy() { }
    }

    /// <summary>The end of the war: the lifeboats of both fleets, red and blue two by two, pulling clear of it together. They come
    /// past you and are gone; nothing shoots at them.</summary>
    public sealed class Lifeboats : StageScene
    {
        sealed class Boat { public Transform T; public Vector3 From, To; public float Late; }
        readonly List<Boat> boats = new List<Boat>();

        public static void Create(Game g, Vector3 at)
        {
            var l = Begin<Lifeboats>(g, "Lifeboats");
            for (int i = 0; i < 12; i++)
            {
                int pair = i / 2, side = i % 2;
                float a = (pair < 3 ? 0.55f + pair * 0.5f : Mathf.PI + 0.55f + (pair - 3) * 0.5f) + 0.18f, late = pair * 0.38f;
                Transform t = Smith.Node(l.transform, side == 0 ? "Hask Lifeboat" : "Concord Lifeboat");
                Sculpt hull = new Sculpt(), trim = new Sculpt(), lit = new Sculpt(), flame = new Sculpt();
                Vector3[] F(float z, float w, float h) => new[] { new Vector3(w, -h * 0.4f, z), new Vector3(w * 0.7f, h, z), new Vector3(-w * 0.7f, h, z), new Vector3(-w, -h * 0.4f, z), new Vector3(-w * 0.5f, -h, z), new Vector3(w * 0.5f, -h, z) };
                Forms.Loft(hull, new[] { F(-1.5f, 0.5f, 0.42f), F(-1f, 0.7f, 0.55f), F(0.7f, 0.66f, 0.52f), F(1.6f, 0.2f, 0.18f) });
                for (int e = -1; e <= 1; e += 2) { trim.Box(new Vector3(e * 0.78f, 0f, -0.6f), new Vector3(0.24f, 0.36f, 1.5f)); for (int k = 0; k < 3; k++) lit.Box(new Vector3(e * 0.6f, 0.26f, -0.6f + 0.5f * k), new Vector3(0.16f, 0.14f, 0.24f)); }
                trim.Box(new Vector3(0f, 0.6f, -0.3f), new Vector3(0.5f, 0.12f, 1.2f));
                flame.Tube(new[] { new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, -2.1f), new Vector3(0f, 0f, -4.6f) }, new[] { 0.26f, 0.22f, 0f }, 6);
                Forms.Put(t, "Boat", hull, Yard.Plate(side == 0 ? Yard.RedPaint * 1.25f : Yard.BluePaint * 1.25f, 1.3f));
                Forms.Put(t, "Pods", trim, Yard.Plate(new Color(0.34f, 0.33f, 0.34f), 1f));
                Forms.Put(t, "Windows", lit, Look.Glow(new Color(1f, 0.88f, 0.6f), 1.7f));
                Forms.Put(t, "Drive", flame, Look.Glow(new Color(0.5f, 0.8f, 1f), 1.7f));
                t.gameObject.SetActive(false);
                l.boats.Add(new Boat { T = t, Late = late + side * 0.07f, From = at + Yard.At(a, 2.5f), To = Yard.At(a + (side == 0 ? 0.09f : -0.09f), 15f, -12f) });
            }
            l.Step(0f);
        }

        protected override void Step(float dt)
        {
            bool any = false;
            foreach (Boat b in boats)
            {
                float t = (Age - b.Late) / 3.4f;
                bool on = t > 0f && t < 1f;
                if (t < 1f) any = true;
                if (b.T.gameObject.activeSelf != on) b.T.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 mid = new Vector3(b.To.x * 0.8f, b.To.y * 0.8f, b.From.z * 0.75f);
                Vector3 P(float u) => Vector3.Lerp(Vector3.Lerp(b.From, mid, u), Vector3.Lerp(mid, b.To, u), u);
                float e = t * t * 0.55f + t * 0.45f;
                b.T.position = P(e);
                b.T.rotation = Quaternion.LookRotation(P(e + 0.02f) - P(e), Vector3.up);
                b.T.localScale = Vector3.one * Mathf.Clamp01(t * 6f);
            }
            if (!any) Destroy(gameObject);
        }

        protected override void OnDestroy() => Wrecks.Release(gameObject);
    }
}
