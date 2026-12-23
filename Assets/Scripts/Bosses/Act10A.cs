using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace StarGyre
{
    // The bosses of stages 91, 92, 94 and 95, the first half of act 10 (RSG-T142, RSG-T171), built on the kit. Each does something to
    // time: holds it, repeats it, runs it backwards, or winds it in and out.

    /// <summary>
    /// Stage 91: a giant insectoid held in stopped time, black armour half sunk in hardened amber, six wings each stopped at a
    /// different moment, two scythe arms and a caged bead of dark time in its chest. It blows bubbles of slow time; what goes
    /// into one hangs there, your shots and its stings alike, until it bursts and they all go on at once: yours into the bead,
    /// its own across the ring underneath. Halved, the amber breaks off it, it blows two, and it comes down on you.
    /// </summary>
    public sealed class Preserved : KitBoss
    {
        static readonly Color Amber = new Color(1f, 0.52f, 0.1f), Shell = new Color(0.17f, 0.12f, 0.13f), Plate = new Color(0.3f, 0.17f, 0.11f), Claw = new Color(0.4f, 0.31f, 0.24f), Bead = new Color(0.55f, 0.12f, 1f), Sting = new Color(1f, 0.16f, 0.1f);
        // Where each wing was when time stopped for it: how far it had beaten, up or down.
        static readonly float[] Caught = { 0.9f, -0.5f, 0.2f, -0.8f, 0.55f, -0.15f };
        readonly Transform[] wings = new Transform[6], scythes = new Transform[2], jaws = new Transform[2], cage = new Transform[2];
        readonly float[] beat = new float[6];
        readonly List<SlowBubble> bubbles = new List<SlowBubble>();
        readonly List<MeshRenderer> seams = new List<MeshRenderer>();
        Transform tail, head, crust, backlight;
        Bubbled bead;
        float together, sync, curl, reach, spread;

        /// <summary>The bead opens only when a bubble bursts; until then the place to be is under one that still has room.</summary>
        sealed class Bubbled : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left > 0f) return Game.I.Player.Angle;
                foreach (SlowBubble b in ((Preserved)boss).bubbles) if (b != null && !b.Dead && b.Filling) return b.Angle;
                return float.NaN;
            }
        }

        protected override Surface Made => Surface.Hide;
        protected override float Uptime => 0.52f;

        Transform Joint(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        void Seam(Transform on, Sculpt s) => seams.Add(Forms.Put(on, "Seam", s, Look.Glow(Amber, 1.3f)).GetComponent<MeshRenderer>());

        protected override void Build()
        {
            Material shell = Skins.Of(Surface.Hide, Shell * 0.8f, 1.8f, 0.05f), plate = Skins.Of(Surface.Hide, Plate * 0.85f, 1.5f, 0.05f), claw = Look.Lit(Claw, 0.06f);
            backlight = Around.Backlight(Hull, new Color(1f, 0.5f, 0.12f), 0.32f, R * 3.1f);

            // The abdomen: plates lapped one over the next, each with hooks at its sides, heat in the joints, and the sting.
            tail = Joint(Hull, "Tail", new Vector3(0f, -R * 0.2f, 0.3f));
            Sculpt under = new Sculpt(), lap = new Sculpt(), hooks = new Sculpt(), heat = new Sculpt();
            float[] fat = { 0.17f, 0.24f, 0.265f, 0.25f, 0.215f, 0.165f, 0.11f };
            for (int i = 0; i < fat.Length; i++)
            {
                float y = -R * (0.06f + 0.125f * i), w = R * fat[i];
                under.Lump(new Vector3(0f, y, 0.1f), new Vector3(w * 0.88f, R * 0.09f, w * 0.7f), Quaternion.identity, 0.04f, 10, 5);
                lap.Lump(new Vector3(0f, y + R * 0.012f, -w * 0.28f), new Vector3(w, R * 0.078f, w * 0.62f), Quaternion.Euler(-16f, 0f, 0f), 0.05f, 11, 5);
                heat.Box(new Vector3(0f, y - R * 0.068f, -w * 0.62f), new Vector3(w * 1.05f, 0.08f, 0.16f));
                for (int s = -1; s <= 1; s += 2)
                    hooks.Tube(new[] { new Vector3(s * w * 0.86f, y, -w * 0.2f), new Vector3(s * w * 1.2f, y - R * 0.02f, -w * 0.35f), new Vector3(s * w * 1.32f, y - R * 0.1f, -w * 0.5f) }, new[] { 0.2f, 0.13f, 0f }, 5);
            }
            Forms.Put(tail, "Under", under, shell);
            Forms.Put(tail, "Laps", lap, plate);
            Forms.Put(tail, "Hooks", hooks, claw);
            Seam(tail, heat);
            Forms.Put(tail, "Sting", new Sculpt().Tube(new[] { new Vector3(0f, -R * 0.84f, -0.3f), new Vector3(0f, -R * 0.98f, -0.5f), new Vector3(0f, -R * 1.12f, -1.1f), new Vector3(0f, -R * 1.18f, -2f) }, new[] { R * 0.07f, R * 0.05f, R * 0.028f, 0f }, 7), Skins.Of(Surface.Molten, new Color(0.5f, 0.07f, 0.03f), 1.2f, 0.8f, new Color(1f, 0.25f, 0.08f) * 1.6f));

            // The thorax: a hunched mass of armour, spined along the shoulders, hollow where the bead hangs.
            Sculpt mass = new Sculpt(), armour = new Sculpt(), spines = new Sculpt(), glow = new Sculpt();
            mass.Lump(new Vector3(0f, R * 0.02f, 0.5f), new Vector3(R * 0.27f, R * 0.31f, R * 0.2f), Quaternion.identity, 0.05f, 11, 7);
            mass.Tube(new[] { new Vector3(0f, R * 0.2f, 0f), new Vector3(0f, R * 0.36f, -0.3f) }, new[] { R * 0.12f, R * 0.09f }, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                armour.Lump(new Vector3(s * R * 0.2f, R * 0.17f, -0.35f), new Vector3(R * 0.16f, R * 0.13f, R * 0.17f), Quaternion.Euler(0f, 0f, s * -28f), 0.06f, 9, 6);
                armour.Lump(new Vector3(s * R * 0.2f, -R * 0.08f, -0.2f), new Vector3(R * 0.1f, R * 0.15f, R * 0.15f), Quaternion.Euler(0f, 0f, s * 12f), 0.06f, 8, 5);
                for (int k = 0; k < 4; k++)
                {
                    float a = (25f + 24f * k) * Mathf.Deg2Rad;
                    Vector3 root = new Vector3(s * Mathf.Cos(a) * R * 0.28f, R * 0.12f + Mathf.Sin(a) * R * 0.14f, -0.3f);
                    spines.Tube(new[] { root, root + new Vector3(s * Mathf.Cos(a), Mathf.Sin(a), -0.25f) * R * (0.1f + 0.03f * (k % 2)) , root + new Vector3(s * Mathf.Cos(a - 0.25f), Mathf.Sin(a - 0.25f), 0.1f) * R * (0.19f + 0.05f * (k % 2)) }, new[] { 0.2f, 0.11f, 0f }, 5);
                }
                glow.Box(new Vector3(s * R * 0.245f, R * 0.04f, -R * 0.16f), new Vector3(0.09f, R * 0.13f, 0.12f), Quaternion.Euler(0f, 0f, s * 14f));
                // Four walking legs, folded and hooked.
                for (int i = 0; i < 2; i++)
                {
                    float d = -0.35f - 0.62f * i;
                    Vector3 hip = new Vector3(s * R * 0.2f, -R * (0.06f + 0.08f * i), -0.4f), knee = new Vector3(s * Mathf.Cos(d) * R * 0.58f, Mathf.Sin(d) * R * 0.5f + R * 0.1f, -1.3f), shin = knee + new Vector3(s * R * 0.12f, -R * 0.3f, -0.5f);
                    mass.Tube(new[] { hip, knee, shin, shin + new Vector3(-s * R * 0.05f, -R * 0.16f, -0.5f) }, new[] { 0.3f, 0.21f, 0.13f, 0f }, 6);
                    spines.Tube(new[] { knee, knee + new Vector3(s * 0.55f, 0.75f, -0.1f) }, new[] { 0.17f, 0f }, 4);
                }
            }
            Forms.Put(Hull, "Mass", mass, shell);
            Forms.Put(Hull, "Armour", armour, plate);
            Forms.Put(Hull, "Spines", spines, claw);
            Seam(Hull, glow);
            // Ribs shut over the bead; they swing wide when a bubble has cracked it.
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                cage[i] = Joint(Hull, "Cage", new Vector3(s * R * 0.2f, 0f, -0.6f));
                var ribs = new Sculpt();
                for (int k = 0; k < 5; k++)
                {
                    float y = R * (0.15f - 0.075f * k), z = -R * 0.3f - 1.1f + 0.14f * Mathf.Abs(k - 2);
                    ribs.Tube(new[] { new Vector3(0f, y, 0f), new Vector3(s * R * 0.03f, y - 0.05f, z * 0.6f), new Vector3(-s * R * 0.07f, y - 0.12f, z), new Vector3(-s * R * 0.185f, y - 0.2f, z - 0.35f) }, new[] { 0.24f, 0.19f, 0.13f, 0f }, 5);
                }
                Forms.Put(cage[i], "Ribs", ribs, claw);
            }

            BuildHead(shell, plate, claw);
            for (int i = 0; i < 2; i++) scythes[i] = Scythe(i * 2 - 1, plate, claw);
            for (int i = 0; i < 6; i++) wings[i] = Wing(i, claw);
            // What still holds it: hard amber in broken lumps over one shoulder, the tail and the wing roots.
            crust = Joint(Hull, "Crust", Vector3.zero);
            var stone = new Sculpt();
            for (int i = 0; i < 19; i++)
            {
                float h = Forms.Hash(i, 3), a = i * 2.39996f;
                Vector3 at = i < 9 ? new Vector3(R * (0.2f + 0.16f * h), R * (0.12f + 0.2f * Forms.Hash(i, 4)), -0.6f - h) : i < 14 ? new Vector3(-R * (0.1f + 0.2f * h), -R * (0.3f + 0.13f * (i - 9)), -0.8f) : new Vector3((i % 2 * 2 - 1) * R * 0.3f, R * (0.05f - 0.04f * (i - 14)), 0f);
                stone.Lump(at, new Vector3(R * (0.05f + 0.05f * h), R * (0.09f + 0.06f * Forms.Hash(i, 5)), R * 0.06f), Quaternion.Euler(a * 40f, a * 70f, a * 57f), 0.24f, 5, 3);
            }
            Forms.Put(crust, "Amber", stone, Skins.Of(Surface.Ice, Amber * 0.5f, 1.6f, 0.45f, Amber * 0.8f));

            Heart("Bead", 100, Bead, R * 0.15f, -R * 0.3f - 0.3f);
            Guard(bead = new Bubbled(), Core);
            PoseWings();
        }

        void BuildHead(Material shell, Material plate, Material claw)
        {
            head = Joint(Hull, "Head", new Vector3(0f, R * 0.44f, -0.7f));
            Sculpt skull = new Sculpt(), brow = new Sculpt(), eyes = new Sculpt(), horns = new Sculpt();
            // A wedge, wide at the eyes and narrow at the mouth, tipped down to look at you.
            skull.Lump(new Vector3(0f, 0f, 0.1f), new Vector3(R * 0.17f, R * 0.13f, R * 0.13f), Quaternion.identity, 0.05f, 9, 6);
            skull.Lump(new Vector3(0f, -R * 0.12f, -0.55f), new Vector3(R * 0.085f, R * 0.12f, R * 0.09f), Quaternion.Euler(-18f, 0f, 0f), 0.05f, 8, 5);
            brow.Lump(new Vector3(0f, R * 0.07f, -0.55f), new Vector3(R * 0.12f, R * 0.045f, R * 0.09f), Quaternion.Euler(24f, 0f, 0f), 0.05f, 8, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                eyes.Lump(new Vector3(s * R * 0.145f, -R * 0.005f, -0.5f), new Vector3(R * 0.062f, R * 0.105f, R * 0.075f), Quaternion.Euler(0f, 0f, s * -24f), 0.02f, 9, 6);
                brow.Lump(new Vector3(s * R * 0.12f, R * 0.09f, -0.6f), new Vector3(R * 0.1f, R * 0.035f, R * 0.08f), Quaternion.Euler(20f, 0f, s * 26f), 0.05f, 7, 4);
                horns.Tube(new[] { new Vector3(s * R * 0.06f, R * 0.1f, -0.5f), new Vector3(s * R * 0.15f, R * 0.27f, -0.8f), new Vector3(s * R * 0.33f, R * 0.4f, -0.6f), new Vector3(s * R * 0.56f, R * 0.41f, 0f) }, new[] { 0.16f, 0.1f, 0.06f, 0f }, 5);
                horns.Tube(new[] { new Vector3(s * R * 0.13f, R * 0.09f, -0.2f), new Vector3(s * R * 0.21f, R * 0.17f, 0f), new Vector3(s * R * 0.23f, R * 0.29f, 0.2f) }, new[] { 0.24f, 0.15f, 0f }, 5);
                int j = (s + 1) / 2;
                jaws[j] = Joint(head, "Jaw", new Vector3(s * R * 0.055f, -R * 0.18f, -0.9f));
                var jaw = new Sculpt().Tube(new[] { Vector3.zero, new Vector3(s * R * 0.08f, -R * 0.07f, -0.35f), new Vector3(s * R * 0.055f, -R * 0.17f, -0.7f), new Vector3(-s * R * 0.03f, -R * 0.22f, -0.9f) }, new[] { 0.2f, 0.19f, 0.12f, 0f }, 6);
                for (int k = 0; k < 3; k++) jaw.Tube(new[] { new Vector3(s * R * (0.075f - 0.01f * k), -R * (0.07f + 0.04f * k), -0.4f - 0.12f * k), new Vector3(s * R * 0.015f, -R * (0.085f + 0.04f * k), -0.5f - 0.12f * k) }, new[] { 0.09f, 0f }, 4);
                Forms.Put(jaws[j], "Mandible", jaw, claw);
            }
            Forms.Put(head, "Skull", skull, shell);
            Forms.Put(head, "Brow", brow, plate);
            Forms.Put(head, "Horns", horns, claw);
            seams.Add(Forms.Put(head, "Eyes", eyes, Skins.Of(Surface.Hide, new Color(0.3f, 0.05f, 0.015f), 0.5f, 0.55f, new Color(1f, 0.3f, 0.06f))).GetComponent<MeshRenderer>());
        }

        /// <summary>A forearm like a mantis's: up and out to the elbow, then a long toothed blade hanging from it.</summary>
        Transform Scythe(int s, Material plate, Material claw)
        {
            Transform t = Joint(Hull, "Scythe", new Vector3(s * R * 0.24f, R * 0.14f, -0.7f));
            Vector3 elbow = new Vector3(s * R * 0.4f, R * 0.3f, -0.8f), wrist = new Vector3(s * R * 0.56f, R * 0.05f, -1.4f), tip = new Vector3(s * R * 0.36f, -R * 0.55f, -2.2f);
            Forms.Put(t, "Arm", new Sculpt().Tube(new[] { Vector3.zero, elbow * 0.55f + new Vector3(0f, R * 0.02f, 0f), elbow }, new[] { 0.34f, 0.5f, 0.3f }, 7).Lump(elbow, Vector3.one * 0.44f, Quaternion.identity, 0.1f, 7, 4), plate);
            var blade = new Sculpt();
            var p = new Vector3[7]; var r = new float[7];
            for (int k = 0; k < 7; k++)
            {
                float u = k / 6f;
                p[k] = Vector3.Lerp(Vector3.Lerp(elbow, wrist, Mathf.Min(1f, u * 2.2f)), tip, Mathf.Clamp01((u - 0.25f) / 0.75f));
                r[k] = 0.32f * Mathf.Sin(Mathf.Min(1f, u * 2f + 0.35f) * 1.57f) * (1f - u * u);
            }
            blade.Tube(p, r, 6);
            for (int k = 1; k < 6; k++) blade.Tube(new[] { p[k], p[k] + new Vector3(-s * 0.85f, -0.35f, -0.1f) * (1.05f - 0.13f * k) }, new[] { 0.13f, 0f }, 4);
            Forms.Put(t, "Blade", blade, claw);
            return t;
        }

        /// <summary>A wing along +x: a net of veins with glassy panes between them, and some of the panes gone.</summary>
        Transform Wing(int i, Material claw)
        {
            int s = i < 3 ? 1 : -1, k = i % 3;
            Transform t = Joint(Hull, "Wing", new Vector3(R * 0.13f * s, R * (0.13f - 0.08f * k), 0.5f + 0.35f * k));
            float len = R * (1.18f - 0.17f * k);
            const int n = 9;
            Vector3 On(int c, int row)
            {
                float u = c / (float)n, top = 0.1f * Mathf.Sin(Mathf.Min(1f, u * 1.15f) * 2.4f) + 0.015f, low = -0.2f * Mathf.Sin(Mathf.Pow(u, 1.25f) * 2.75f) - 0.015f;
                return new Vector3(len * u, len * Mathf.Lerp(top, low, row / 3f), 0.12f * Mathf.Sin(row * 2f + c));
            }
            Sculpt panes = new Sculpt(), veins = new Sculpt();
            for (int c = 0; c < n; c++)
                for (int row = 0; row < 3; row++)
                {
                    if (c > 2 && row > 0 && Forms.Hash(i * 13 + c, row) < 0.16f) { veins.Beam(On(c, row), On(c + 1, row + 1), 0.04f); continue; }
                    panes.Sheet(On(c, row), On(c + 1, row), On(c + 1, row + 1), On(c, row + 1));
                    veins.Beam(On(c + 1, row) + Vector3.back * 0.07f, On(c + 1, row + 1) + Vector3.back * 0.07f, 0.05f);
                }
            for (int row = 1; row < 4; row++) for (int c = 0; c < n; c++) veins.Beam(On(c, row) + Vector3.back * 0.07f, On(c + 1, row) + Vector3.back * 0.07f, 0.055f);
            Forms.Put(t, "Panes", panes, Skins.Of(Surface.Ice, new Color(0.42f, 0.2f, 0.06f), 1.3f, 0.35f, Amber * 0.5f));        // the first child: OnHalved finds it here
            Forms.Put(t, "Spar", new Sculpt().Tube(new[] { Vector3.zero, On(3, 0), On(6, 0), On(n, 0) }, new[] { 0.24f, 0.17f, 0.1f, 0f }, 6), claw);
            Seam(t, veins);
            return t;
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            bubbles.RemoveAll(b => b == null || b.Dead);
            int n = Halved ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                float at = G.Player.Angle + (i == 0 ? 0.35f * way : -1.9f * way);
                spread = 1f;
                bubbles.Add(Put(SlowBubble.Blow(this, at, i == 0 ? 4.2f : 6.4f, () => head.position + new Vector3(0f, -1f, -1.5f), Burst)));
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.5f);
                yield return Wait(0.35f);
            }
            // It stings its own bubbles: those hang there too.
            for (float t = 0f, next = 0.5f; bubbles.Exists(b => b != null && !b.Dead); t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + (Halved ? 0.75f : 1f);
                    curl = 1f;
                    if (PlayerReady) G.Shots.FireEnemy(tail.position + new Vector3(0f, -R * 0.5f, -1.5f), G.Player.Angle + Random.Range(-0.25f, 0.25f), 13f, 1.1f);
                }
                yield return null;
            }
            yield return Wait(1.5f);
            if (Halved)
            {
                // All its wings agree for once, the scythes open, and it comes down.
                sync = 1f;
                yield return Charge(G.Player.Angle, 1f, 1.25f, 1.1f);
                sync = 0f;
            }
            else
            {
                float gap = G.Player.Angle + 1.2f * way;
                Wave(Sting, 0.95f, 1f, 0.5f, gap, gap + Mathf.PI);
                yield return Wait(2.2f);
            }
        }

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        /// <summary>A bubble has let go: your shots land on the bead all at once, and it is cracked open for a moment after.</summary>
        void Burst(float full)
        {
            if (full > 0.05f) Strike(Core, 0.08f * full);
            if (full > 0.4f) bead.Left = 1.7f;
        }

        /// <summary>The amber breaks off it, and what was dull in the joints burns red.</summary>
        protected override void OnHalved()
        {
            Breakup.I.Wreck(crust, CentrePos, Vector3.zero, 1.2f, 1.7f, 0f, 34, 0f);
            foreach (MeshRenderer m in seams) if (m.name != "Eyes") m.sharedMaterial = Look.Glow(new Color(1f, 0.2f, 0.05f), 1.6f);
            foreach (Transform w in wings) w.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Skins.Of(Surface.Ice, new Color(0.45f, 0.1f, 0.05f), 1.3f, 0.45f, new Color(1f, 0.25f, 0.05f) * 0.6f);
            AudioHub.I.Play(Sfx.BigBoom, 0.6f, 1.3f);
        }

        protected override void Pose(float dt)
        {
            if (State != St.Dying) CoreOpen = bead.Open(Core);
            Around.Fade(backlight, CurrentZ - Z);
            together = Mathf.MoveTowards(together, sync, dt * 1.6f);
            curl = Mathf.MoveTowards(curl, 0f, dt * 1.6f);
            spread = Mathf.MoveTowards(spread, 0f, dt * 0.9f);
            reach = Mathf.MoveTowards(reach, State == St.Dying ? 0.6f : Mathf.Max(sync, CoreOpen ? 0.55f : 0f), dt * 2.2f);
            tail.localRotation = Quaternion.Euler(-38f * curl, 0f, 5f * Mathf.Sin(Time.time * 0.8f));
            head.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(Time.time * 0.55f));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, e = Tunnel.EaseInOut(reach);
                scythes[i].localRotation = Quaternion.Euler(-14f * e, 0f, s * (32f * e + 3f * Mathf.Sin(Time.time * 0.9f + i)));
                jaws[i].localRotation = Quaternion.Euler(0f, 0f, s * (26f * Mathf.Max(spread, e) + 3f * Mathf.Sin(Time.time * 3f)));
                cage[i].localRotation = Quaternion.Euler(0f, s * -62f * Mathf.Clamp01((CoreOpen || State == St.Dying ? 1f : 0f) * reach * 2f), 0f);
            }
            PoseWings();
        }

        void PoseWings()
        {
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? 1 : -1, k = i % 3;
                // Stopped, each somewhere else in the beat, but for a twitch now and then; or all beating together.
                float tick = Mathf.Repeat(Time.time * 0.31f + i * 0.37f, 1f) < 0.07f ? 0.35f * Mathf.Sin(Time.time * 70f) : 0f;
                beat[i] = Mathf.Lerp(Caught[i] + tick, Mathf.Sin(Time.time * 34f), together);
                float up = 40f - 34f * k + 15f * beat[i];
                wings[i].localRotation = Quaternion.Euler(0f, 0f, s > 0 ? up : 180f - up) * Quaternion.Euler(s * 48f * beat[i], 0f, 0f);
            }
        }

        /// <summary>Its wings catch up with each other, one after the next, and it tears itself free and makes for the end of the lane;
        /// but every wound it was spared while time stood still comes due at once, and it goes to pieces on the way.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            for (int i = 0; i < 6; i++)
            {
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f + 0.08f * i);
                Vector3 at = wings[i].position + wings[i].right * R * 0.6f;
                Effects.I.Debris(at, Amber, 5, 0.9f);
                Effects.I.Sparkle(at, Amber, 8, 1.3f);
                together = (i + 1) / 6f;
                sync = together;
                yield return Wait(0.24f);
            }
            sync = 1f;
            Core.T.gameObject.SetActive(false);
            Vfx.I.Fireball(CentrePos, 1.6f, Bead);
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.6f);
            Juice.I.Shake(0.4f);
            float from = Spin, next = 0.35f;
            int torn = 0;
            Transform[] shed = { wings[4], wings[1], scythes[0], wings[5], wings[2], scythes[1] };
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                // Up and round to one side, then away down the lane.
                float e = t / 2.3f;
                BodyAngle = 0.5f + 1.5f * e;
                BodyOut = 0.75f * Mathf.Sin(Mathf.Min(1f, e * 1.5f) * Mathf.PI * 0.5f);
                CurrentZ = Z - 3f * Mathf.Sin(Mathf.Min(1f, e * 2.5f) * Mathf.PI) + 30f * e * e * e;
                Spin = from + 0.5f * Mathf.Sin(t * 5f) * e;
                if (t > next)
                {
                    next += Mathf.Lerp(0.36f, 0.2f, e);
                    Vector3 at = CentrePos + (Vector3)Random.insideUnitCircle * R * 0.5f;
                    if (torn < shed.Length) { at = shed[torn].position; Breakup.I.Wreck(shed[torn++], CentrePos, Vector3.back * 4f, 1.4f, 1.7f, 0.5f, 12); }
                    Vfx.I.Fireball(at, Random.Range(1f, 1.8f), Amber);
                    AudioHub.I.Play(Sfx.Boom, 0.8f, Random.Range(0.6f, 1f));
                    Juice.I.Shake(0.25f);
                }
                yield return null;
            }
            Vfx.I.Fireball(CentrePos, 4.2f, Bead);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.8f);
            Juice.I.Flash(Amber, 0.35f);
        }
    }

    /// <summary>
    /// The Preserved's bubble of slow time. It takes every shot that flies into it and holds it there. Full, or out of time, it
    /// shudders over the slice of ring under it, then lets everything go: yours on to the bead, its stings down on that slice.
    /// </summary>
    public sealed class SlowBubble : Standing
    {
        const float Shudder = 1f, Flight = 0.3f, Depth = 8.5f, Size = 2.1f, Room = 42f, Spread = 0.62f;
        KitBoss boss;
        Func<Vector3> mouth;
        Action<float> burst;
        readonly List<Transform> yours = new List<Transform>(), stings = new List<Transform>();
        readonly List<Vector3> yourAt = new List<Vector3>(), stingAt = new List<Vector3>();
        Transform skin, glow, clouds;
        static Material mist;
        MeshRenderer mark, film;
        float life, held;
        bool ending;
        public float Angle { get; private set; }
        public bool Filling => !ending && Age > 0.3f;
        float Full => Mathf.Clamp01(held / Room);
        Vector3 Middle => Tunnel.Point(Angle, Depth);

        public static SlowBubble Blow(KitBoss boss, float angle, float life, Func<Vector3> mouth, Action<float> burst)
        {
            SlowBubble b = New<SlowBubble>(Game.I.HazardRoot, "Slow Bubble", life + Shudder + Flight, 0.3f, false);
            b.boss = boss; b.Angle = Tunnel.Wrap(angle); b.life = life; b.mouth = mouth; b.burst = burst;
            Color honey = new Color(1f, 0.6f, 0.14f), light = new Color(1f, 0.86f, 0.5f);
            b.skin = new GameObject("Skin").transform;
            b.skin.SetParent(b.transform, false);
            b.film = MeshKit.Child(b.skin, "Film", MeshKit.Arc(0.93f, 1f, 0f, Tunnel.TwoPi, 32, 0.05f), Look.Glow(honey, 1.7f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // Thick air inside it, turning slowly, and three bright seams bent over its near side.
            if (mist == null) mist = Look.Cloud(new Color(1f, 0.5f, 0.12f, 0.5f), true);
            b.clouds = new GameObject("Clouds").transform;
            b.clouds.SetParent(b.skin, false);
            for (int i = 0; i < 3; i++) MeshKit.Child(b.clouds, "Cloud", Look.CloudCard(i), mist, new Vector3(0.12f * (i - 1), 0.1f * (i % 2), 0.15f * i), new Vector3(0f, 0f, 120f * i), 0.98f);
            for (int i = 0; i < 3; i++) MeshKit.Child(b.skin, "Seam", MeshKit.Arc(0.93f, 0.97f, 0.5f + i * 0.4f, 1.9f - 0.3f * i, 14, 0.03f), Look.Glow(honey, 0.9f), Vector3.zero, new Vector3(66f - 9f * i, 0f, 20f + 118f * i));
            MeshKit.Child(b.skin, "Shine", MeshKit.Arc(0.74f, 0.8f, 1.9f, 0.8f, 8, 0.03f), Look.Glow(light, 1.5f), new Vector3(0f, 0f, -0.4f), Vector3.zero);
            b.glow = MeshKit.Child(b.skin, "Glow", Look.HaloCard, Look.Halo(honey, 0.6f), new Vector3(0f, 0f, 0.3f), Vector3.zero, 2.9f).transform;
            for (int i = 0; i < 6; i++)
            {
                b.stings.Add(MeshKit.Child(b.transform, "Sting", MeshKit.Octa(0.16f, 0.16f, 0.75f), Look.Glow(new Color(1f, 0.16f, 0.1f), 2f), Vector3.zero, Vector3.zero).transform);
                b.stingAt.Add(new Vector3(Mathf.Cos(i * 1.05f), Mathf.Sin(i * 1.05f), 0f) * Size * (0.35f + 0.1f * (i % 3)));
            }
            b.mark = Mark(b.transform, b.Angle, Spread);
            b.Draw(0f);
            return b;
        }

        protected override bool Covers(Vector2 p, float hull, float at) => p.magnitude > 0.75f && Mathf.Abs(Tunnel.Delta(Angle, Mathf.Atan2(p.y, p.x))) < Spread + hull;

        /// <summary>While it has room, the place to be is under it.</summary>
        public override float LaneAt(float angle) => Filling && held < Room ? angle + Mathf.Clamp(Tunnel.Delta(angle, Angle), -1.3f, 1.3f) : float.NaN;

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!Filling || prevZ > Depth || z < Depth || Mathf.Abs(Tunnel.Delta(Angle, angle)) > Size / Tunnel.ConeRadius(Depth)) return false;
            held += damage;
            if (yours.Count < 14)
            {
                yours.Add(MeshKit.Child(transform, "Held", MeshKit.Octa(0.14f, 0.14f, 0.8f), Look.Glow(new Color(0.15f, 0.55f, 1f), 2f), Vector3.zero, Vector3.zero).transform);
                Vector2 at = Random.insideUnitCircle * Size * 0.7f;
                yourAt.Add(new Vector3(at.x, at.y, Random.Range(-0.6f, 0.6f)));
            }
            AudioHub.I.Play(Sfx.Flick, 0.35f, 0.6f + Full);
            if (held >= Room) End();
            return true;
        }

        void End()
        {
            ending = true;
            WarnTime = Age + Shudder + Flight;
            AudioHub.I.Play(Sfx.Warning, 0.7f, 1.5f);
        }

        protected override void OnDestroy() => Hulks.Release(gameObject);        // its mist is on cards that everyone shares

        protected override void Draw(float dt)
        {
            if (boss == null || boss.State != Boss.St.Fight) { Remove(); return; }
            if (!ending && Age >= life) End();
            float left = WarnTime - Age;                                // until the stings are at the ring
            float grown = Tunnel.EaseOut(Age / 0.7f), off = ending ? Mathf.Clamp01(1f - (left - Flight) / Shudder) : 0f;
            Vector3 mid = Vector3.Lerp(mouth(), Middle, Tunnel.EaseInOut(Age / 0.7f));
            bool gone = ending && left <= Flight;
            float shake = off * 0.22f;
            mid += new Vector3(Mathf.Sin(Age * 61f), Mathf.Cos(Age * 53f), 0f) * shake;
            skin.position = mid;
            skin.localScale = Vector3.one * Mathf.Max(0.01f, gone ? 0.01f : Size * grown * (1f + 0.12f * off + 0.03f * Mathf.Sin(Age * 3f)));
            skin.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(Age * 0.9f));
            clouds.localRotation = Quaternion.Euler(0f, 0f, Age * 26f);
            if (gone && film.enabled)
            {
                film.enabled = false;
                Effects.I.Burst(Middle, new Color(1f, 0.7f, 0.25f), 1.8f, 16, false);
                AudioHub.I.Play(Sfx.Boom, 0.7f, 1.5f);
            }
            float fly = gone ? Mathf.Clamp01(1f - left / Flight) : 0f;
            for (int i = 0; i < stings.Count; i++)
            {
                Vector3 at = mid + stingAt[i] * grown, to = Tunnel.Ring(Angle + Spread * (i / 2.5f - 1f)) * 1.03f;
                if (Age >= WarnTime) at = to + (to - Middle).normalized * (Age - WarnTime) * 40f; else at = Vector3.Lerp(at, to, fly * fly);
                stings[i].position = at;
                stings[i].rotation = Quaternion.LookRotation(to - Middle);
            }
            for (int i = 0; i < yours.Count; i++)
            {
                Vector3 to = boss.transform.position + new Vector3(0f, 0f, -2f);
                yours[i].position = Vector3.Lerp(mid + yourAt[i], to, fly * fly);
                yours[i].rotation = Quaternion.LookRotation(gone ? to - Middle : Vector3.forward);
                if (Age >= WarnTime && yours[i].gameObject.activeSelf) yours[i].gameObject.SetActive(false);
            }
            mark.enabled = ending && Age < LiveTo && (gone || Mathf.Repeat(Age * Mathf.Lerp(5f, 13f, off), 1f) < 0.6f);
        }

        protected override void OnStrike()
        {
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.6f);
            Juice.I.Shake(0.2f);
            burst(Full);
        }
    }

    // ================================================================ 92

    /// <summary>
    /// Stage 92: your own ship made of light, forty times the size. It flies what you flew ten seconds ago and fires where you
    /// fired, down lanes you have already used, with older images of itself strung out behind it. Only from straight across the
    /// ring, just after it rolls, can it be hurt; and it rolls when you did. Halved, there is a second image, five seconds old.
    /// </summary>
    public sealed class KestrelEarlier : KitBoss
    {
        struct Moment { public float T; public Vector2 P; public bool Fire, Roll; }
        struct Place_ { public float T; public Vector3 At; public Quaternion Turn; }

        static readonly Color Lamp0 = new Color(1f, 0.5f, 0.06f);
        const float Out = 0.52f, Ago = 10f, Window = 2.7f;
        readonly List<Moment> log = new List<Moment>();
        readonly List<Place_> been = new List<Place_>();
        readonly Transform[] echoes = new Transform[3], vents = new Transform[2];
        Transform ship, hand, second, secondShip, backlight;
        Transform[] plumes;
        MeshRenderer hull;
        Blind blind;
        EchoFire guns;
        float clock, lastRoll, rollLeft, spun, big, open;
        Vector2 at = new Vector2(0f, 1f), at2 = new Vector2(0f, 1f);
        bool flying = true, wasRolling, told;

        /// <summary>For a moment after it rolls it can't see straight across the ring.</summary>
        sealed class Blind : Lock
        {
            public float Left;
            public override void Tick(float dt, KitBoss boss) => Left -= dt;
            public override bool Open(Part p) => Left > 0f;
            static float Across(KitBoss boss) => Tunnel.Wrap(((KestrelEarlier)boss).BodyAngle + Mathf.PI);
            public override bool Accepts(Part p, float angle, KitBoss boss) => Left > 0f && Mathf.Abs(Tunnel.Delta(Across(boss), angle)) < 0.95f;
            public override float StandAt(Part p, KitBoss boss, ref bool roll)
            {
                if (Left <= 0f) return float.NaN;
                float to = Across(boss);
                roll = Mathf.Abs(Tunnel.Delta(Game.I.Player.Angle, to)) > 2.1f && Game.I.Player.RollReady01 >= 1f;
                return to;
            }
        }

        protected override float Uptime => 0.08f;
        protected override float BodyDepth => 1.8f;

        protected override void Build()
        {
            Body.Radius = R * 0.62f;        // reaches past the middle, so it can be shot from across it
            big = R * 0.68f;
            backlight = Around.Backlight(Hull, new Color(0.12f, 0.4f, 1f), 0.3f, R * 3f);
            ship = new GameObject("Kestrel").transform;
            ship.SetParent(Hull, false);
            ship.localScale = Vector3.one * big;
            hand = LightKestrel.Build(ship, 1.5f, out hull, out plumes);
            // Its blind spot: a vent between the fins with a shutter either side.
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                vents[i] = new GameObject("Shutter").transform;
                vents[i].SetParent(ship, false);
                Forms.Put(vents[i], "Shutter", new Sculpt().Box(new Vector3(s * 0.085f, -0.4f, -0.47f), new Vector3(0.16f, 0.4f, 0.05f), Quaternion.Euler(0f, s * 12f, 0f)).Box(new Vector3(s * 0.19f, -0.4f, -0.38f), new Vector3(0.05f, 0.5f, 0.2f)), Skins.Of(Surface.Plate, new Color(0.05f, 0.12f, 0.3f), 1.2f, 0.3f));
            }
            // Where it has just been, three times over, thinner each time.
            for (int i = 0; i < echoes.Length; i++)
            {
                echoes[i] = NewNode("Echo");
                LightKestrel.Lines(echoes[i], 0.85f - 0.25f * i, 0.017f - 0.003f * i);
                echoes[i].localScale = Vector3.one * big;
            }
            Heart("Blind spot", 100, Lamp0, R * 0.12f, -1.9f);
            Guard(blind = new Blind(), Core);
            G.AddHazard(guns = EchoFire.Create(G.HazardRoot, this));
        }

        // ---------------------------------------------------------------- remembering

        void Remember()
        {
            PlayerShip p = G.Player;
            Vector2 where = p.Alive ? (Vector2)p.Position / Tunnel.RingRadius : log.Count > 0 ? log[log.Count - 1].P : Vector2.down;
            log.Add(new Moment { T = clock, P = where, Fire = p.Alive && !p.Rolling && GameInput.I.FireHeld, Roll = p.Alive && p.Rolling });
            if (log.Count > 2400) log.RemoveRange(0, 600);
        }

        /// <summary>What you were doing then; false when that is before it met you.</summary>
        bool Then(float ago, out Moment m)
        {
            m = default;
            float t = clock - ago;
            if (log.Count == 0 || t < log[0].T) return false;
            int lo = 0, hi = log.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (log[mid].T <= t) lo = mid; else hi = mid - 1; }
            m = log[lo];
            return true;
        }

        /// <summary>The guns ask this: did you fire so long ago, and down which lane?</summary>
        internal bool Fired(float ago, out float angle)
        {
            angle = 0f;
            if (State != St.Fight || !flying || !Then(ago, out Moment m) || !m.Fire) return false;
            angle = Mathf.Atan2(m.P.y, m.P.x);
            return true;
        }
        internal bool Twice => Halved && second != null;
        internal Vector3 Nose => ship.position - new Vector3(0f, 0f, 1.5f);
        internal Vector3 SecondNose => second != null ? second.position : CentrePos;

        void Roll()
        {
            lastRoll = clock;
            rollLeft = Tuning.D.rollDuration;
            blind.Left = Window + rollLeft;
            AudioHub.I.Play(Sfx.Roll, 0.8f, 0.55f);
        }

        // ---------------------------------------------------------------- the fight
        protected override IEnumerator Round()
        {
            if (!told) { told = true; G.ShowBanner("", "It repeats your flight, ten seconds late", 2.4f); }
            yield return Wait(2f);
            yield return AimedBurst(() => Nose, Halved ? 5 : 3, 0.17f, 15f);
            yield return Wait(1f);
            Shove();
            yield return Wait(2.2f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }      // you haven't rolled, so it does
            yield return AimedBurst(() => Nose, Halved ? 6 : 4, 0.15f, 16f);
            yield return Wait(1f);
            if (clock - lastRoll > 5f) { Roll(); yield return Wait(Window + 0.4f); }
            // Down the middle, the way you do: whoever sits tight is safe.
            flying = false;
            yield return Charge(BodyAngle, 0f, 1.3f, 1f);
            flying = true;
            yield return Wait(0.6f);
        }

        /// <summary>A crown off its engines, open where you are not.</summary>
        void Shove()
        {
            float gap = G.Player.Angle + (Random.value < 0.5f ? 1.3f : -1.3f);
            Wave(LightKestrel.Bright, 0.9f, 0.9f, 0.45f, gap, gap + Mathf.PI);
        }

        protected override void OnHalved()
        {
            // The image is failing: white shows through the plates.
            hull.sharedMaterial = Skins.Of(Surface.Plate, new Color(0.1f, 0.2f, 0.52f), 1.5f, 0.7f, new Color(0.8f, 0.95f, 1f) * 1.8f);
            Breakup.I.Scatter(ship, CentrePos, Vector3.zero, 1.1f, 1.3f, 0.4f, 14);
        }

        protected override IEnumerator HalfTime()
        {
            // It comes apart into who you were ten seconds ago and who you were five.
            Warn();
            G.ShowBanner("", "Second image: five seconds behind you", 1.8f);
            second = NewNode("Five Seconds Ago");
            secondShip = new GameObject("Kestrel").transform;
            secondShip.SetParent(second, false);
            LightKestrel.Build(secondShip, 1f, out MeshRenderer skin, out _);
            skin.sharedMaterial = Skins.Of(Surface.Plate, new Color(0.2f, 0.07f, 0.5f), 1f, 0.6f, new Color(0.6f, 0.3f, 1f) * 1.4f);
            at2 = at;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { secondShip.localScale = Vector3.one * (big * 0.46f * Tunnel.EaseOut(t)); yield return null; }
            secondShip.localScale = Vector3.one * (big * 0.46f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            for (int i = 0; i < plumes.Length; i++) plumes[i].localScale = new Vector3(1f, 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 9f, i * 3f), 1f);
            Trail();
            if (State == St.Dying) return;
            clock += dt;
            Remember();
            CoreOpen = blind.Open(Core);
            open = Mathf.MoveTowards(open, CoreOpen ? 1f : 0f, dt * 5f);
            for (int i = 0; i < 2; i++) vents[i].localPosition = new Vector3((i * 2 - 1) * 0.17f * open, 0f, 0.05f * open);
            rollLeft -= dt;
            Vector2 to;
            bool rolling = false;
            if (Then(Ago, out Moment m)) { to = m.P; rolling = m.Roll; }
            else to = Circle(clock * 0.8f + 1.4f);       // nothing to repeat yet: it circles
            if (State == St.Fight && flying)
            {
                if (rolling && !wasRolling) Roll();
                wasRolling = rolling;
            }
            if (flying && State == St.Fight)
            {
                at = Vector2.MoveTowards(at, to, dt * 5.5f);
                Place(at);
            }
            // Nose to the middle, as yours is.
            Spin = Tunnel.Wrap(Mathf.LerpAngle(Spin * Mathf.Rad2Deg, BodyAngle * Mathf.Rad2Deg + 90f, 1f - Mathf.Exp(-dt * 12f)) * Mathf.Deg2Rad);
            float r = Mathf.Clamp01(1f - rollLeft / Mathf.Max(0.1f, Tuning.D.rollDuration));
            spun = rollLeft > 0f ? 720f * Tunnel.EaseInOut(r) : 0f;
            ship.localRotation = Quaternion.Euler(0f, spun, 0f);
            Vector3 lampAt = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg) * new Vector3(0f, -0.4f * big, 0f);
            Core.T.localPosition = new Vector3(lampAt.x, lampAt.y, -0.36f * big);
            if (second == null) return;
            if (Then(Ago * 0.5f, out Moment n)) at2 = Vector2.MoveTowards(at2, n.P, dt * 5.5f);
            second.position = new Vector3(at2.x, at2.y, 0f) * (Tunnel.ConeRadius(Z - 4f) * 0.86f) + new Vector3(0f, 0f, Z - 4f);
            second.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(at2.y, at2.x) * Mathf.Rad2Deg + 90f);
        }

        /// <summary>The images behind it: where it was a moment ago, a little deeper each.</summary>
        void Trail()
        {
            float now = Time.time;
            been.Add(new Place_ { T = now, At = ship.position, Turn = ship.rotation });
            if (been.Count > 400) been.RemoveRange(0, 100);
            for (int i = 0; i < echoes.Length; i++)
            {
                float then = now - 0.13f * (i + 1);
                int k = been.Count - 1;
                while (k > 0 && been[k].T > then) k--;
                echoes[i].position = been[k].At + new Vector3(0f, 0f, 0.7f * (i + 1));
                echoes[i].rotation = been[k].Turn;
            }
        }

        static Vector2 Circle(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        void Place(Vector2 p)
        {
            float far = p.magnitude;
            if (far > 0.08f) BodyAngle = Mathf.Atan2(p.y, p.x);
            BodyOut = Out * Mathf.Min(1f, far);
        }

        /// <summary>It stops and comes level with you, and the pilot in it sees you and lifts one hand to the glass. Then the great image
        /// fails: it bursts, plate by plate, and out of the middle of it the small ship flies on up the lane.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            if (second != null)
            {
                Vfx.I.Fireball(second.position, 2f, LightKestrel.Bright);
                Breakup.I.Wreck(second, second.position, Vector3.zero, 1.5f, 1.6f, 0.5f, 40);
                AudioHub.I.Play(Sfx.Boom, 0.8f, 0.8f);
            }
            foreach (Transform e in echoes) e.gameObject.SetActive(false);
            float a0 = BodyAngle, o0 = BodyOut, z0 = CurrentZ, spin0 = Spin;
            ship.localRotation = Quaternion.identity;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.1f);
                BodyOut = Mathf.Lerp(o0, 0f, e); BodyAngle = a0;
                CurrentZ = Mathf.Lerp(z0, 13f, e);
                Spin = spin0 + Tunnel.Delta(spin0, 0f) * e;
                yield return null;
            }
            Transform small = NewNode("Kestrel, Going On");
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                // Tipped back so that the canopy, and who is in it, is toward you.
                float up = Tunnel.EaseInOut(t * 1.6f);
                ship.localRotation = Quaternion.Euler(28f * up, 0f, 0f);
                hand.localRotation = Quaternion.Euler(-70f * Tunnel.EaseInOut((t - 0.5f) / 0.7f), 0f, 0f);
                yield return null;
            }
            for (float t = 0f, next = 0f; t < 1.3f; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.24f, 0.08f, t / 1.3f);
                    Vector3 on = ship.TransformPoint(new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1.3f), -0.15f));
                    Vfx.I.Fireball(on, Random.Range(0.8f, 1.6f), LightKestrel.Bright);
                    if (Random.value < 0.5f) Breakup.I.Scatter(hull.transform, CentrePos, Vector3.zero, 1.3f, 1.5f, 0.6f, 6);
                    AudioHub.I.Play(Sfx.Boom, 0.7f, Random.Range(0.8f, 1.3f));
                    Juice.I.Shake(0.2f);
                }
                yield return null;
            }
            LightKestrel.Build(small, 0.8f, out _, out _);
            small.localScale = Vector3.one * 2.4f;
            small.localRotation = Quaternion.Euler(20f, 0f, 0f);
            Vfx.I.Fireball(CentrePos + Vector3.forward * 4f, 3.6f, LightKestrel.Bright);
            Breakup.I.Wreck(ship, CentrePos, Vector3.zero, 2.2f, 2.2f, 0.55f, 120);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.8f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(LightKestrel.Bright, 0.45f);
            Juice.I.HitStop(0.1f);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) yield return null;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 1.3f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                float e = t / 2f;
                // Nose down the lane, and gone.
                CurrentZ = 13f + 112f * e * e * e;
                BodyAngle = 1.2f; BodyOut = 0.8f * e;
                small.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 84f, Tunnel.EaseInOut(e * 2.2f)), 0f, 0f);
                yield return null;
            }
            HideAll();
        }
    }

    /// <summary>What the earlier Kestrel fires: a lance of light down each lane you fired from, as long ago as it is late.</summary>
    public sealed class EchoFire : Hazard
    {
        sealed class Lance { public float Angle, Z; public Transform T; public Vector3 From; }
        const float Speed = 19f, Every = 0.24f, Half = 0.12f;
        KestrelEarlier boss;
        readonly List<Lance> lances = new List<Lance>();
        readonly Stack<Transform> spare = new Stack<Transform>();
        float next, next2;

        public static EchoFire Create(Transform parent, KestrelEarlier boss)
        {
            var go = new GameObject("Echo Fire");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<EchoFire>();
            e.boss = boss;
            return e;
        }

        public override void Tick(float dt, Game game)
        {
            if (boss == null || boss.State == Boss.St.Dying || boss.State == Boss.St.Done) { Remove(); return; }
            next -= dt; next2 -= dt;
            if (next <= 0f && boss.Fired(10f, out float a)) { next = Every; Fire(a, boss.Nose, 1f); }
            if (boss.Twice && next2 <= 0f && boss.Fired(5f, out float b)) { next2 = Every * 1.6f; Fire(b, boss.SecondNose, 0.7f); }
            PlayerShip ship = game.Player;
            for (int i = lances.Count - 1; i >= 0; i--)
            {
                Lance l = lances[i];
                float was = l.Z;
                l.Z -= Speed * dt;
                Set(l);
                if (ship.Alive && was > -0.6f && l.Z < 0.6f && Mathf.Abs(Tunnel.Delta(l.Angle, ship.Angle)) < Half) game.PlayerHit();
                if (l.Z > -14f) continue;
                l.T.gameObject.SetActive(false);
                spare.Push(l.T);
                lances.RemoveAt(i);
            }
        }

        void Fire(float angle, Vector3 from, float size)
        {
            Transform t = spare.Count > 0 ? spare.Pop() : MeshKit.Child(transform, "Lance", MeshKit.Octa(0.26f, 0.26f, 1.7f), Look.Glow(new Color(0.12f, 0.5f, 1f), 2f), Vector3.zero, Vector3.zero).transform;
            if (t.childCount == 0) MeshKit.Child(t, "Heart", MeshKit.Octa(0.12f, 0.12f, 1.75f), Look.Glow(new Color(0.8f, 0.95f, 1f), 2f), new Vector3(0f, 0f, -0.05f), Vector3.zero);
            t.gameObject.SetActive(true);
            t.localScale = Vector3.one * size;
            var l = new Lance { Angle = angle, Z = from.z, T = t, From = from };
            lances.Add(l);
            Set(l);
            AudioHub.I.Play(Sfx.Shot, 0.22f, 0.4f);
        }

        void Set(Lance l)
        {
            // Out of its guns, on to the lane by half way, then straight down it.
            Vector3 lane = l.Z >= 0f ? Tunnel.Point(l.Angle, l.Z) : new Vector3(Mathf.Cos(l.Angle), Mathf.Sin(l.Angle), 0f) * (Tunnel.RingRadius - l.Z * 0.12f) + new Vector3(0f, 0f, l.Z);
            float k = Mathf.Clamp01((l.From.z - l.Z) / (l.From.z * 0.5f));
            Vector3 p = Vector3.Lerp(new Vector3(l.From.x, l.From.y, l.Z), lane, Tunnel.EaseInOut(k)), d = p - l.T.position;
            l.T.position = p;
            l.T.rotation = Quaternion.LookRotation(k > 0.02f && d.sqrMagnitude > 0.0001f ? d : Vector3.back);
        }

        public override bool Threatens(float angle, float within)
        {
            foreach (Lance l in lances) if (l.Z > -0.6f && l.Z / Speed < within && Mathf.Abs(Tunnel.Delta(l.Angle, angle)) < Half + 0.06f) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }

    // ================================================================ 94

    /// <summary>
    /// Stage 94: a machine as wide as the lane that has kept every call. Two finned drums as tall as towers turn on their ends
    /// with dark ribbon stretched between them, a needled read-head hung over the middle, claws below. It plays an attack: a
    /// stiff length of ribbon swept round the ring, or a run of hammer strikes. It stops. Then it plays the same thing back, last
    /// to first, from the other side. The red key is out only in the stop. Halved, it plays back faster, two ribbons at once.
    /// </summary>
    public sealed class Recorder : KitBoss
    {
        static readonly Color Steel = new Color(0.12f, 0.125f, 0.16f), Plate = new Color(0.17f, 0.16f, 0.2f), Dark = new Color(0.09f, 0.085f, 0.12f), Key = new Color(1f, 0.05f, 0.08f), Signal = new Color(0.1f, 0.9f, 0.75f), Red = new Color(1f, 0.16f, 0.06f), Bone = new Color(0.5f, 0.45f, 0.42f);
        readonly Transform[] drums = new Transform[2], sleeves = new Transform[2], jaws = new Transform[2], claws = new Transform[4], ribbon = new Transform[5], bars = new Transform[9];
        readonly List<MeshRenderer> lights = new List<MeshRenderer>();
        Transform reader, backlight;
        Timed stop;
        float wind, windTo, up, wound = 0.5f, angry;     // how fast the drums turn; how far the key is out; how much ribbon is on the left drum
        bool sweeps;

        protected override float Uptime => 0.18f;

        Transform Joint(string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(Hull, false);
            t.localPosition = at;
            return t;
        }

        Transform Light(Transform on, string name, Sculpt s, Color c, float glow)
        {
            Transform t = Forms.Put(on, name, s, Look.Glow(c, glow));
            lights.Add(t.GetComponent<MeshRenderer>());
            return t;
        }

        protected override void Build()
        {
            Material steel = Skins.Of(Surface.Plate, Steel, 2.6f, 0.05f, Signal * 0.7f), plate = Skins.Of(Surface.Plate, Plate, 2f, 0.05f), dark = Skins.Of(Surface.Plate, Dark * 1.3f, 1.5f, 0.05f), bone = Skins.Of(Surface.Plate, Bone * 0.62f, 1.6f, 0.06f);
            float X = R * 0.62f, H = R * 0.6f, Lean = 0.24f;        // the drums stand in a V, wider at the top
            backlight = Around.Backlight(Hull, new Color(0.15f, 0.75f, 0.7f), 0.28f, R * 3.2f);

            // The frame: a yoke over the drums and one under them, a spine behind, and horns at the four ends.
            Sculpt frame = new Sculpt(), cowl = new Sculpt(), horns = new Sculpt(), lamp = new Sculpt();
            frame.Box(new Vector3(0f, 0f, 1.5f), new Vector3(R * 0.34f, R * 1.35f, 1.2f)).Box(new Vector3(0f, 0f, 1.9f), new Vector3(R * 1.3f, R * 0.22f, 0.8f));
            for (int v = -1; v <= 1; v += 2)
            {
                frame.Tube(new[] { new Vector3(-X - v * H * Lean, v * (H + 0.35f), 0.2f), new Vector3(-R * 0.34f, v * (H + 0.75f), 0.3f), new Vector3(0f, v * (H + 0.15f), 0.4f), new Vector3(R * 0.34f, v * (H + 0.75f), 0.3f), new Vector3(X + v * H * Lean, v * (H + 0.35f), 0.2f) }, new[] { 0.62f, 0.52f, 0.8f, 0.52f, 0.62f }, 6);
                for (int s = -1; s <= 1; s += 2)
                {
                    float X2 = X + v * H * Lean;
                    frame.Lathe(new[] { new Vector2(0f, 0.55f), new Vector2(R * 0.13f, 0.5f), new Vector2(R * 0.2f, 0.15f), new Vector2(R * 0.2f, -0.15f), new Vector2(0f, -0.2f) }, 10, new Vector3(s * X2, v * (H + 0.32f), 0.2f), Quaternion.Euler(v < 0 ? 180f : 0f, 0f, 0f));
                    horns.Tube(v > 0 ? new[] { new Vector3(s * X2, H + 0.5f, 0.2f), new Vector3(s * (X2 + R * 0.2f), H + R * 0.24f, 0f), new Vector3(s * (X2 + R * 0.2f), H + R * 0.52f, -0.5f), new Vector3(s * (X2 - R * 0.1f), H + R * 0.8f, -1.2f) } : new[] { new Vector3(s * X2, -H - 0.5f, 0.2f), new Vector3(s * (X2 + R * 0.08f), -H - R * 0.2f, 0f), new Vector3(s * (X2 + R * 0.04f), -H - R * 0.4f, -0.5f), new Vector3(s * (X2 - R * 0.08f), -H - R * 0.6f, -1f) }, new[] { 0.95f, 0.8f, 0.46f, 0f }, 7);
                    for (int k = 0; k < 3; k++) horns.Tube(new[] { new Vector3(s * (X + v * H * Lean * (1f - 0.3f * k) + R * 0.26f), v * H * (0.9f - 0.3f * k), 0.2f), new Vector3(s * (X + v * H * Lean * (1f - 0.3f * k) + R * 0.45f), v * H * (0.98f - 0.3f * k), 0f), new Vector3(s * (X + v * H * Lean * (1f - 0.3f * k) + R * (0.66f - 0.07f * k)), v * H * (1.2f - 0.3f * k), -0.4f) }, new[] { 0.42f, 0.3f, 0f }, 5);
                    lamp.Box(new Vector3(s * X2, v * (H + 0.32f), 0.2f - R * 0.2f), new Vector3(0.5f, 0.16f, 0.1f));
                    // Armour down the outside of each drum, in three overlapping leaves.
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (k - 1) * 0.62f + 0.1f;
                        cowl.Box(new Vector3(s * (X + v * R * 0.29f * Lean + Mathf.Cos(a) * R * 0.36f), v * R * 0.29f, 0.2f - Mathf.Sin(a) * R * 0.36f), new Vector3(0.18f, R * 0.46f, R * 0.22f), Quaternion.Euler(0f, 0f, s * -13.5f) * Quaternion.Euler(0f, s * a * Mathf.Rad2Deg, 0f));
                    }
                }
            }
            Forms.Put(Hull, "Frame", frame, steel);
            Forms.Put(Hull, "Cowl", cowl, plate);
            Forms.Put(Hull, "Horns", horns, bone);
            Light(Hull, "Lamps", lamp, Signal, 1.8f);

            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                drums[i] = Joint("Drum", new Vector3(s * X, 0f, 0.2f));
                drums[i].localRotation = Quaternion.Euler(0f, 0f, s * -13.5f);
                Sculpt body = new Sculpt(), fins = new Sculpt(), marks = new Sculpt();
                body.Lathe(new[] { new Vector2(0f, -H), new Vector2(R * 0.27f, -H), new Vector2(R * 0.27f, -H + 0.35f), new Vector2(R * 0.12f, -H + 0.5f), new Vector2(R * 0.12f, H - 0.5f), new Vector2(R * 0.27f, H - 0.35f), new Vector2(R * 0.27f, H), new Vector2(0f, H) }, 14, Vector3.zero, Quaternion.identity);
                for (int k = 0; k < 7; k++)
                {
                    float a = k * Tunnel.TwoPi / 7f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), up3 = Vector3.up;
                    // Blades from end to end, standing off the ribbon and swept back.
                    Quaternion q = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 28f, 0f);
                    fins.Box(d * R * 0.29f, new Vector3(R * 0.1f, H * 1.96f, 0.13f), q);
                    for (int v = -1; v <= 1; v += 2) fins.Box(d * R * 0.31f + up3 * v * (H - 0.18f), new Vector3(R * 0.12f, 0.34f, 0.4f), q);
                    marks.Box(d * R * 0.335f + up3 * (H * (Forms.Hash(k, i) - 0.5f)), new Vector3(0.12f, H * 0.5f, 0.14f), q);
                }
                Forms.Put(drums[i], "Body", body, steel);
                Forms.Put(drums[i], "Fins", fins, plate);
                Light(drums[i], "Marks", marks, Signal, 1.4f);
                sleeves[i] = Forms.Put(drums[i], "Wound Ribbon", new Sculpt().Lathe(new[] { new Vector2(0.4f, -H + 0.45f), new Vector2(1f, -H + 0.5f), new Vector2(1f, H - 0.5f), new Vector2(0.4f, H - 0.45f) }, 16, Vector3.zero, Quaternion.identity), Skins.Of(Surface.Windows, new Color(0.1f, 0.07f, 0.09f), 2.2f, 0.05f, Red * 0.35f));
            }
            // Ribbon, drawn in five strands from drum to drum, each with its signal running along it.
            for (int k = 0; k < ribbon.Length; k++)
            {
                ribbon[k] = Joint("Ribbon", new Vector3(0f, R * (0.42f - 0.2f * k), -0.55f));
                Forms.Put(ribbon[k], "Band", new Sculpt().Box(Vector3.zero, new Vector3(X * 1.62f, R * 0.115f, 0.06f)), dark);
                ribbon[k].localScale = new Vector3(1f + (0.42f - 0.2f * k) * R * Lean / X, 1f, 1f);
                var line = new Sculpt();
                for (int j = 0; j < 22; j++) line.Box(new Vector3((j - 10.5f) * X * 0.072f, 0f, -0.06f), new Vector3(0.1f, R * (0.015f + 0.08f * Forms.Hash(j, k * 7)), 0.05f));
                Light(ribbon[k], "Signal", line, Red * 0.6f, 1f);
            }

            // The read-head: a long wedge split by one lit slot, needles down both sides of it.
            reader = Joint("Read-head", new Vector3(0f, R * 0.12f, -0.5f));
            Sculpt mask = new Sculpt(), needles = new Sculpt(), collar = new Sculpt();
            Vector3 crown = new Vector3(0f, R * 0.52f, -0.3f), chin = new Vector3(0f, -R * 0.36f, -1.1f), ridge = new Vector3(0f, R * 0.12f, -2f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 g = Vector3.right * s * 0.07f, brow = new Vector3(s * R * 0.23f, R * 0.36f, -0.5f), cheek = new Vector3(s * R * 0.17f, R * 0.02f, -0.7f), o = new Vector3(s, 0f, -1f);
                mask.Face(crown + g, brow, ridge + g, ridge + g, o + Vector3.up).Face(brow, cheek, ridge + g, ridge + g, o).Face(cheek, chin + g, ridge + g, ridge + g, o + Vector3.down);
                mask.Face(crown + g, brow, brow + Vector3.forward * 0.8f, crown + g + Vector3.forward * 0.8f, new Vector3(s * 0.4f, 1f, 0f)).Face(brow, cheek, cheek + Vector3.forward * 0.8f, brow + Vector3.forward * 0.8f, new Vector3(s, -0.2f, 0f)).Face(cheek, chin + g, chin + g + Vector3.forward * 0.8f, cheek + Vector3.forward * 0.8f, new Vector3(s, -0.4f, 0f));
                collar.Tube(new[] { new Vector3(s * R * 0.2f, R * 0.4f, 0.1f), new Vector3(s * R * 0.32f, R * 0.56f, -0.1f), new Vector3(s * R * 0.28f, R * 0.78f, -0.4f) }, new[] { 0.36f, 0.22f, 0f }, 5);
                for (int k = 0; k < 6; k++)
                {
                    Vector3 root = Vector3.Lerp(brow, cheek + Vector3.down * R * 0.18f + Vector3.left * s * R * 0.06f, k / 5f);
                    needles.Tube(new[] { root, root + new Vector3(s * R * 0.1f, -0.1f, -0.25f), root + new Vector3(s * R * (0.2f - 0.012f * k), -0.45f, -0.1f) }, new[] { 0.13f, 0.08f, 0f }, 5);
                }
            }
            Forms.Put(reader, "Mask", mask, Skins.Of(Surface.Plate, Bone * 0.62f, 1.5f, 0.06f));
            reader.localScale = new Vector3(1.55f, 1.3f, 1.2f);
            // Eyes, slanted, deep in the plate either side of the slot.
            var eyes = new Sculpt();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new Vector3(s * R * 0.045f, R * 0.15f, -1.72f), far = new Vector3(s * R * 0.19f, R * 0.27f, -0.92f), up3 = new Vector3(0f, R * 0.035f, 0f);
                eyes.Sheet(a, Vector3.Lerp(a, far, 0.5f) + up3, far, Vector3.Lerp(a, far, 0.55f) - up3);
            }
            Light(reader, "Eyes", eyes, Red, 2.6f);
            Forms.Put(reader, "Collar", collar, bone);
            Forms.Put(reader, "Needles", needles, bone);
            Light(reader, "Slot", new Sculpt().Beam(crown + new Vector3(0f, -0.2f, -0.05f), ridge + Vector3.forward * 0.08f, 0.12f).Beam(ridge + Vector3.forward * 0.08f, chin + new Vector3(0f, 0.2f, 0f), 0.12f), Red, 2.2f);

            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = Joint("Level", new Vector3(R * 0.055f * (i - 4), H - 0.1f, -0.35f));
                Light(bars[i], "Level", new Sculpt().Box(Vector3.zero, new Vector3(R * 0.022f, R * 0.18f, 0.16f)), Signal, 1.4f);
            }
            // Claws hung from the lower yoke, and the housing the key comes out of.
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? -1f : 1f, far = i % 2;
                claws[i] = Joint("Claw", new Vector3(s * R * (0.2f + 0.2f * far), -H - 0.3f, -0.1f));
                var c = new Sculpt().Tube(new[] { Vector3.zero, new Vector3(s * R * (0.16f + 0.1f * far), -R * 0.14f, -0.7f), new Vector3(s * R * (0.17f + 0.13f * far), -R * 0.38f, -1.6f), new Vector3(s * R * (0.04f + 0.08f * far), -R * 0.55f, -2.4f) }, new[] { 0.62f, 0.54f, 0.36f, 0f }, 6);
                c.Lump(new Vector3(s * R * (0.16f + 0.1f * far), -R * 0.14f, -0.7f), Vector3.one * 0.72f, Quaternion.identity, 0.1f, 7, 4);
                Forms.Put(claws[i], "Claw", c, bone);
            }
            Forms.Put(Hull, "Housing", new Sculpt().Lathe(new[] { new Vector2(R * 0.13f, -0.8f), new Vector2(R * 0.13f, 0.5f), new Vector2(R * 0.19f, 0.4f), new Vector2(R * 0.22f, -0.8f) }, 8, new Vector3(0f, -R * 0.4f, -0.3f), Quaternion.Euler(-90f, 0f, 0f)), steel);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                jaws[i] = Joint("Jaw", new Vector3(0f, -R * 0.4f, -1.15f));
                var j = new Sculpt();
                for (int k = 0; k < 3; k++) j.Box(new Vector3(s * R * (0.075f - 0.004f * k), R * 0.085f * (k - 1), -0.1f * (k % 2)), new Vector3(R * 0.145f, R * 0.08f, 0.32f), Quaternion.Euler(0f, 0f, s * (k - 1) * 9f));
                Forms.Put(jaws[i], "Jaw", j, plate);
            }
            Transform b = NewNode("Key");
            Lamp(b, MeshKit.Prism(6, R * 0.115f, 1.1f), Vector3.zero);
            Lamp(b, MeshKit.Octa(R * 0.07f, R * 0.1f, 0.5f), new Vector3(0f, 0f, -0.5f));
            Core = new Part { Name = "Key", T = b, Hp = 100, Max = 100, Color = Key, Size = 2.2f };
            Guard(stop = new Timed(2.7f), Core);
        }

        protected override IEnumerator Round()
        {
            float way = Random.value < 0.5f ? 1f : -1f, pace = Halved ? 1.5f : 1f;
            sweeps = !sweeps;
            if (sweeps)
            {
                // Played: a sweep, a check, back a little, and on round.
                float[] turns = Halved ? new[] { 2.2f * way, -1.3f * way, 3.4f * way } : new[] { 2.4f * way, -1.5f * way, 2.9f * way };
                float first = G.Player.Angle - 1.2f * way;
                windTo = 5f * way;
                RibbonSweep play = Put(RibbonSweep.Create(G.HazardRoot, CurrentZ - 2f, first, turns, 1.7f, false, 1));
                yield return Until(play);
                yield return Stop();
                windTo = -9f * way;
                yield return Until(Put(RibbonSweep.Create(G.HazardRoot, CurrentZ - 2f, first + Mathf.PI, turns, 1.7f * pace, true, Halved ? 2 : 1)));
            }
            else
            {
                float from = G.Player.Angle, step = 0.72f * way;
                float[] places = { 0f, 1f, 2f, 1f, 3f, 4f };
                windTo = 5f * way;
                for (int i = 0; i < places.Length; i++) { Hammer(from + step * places[i], 0.6f); yield return Wait(0.62f); }
                yield return Wait(1.1f);
                yield return Stop();
                windTo = -9f * way;
                for (int i = places.Length - 1; i >= 0; i--) { Hammer(from + Mathf.PI + step * places[i], 0.85f); if (Halved) Hammer(from + step * places[i] + Mathf.PI * 1.55f, 0.85f); yield return Wait(0.62f / Mathf.Min(1.25f, pace)); }
                yield return Wait(1.1f);
            }
            windTo = 0f;
            yield return AimedBurst(() => drums[Random.Range(0, 2)].position + new Vector3(0f, 0f, -2f), Halved ? 6 : 4, 0.14f, 15f);
            yield return Wait(0.8f);
        }

        T Put<T>(T h) where T : Hazard { G.AddHazard(h); return h; }

        void Hammer(float angle, float pitch)
        {
            Column(angle, 0.3f, new Color(0.26f, 0.045f, 0.045f), 0.95f, 0.4f, true);
            AudioHub.I.Play(Sfx.Hit, 0.55f, pitch);
        }

        /// <summary>Everything stops. The jaws part and the key comes out.</summary>
        IEnumerator Stop()
        {
            wind = windTo = 0f;
            AudioHub.I.Play(Sfx.Flick, 1f, 0.5f);
            AudioHub.I.Play(Sfx.Hit, 0.7f, 0.5f);
            Juice.I.Shake(0.12f);
            float open = Halved ? 2.5f : 2.8f;
            stop.Show(open);
            yield return Wait(open + 0.15f);
            AudioHub.I.Play(Sfx.Flick, 1f, 0.8f);
        }

        protected override void OnHalved()
        {
            angry = 1f;
            foreach (MeshRenderer l in lights) l.sharedMaterial = Look.Glow(Red, 1.9f);
        }

        protected override IEnumerator HalfTime()
        {
            // The drums wrench both ways at once and throw off what armour is loose.
            Warn();
            Breakup.I.Scatter(drums[0], drums[0].position, Vector3.zero, 1.1f, 1.4f, 0.5f, 10);
            Breakup.I.Scatter(drums[1], drums[1].position, Vector3.zero, 1.1f, 1.4f, 0.5f, 10);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { windTo = 14f * Mathf.Sign(Mathf.Sin(t * 16f)); wind = windTo; Juice.I.Shake(0.05f); yield return null; }
            windTo = 0f;
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            Turn(dt);
            if (State == St.Dying) return;
            CoreOpen = stop.Open(Core);
            up = Mathf.MoveTowards(up, CoreOpen ? 1f : 0f, dt * 7f);
            Core.T.localPosition = new Vector3(0f, -R * 0.4f, Mathf.Lerp(-0.3f, -1.7f, up));
            Core.T.localScale = Vector3.one * (1f + 0.35f * up);
            for (int i = 0; i < 2; i++) jaws[i].localPosition = new Vector3((i * 2 - 1) * R * 0.19f * up, -R * 0.4f, -1.15f + 0.3f * up);
            wind = Mathf.MoveTowards(wind, windTo, dt * 22f);
            wound = Mathf.Clamp(wound + wind * 0.012f * dt, 0.15f, 0.85f);
        }

        /// <summary>Drums turned, the ribbon on each as deep as is wound there, and everything that shakes with them.</summary>
        void Turn(float dt)
        {
            float hard = Mathf.Clamp01(Mathf.Abs(wind) / 9f), now = Time.time;
            for (int i = 0; i < 2; i++)
            {
                drums[i].Rotate(0f, -wind * 60f * dt * (angry > 0f && i == 1 ? -1f : 1f), 0f);
                float r = R * Mathf.Lerp(0.14f, 0.255f, i == 0 ? wound : 1f - wound);
                sleeves[i].localScale = new Vector3(r, 1f, r);
            }
            for (int k = 0; k < ribbon.Length; k++) ribbon[k].localPosition = new Vector3(0f, R * (0.42f - 0.2f * k) + 0.09f * hard * Mathf.Sin(now * 31f + k * 2f), -0.55f + 0.12f * hard * Mathf.Sin(now * 23f + k));
            reader.localRotation = Quaternion.Euler(6f * Mathf.Sin(now * 0.7f) - 8f * up, 8f * Mathf.Sin(now * 0.45f), 2.5f * hard * Mathf.Sin(now * 27f));
            for (int i = 0; i < claws.Length; i++)
            {
                float s = i < 2 ? -1f : 1f;
                claws[i].localRotation = Quaternion.Euler(9f * Mathf.Sin(now * 1.1f + i * 1.9f), 0f, s * (14f * up + 12f * angry + 5f * Mathf.Sin(now * 0.8f + i)));
            }
            for (int i = 0; i < bars.Length; i++) bars[i].localScale = new Vector3(1f, Mathf.Clamp(0.15f + 0.9f * hard * (0.3f + Mathf.Abs(Mathf.Sin(now * (9f + i * 2.3f) + i))), 0.15f, 1.3f), 1f);
        }

        /// <summary>The ribbon runs off its drum and away in loops, and with nothing to hold them back the drums run wild and burst, one
        /// and then the other. Then the lights go, and there is not even static; and then the frame blows.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            foreach (Transform k in ribbon) Breakup.I.Wreck(k, CentrePos, Vector3.zero, 1.4f, 1.4f, 0.1f, 6);
            const int n = 46;
            var loose = new Transform[n];
            Material dark = Skins.Of(Surface.Plate, Dark * 1.6f, 1.5f, 0.1f, Red);
            for (int i = 0; i < n; i++)
            {
                loose[i] = MeshKit.Child(transform, "Ribbon", MeshKit.Box(new Vector3(1.05f, 0.62f, 0.07f)), dark, Vector3.zero, Vector3.zero).transform;
                loose[i].gameObject.SetActive(false);
            }
            float w0 = wound, next = 0.3f;
            int burst = 0;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float e = t / 3.4f;
                wind = Mathf.Lerp(9f, 30f, e);
                wound = Mathf.Lerp(w0, 0f, Mathf.Clamp01(e * 1.5f));
                Juice.I.Shake(0.03f + 0.04f * e);
                // One long ribbon, thrown off the left drum, curling as it goes and drifting up and away.
                for (int i = 0; i < n; i++)
                {
                    float s = t * 11f - i * 0.5f;
                    if (s < 0f) continue;
                    if (!loose[i].gameObject.activeSelf) loose[i].gameObject.SetActive(true);
                    Vector3 p = Curl(s), q = Curl(s + 0.6f);
                    loose[i].localPosition = p;
                    loose[i].localRotation = Quaternion.LookRotation(q - p) * Quaternion.Euler(0f, 90f, 0f);
                    float thin = Mathf.Clamp01((Mathf.Min(i, n - 1 - i) + 0.3f) / 5f);        // to a point at both ends
                    loose[i].localScale = new Vector3(1f, thin, 1f) * Mathf.Clamp01((26f - s) / 5f);
                }
                if (t > next)
                {
                    next += Mathf.Lerp(0.34f, 0.14f, e);
                    Vector3 at = CentrePos + Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg) * new Vector3(Random.Range(-0.8f, 0.8f) * R, Random.Range(-0.7f, 0.7f) * R, -1f);
                    Vfx.I.Fireball(at, Random.Range(0.7f, 1.4f), Red);
                    AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 1.1f));
                }
                if (burst < 2 && t > 2.1f + 0.85f * burst)
                {
                    Transform d = drums[burst++];
                    Vfx.I.Fireball(d.position, 2.8f, Red);
                    Breakup.I.Wreck(d, d.position, Vector3.zero, 2f, 2f, 0.6f, 46);
                    AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.9f);
                    Juice.I.Shake(0.6f);
                }
                yield return null;
            }
            wind = 0f;
            foreach (Transform l in loose) l.gameObject.SetActive(false);
            Material off = Look.Lit(new Color(0.05f, 0.045f, 0.05f));
            foreach (MeshRenderer l in lights) l.sharedMaterial = off;
            AudioHub.I.Play(Sfx.Flick, 0.8f, 0.35f);
            yield return Wait(0.8f);
            Vfx.I.Fireball(CentrePos, 4f, Key);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.6f);
            Juice.I.Shake(0.9f);
            Juice.I.Flash(Red, 0.35f);
        }

        Vector3 Curl(float s) => new Vector3(-R * 0.46f + s * 0.42f - 2.4f * (1f - Mathf.Cos(s * 0.75f)) * Mathf.Min(1f, s * 0.12f), R * 0.5f + s * 0.26f + 2.4f * Mathf.Sin(s * 0.75f) * Mathf.Min(1f, s * 0.12f), -1.4f - s * 0.22f);
    }

    /// <summary>
    /// A stiff length of ribbon from the middle out through the ring, swept round it by turns, with a stop between. Played
    /// back, it makes the same moves last to first, each the other way. Solid.
    /// </summary>
    public sealed class RibbonSweep : Standing
    {
        const float Half = 0.085f, Rest = 0.45f, Other = 2.2f;
        float first, rate, fromZ, total;
        float[] turns;
        bool rewound;
        int arms, said = -1;
        Transform model;

        public static RibbonSweep Create(Transform parent, float fromZ, float first, float[] turns, float rate, bool rewound, int arms)
        {
            float total = 0f;
            foreach (float t in turns) total += Mathf.Abs(t) / rate + Rest;
            RibbonSweep s = New<RibbonSweep>(parent, rewound ? "Ribbon Played Back" : "Ribbon Played", 1.25f, total, true);
            s.first = first; s.turns = turns; s.rate = rate; s.fromZ = fromZ; s.total = total; s.rewound = rewound; s.arms = arms;
            s.model = new GameObject("Model").transform;
            s.model.SetParent(s.transform, false);
            Material metal = Skins.Grown(Surface.Plate, new Color(0.13f, 0.12f, 0.16f), 0.4f, 0.1f), hot = Look.Glow(new Color(1f, 0.12f, 0.06f), 2.2f), signal = Look.Glow(rewound ? new Color(1f, 0.45f, 0.1f) : new Color(0.1f, 0.9f, 0.75f), 1.3f);
            for (int k = 0; k < arms; k++)
            {
                Transform on = new GameObject("Ribbon").transform;
                on.SetParent(s.model, false);
                on.localRotation = Quaternion.Euler(0f, 0f, k * Other * Mathf.Rad2Deg);
                // Steel bent in a long ripple, toothed along both edges, drawn to a point, with the call printed down the middle.
                Sculpt band = new Sculpt(), teeth = new Sculpt(), call = new Sculpt();
                float Wave(float x) => 0.025f * Mathf.Sin(x * 9f);
                for (int i = 0; i < 14; i++)
                {
                    float a = 0.18f + i * 0.08f, b = a + 0.08f;
                    Vector3 al = new Vector3(a, -0.078f, Wave(a)), ah = new Vector3(a, 0.078f, Wave(a)), bl = new Vector3(b, -0.078f, Wave(b)), bh = new Vector3(b, 0.078f, Wave(b));
                    band.Sheet(al, bl, bh, ah).Sheet(al + Vector3.forward * 0.05f, bl + Vector3.forward * 0.05f, bl, al).Sheet(ah + Vector3.forward * 0.05f, bh + Vector3.forward * 0.05f, bh, ah);
                    for (int e = -1; e <= 1; e += 2) teeth.Sheet(new Vector3(a, 0.07f * e, Wave(a) - 0.012f), new Vector3(b, 0.07f * e, Wave(b) - 0.012f), new Vector3(b - 0.012f, 0.096f * e, Wave(b) - 0.012f), new Vector3(a + 0.03f, 0.08f * e, Wave(a) - 0.012f));
                    for (int j = 0; j < 2; j++) call.Box(new Vector3(a + 0.02f + 0.04f * j, 0f, Wave(a) - 0.03f), new Vector3(0.012f, 0.02f + 0.075f * Forms.Hash(i * 2 + j, 5), 0.02f));
                }
                teeth.Sheet(new Vector3(1.3f, -0.08f, 0f), new Vector3(1.3f, 0.08f, 0f), new Vector3(1.46f, 0f, 0f), new Vector3(1.46f, 0f, 0f));
                Forms.Put(on, "Band", band, metal);
                Forms.Put(on, "Teeth", teeth, hot);
                Forms.Put(on, "Call", call, signal);
            }
            s.Draw(0f);
            return s;
        }

        float AngleAt(float at)
        {
            float u = Mathf.Clamp(at - WarnTime, 0f, total);
            if (rewound) u = total - u;
            float a = first;
            for (int i = 0; i < turns.Length; i++)
            {
                float t = Mathf.Abs(turns[i]) / rate;
                // The stop comes before the move played forwards, and after it played back.
                a += turns[i] * Tunnel.EaseInOut((u - Rest) / t);
                u -= t + Rest;
                if (u <= 0f) break;
            }
            return a;
        }

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), w = Half + Mathf.Atan(hull / Mathf.Max(0.1f, r));
            if (r < 0.2f) return true;
            for (int k = 0; k < arms; k++) if (Mathf.Abs(Tunnel.Delta(AngleAt(at) + k * Other, a)) < w) return true;
            return false;
        }

        // It sweeps nearly all the ring in turn: the answer is to keep opposite it, not to find a still place.
        public override bool Threatens(float angle, float within) => base.Threatens(angle, Mathf.Min(within, 0.3f));
        public override float LaneAt(float angle)
        {
            if (Age >= LiveTo) return float.NaN;
            float safe = AngleAt(Mathf.Max(Age, WarnTime) + 0.2f) + (arms == 1 ? Mathf.PI : Other + (Tunnel.TwoPi - Other) * 0.5f);
            return angle + Mathf.Clamp(Tunnel.Delta(angle, safe), -1.3f, 1.3f);
        }

        protected override void Draw(float dt)
        {
            Carry(model, fromZ);
            float a = AngleAt(Age);
            model.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            int beat = Mathf.FloorToInt(Mathf.Max(0f, Age - WarnTime) / 0.3f);
            if (!Live || beat == said) return;
            said = beat;
            AudioHub.I.Play(Sfx.Flick, 0.3f, rewound ? 1.1f : 0.6f);
        }
    }

    // ================================================================ 95

    /// <summary>
    /// Stage 95: the last of the builders, a gaunt machine three times as tall as it is wide, faceless, hung with cable and
    /// broken plate, sparks pouring from its shoulders and one long arm on a crank. It winds the distance: a file of measuring
    /// gates comes in by one, goes out by one, comes in by two, through the ring each time. It lets go only to look behind it
    /// for its relief, and then the shutters in its chest part. Halved, two folded blades open from its back.
    /// </summary>
    public sealed class Gatekeeper : KitBoss
    {
        static readonly Color Pale = new Color(0.085f, 0.09f, 0.115f), Slate = new Color(0.04f, 0.042f, 0.055f), Iron = new Color(0.06f, 0.062f, 0.075f), Bone = new Color(0.2f, 0.17f, 0.15f), Brass = new Color(0.42f, 0.28f, 0.1f), Spark = new Color(1f, 0.74f, 0.28f), Glow = new Color(1f, 0.42f, 0.1f), Marks = new Color(0.66f, 0.78f, 1f), Star = new Color(1f, 0.62f, 0.06f), Hot = new Color(1f, 0.22f, 0.06f);
        const int Sparks = 54, Tiers = 5;
        Transform figure, head, upper, fore, hand, wheel, knob, crank, idle, backlight;
        readonly Transform[] sparks = new Transform[Sparks], tiers = new Transform[Tiers], doors = new Transform[2], blades = new Transform[2];
        readonly List<MeshRenderer>[] lights = new List<MeshRenderer>[Tiers];
        Timed away;
        WoundGates gates;
        float turn, look, grip = 1f, loose, unfolded;
        Vector3 Hub => new Vector3(R * 0.74f, -R * 0.12f, -1.2f);

        protected override float Uptime => 0.24f;

        static Transform Joint(Transform on, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        void Light(int tier, Transform on, Sculpt s, Color c, float glow) => lights[tier].Add(Forms.Put(on, "Light", s, Look.Glow(c, glow)).GetComponent<MeshRenderer>());

        protected override void Build()
        {
            Body.Radius = R * 0.6f;
            Material pale = Skins.Of(Surface.Plate, Pale, 1.7f, 0.08f, Glow * 0.8f), slate = Skins.Of(Surface.Plate, Slate * 1.2f, 2.2f, 0.08f), iron = Skins.Of(Surface.Plate, Iron, 1.4f, 0.05f), bone = Skins.Of(Surface.Plate, Bone, 1.6f, 0.06f);
            backlight = Around.Backlight(Hull, new Color(0.35f, 0.5f, 1f), 0.26f, R * 3.2f);
            figure = Joint(Hull, "Figure", Vector3.zero);
            figure.localScale = new Vector3(1.45f, 1f, 1.25f);
            for (int i = 0; i < Tiers; i++) { tiers[i] = Joint(figure, "Tier " + i, Vector3.zero); lights[i] = new List<MeshRenderer>(); }

            // Below the waist it is not legs but what hangs there: long torn plates run out to points, and cable between them.
            for (int tier = 0; tier < 2; tier++)
            {
                Sculpt plates = new Sculpt(), cable = new Sculpt(), edge = new Sculpt();
                for (int i = 0; i < 6; i++)
                {
                    float h = Forms.Hash(i, tier + 2), x = (i - 2.5f) / 2.5f, top = tier == 0 ? -R * 0.28f : R * 0.06f, low = tier == 0 ? -R * (1.02f + 0.36f * h) : -R * (0.42f + 0.22f * h), z = (tier == 0 ? 0.2f : -0.35f) - 0.35f * (1f - x * x);
                    float wt = R * (tier == 0 ? 0.075f : 0.055f), at = x * R * (tier == 0 ? 0.17f : 0.12f), to = x * R * (tier == 0 ? 0.36f : 0.23f);
                    Vector3 a = new Vector3(at - wt, top, z), b = new Vector3(at + wt, top, z), c = new Vector3(Mathf.Lerp(at, to, 0.55f) + wt * 1.15f, Mathf.Lerp(top, low, 0.55f), z - 0.3f), d = new Vector3(Mathf.Lerp(at, to, 0.55f) - wt * 1.15f, Mathf.Lerp(top, low, 0.62f), z - 0.3f), tip = new Vector3(to, low, z - 0.15f), back = Vector3.forward * 0.16f;
                    plates.Sheet(a, b, c, d).Sheet(d, c, tip, tip).Sheet(b, c, c + back, b + back).Sheet(a, d, d + back, a + back).Sheet(c, tip, tip + back, c + back).Sheet(d, tip, tip + back, d + back);
                    edge.Beam(d + Vector3.back * 0.03f, tip + Vector3.back * 0.03f, 0.05f);
                    for (int k = 0; k < 2; k++)
                    {
                        float u = Forms.Hash(i * 3 + k, tier + 9), cx = (x + (u - 0.5f) * 0.4f) * R;
                        cable.Tube(new[] { new Vector3(cx * 0.14f, top + 0.1f, 0.5f), new Vector3(cx * 0.26f, Mathf.Lerp(top, low, 0.5f), 0.7f), new Vector3(cx * 0.33f + 0.3f * (u - 0.5f), low - R * 0.13f * u, 0.4f) }, new[] { 0.11f, 0.09f, 0f }, 5);
                    }
                }
                Forms.Put(tiers[tier], "Plates", plates, tier == 0 ? slate : pale);
                Forms.Put(tiers[tier], "Cable", cable, iron);
                Light(tier, tiers[tier], edge, Glow, 1.1f);
            }
            // A waist of bare vertebrae.
            Sculpt spine = new Sculpt(), discs = new Sculpt();
            spine.Tube(new[] { new Vector3(0f, -R * 0.34f, 0.2f), new Vector3(0f, R * 0.02f, 0f), new Vector3(0f, R * 0.3f, 0.1f) }, new[] { 0.3f, 0.26f, 0.32f }, 7);
            for (int i = 0; i < 6; i++)
            {
                float y = R * (-0.26f + 0.085f * i), w = R * (0.075f + 0.006f * Mathf.Abs(i - 2));
                spine.Lathe(new[] { new Vector2(0f, 0.2f), new Vector2(w, 0.12f), new Vector2(w * 1.15f, 0f), new Vector2(w, -0.12f), new Vector2(0f, -0.2f) }, 9, new Vector3(0f, y, 0f), Quaternion.identity);
                for (int s = -1; s <= 1; s += 2) spine.Tube(new[] { new Vector3(s * w, y, 0f), new Vector3(s * (w + R * 0.06f), y + 0.12f, -0.15f), new Vector3(s * (w + R * 0.1f), y - 0.15f, -0.3f) }, new[] { 0.13f, 0.09f, 0f }, 4);
                discs.Box(new Vector3(0f, y + R * 0.042f, -0.12f), new Vector3(w * 1.3f, 0.06f, w * 1.2f));
            }
            Forms.Put(tiers[2], "Spine", spine, iron);
            Light(2, tiers[2], discs, Glow, 1f);

            BuildChest(pale, slate, iron, bone);
            BuildHead(pale, bone);

            // The arm that has nothing to hold: thin, too long, four talons at the end of it.
            idle = Joint(tiers[3], "Idle Arm", new Vector3(-R * 0.34f, R * 0.56f, 0f));
            Sculpt arm = new Sculpt(), talons = new Sculpt();
            Vector3 e0 = new Vector3(-R * 0.16f, -R * 0.52f, -0.2f), w0 = new Vector3(-R * 0.07f, -R * 1.02f, -0.8f);
            arm.Tube(new[] { Vector3.zero, e0 * 0.5f + new Vector3(-0.15f, 0f, 0f), e0 }, new[] { 0.46f, 0.38f, 0.28f }, 7).Lump(e0, Vector3.one * 0.5f, Quaternion.identity, 0.08f, 8, 5).Tube(new[] { e0, Vector3.Lerp(e0, w0, 0.3f), w0 }, new[] { 0.28f, 0.42f, 0.2f }, 7);
            arm.Tube(new[] { new Vector3(-0.42f, -0.35f, 0.1f), e0 + new Vector3(-0.35f, 0.5f, 0.1f) }, new[] { 0.08f, 0.08f }, 5);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.3f;
                talons.Tube(new[] { w0, w0 + new Vector3(x * 1.3f, -R * 0.09f, -0.25f), w0 + new Vector3(x * 1.5f, -R * 0.19f, -0.3f), w0 + new Vector3(x * 0.8f, -R * 0.29f, -0.75f) }, new[] { 0.2f, 0.18f, 0.12f, 0f }, 5);
            }
            Forms.Put(idle, "Arm", arm, pale);
            Forms.Put(idle, "Talons", talons, bone);

            // The crank: a great toothed wheel on a broken axle.
            crank = Joint(Hull, "Crank", Hub);
            wheel = Joint(crank, "Wheel", Vector3.zero);
            Sculpt rim = new Sculpt(), studs = new Sculpt(), hub = new Sculpt();
            for (int i = 0; i < 20; i++)
            {
                float a = i * Tunnel.TwoPi / 20f, b = (i + 1) * Tunnel.TwoPi / 20f, m = (a + b) * 0.5f;
                Vector3 I(float t, float z) => Forge.Polar(t, R * 0.225f, z);
                Vector3 O(float t, float z) => Forge.Polar(t, R * 0.29f, z);
                rim.Face(I(a, -0.3f), O(a, -0.25f), O(b, -0.25f), I(b, -0.3f), Vector3.back).Face(O(a, -0.25f), O(b, -0.25f), O(b, 0.25f), O(a, 0.25f), Forge.Polar(m, 1f)).Face(I(a, -0.3f), I(b, -0.3f), I(b, 0.25f), I(a, 0.25f), -Forge.Polar(m, 1f));
                rim.Box(Forge.Polar(m, R * 0.312f), new Vector3(R * 0.06f, R * 0.045f, 0.36f), Quaternion.Euler(0f, 0f, m * Mathf.Rad2Deg));
                if (i % 2 == 0) studs.Box(Forge.Polar(m, R * 0.257f, -0.33f), new Vector3(0.12f, 0.12f, 0.1f), Quaternion.Euler(0f, 0f, m * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tunnel.TwoPi / 5f;
                rim.Box(Forge.Polar(a, R * 0.15f), new Vector3(R * 0.19f, R * 0.045f, 0.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            hub.Lathe(new[] { new Vector2(0f, -0.75f), new Vector2(R * 0.05f, -0.7f), new Vector2(R * 0.085f, -0.3f), new Vector2(R * 0.085f, 0.4f), new Vector2(R * 0.045f, 0.7f), new Vector2(R * 0.045f, 2.2f), new Vector2(0f, 2.6f) }, 9, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            Forms.Put(wheel, "Rim", rim, Skins.Of(Surface.Plate, Brass, 1.5f, 0.05f));
            Forms.Put(wheel, "Hub", hub, iron);
            Forms.Put(wheel, "Studs", studs, Look.Glow(Star, 1.3f));
            knob = Forms.Put(wheel, "Handle", new Sculpt().Tube(new[] { new Vector3(R * 0.26f, 0f, -0.2f), new Vector3(R * 0.26f, 0f, -1.5f) }, new[] { 0.17f, 0.2f }, 7), Look.Lit(new Color(0.5f, 0.42f, 0.36f), 0.1f));
            upper = Piston(pale, 5);
            fore = Piston(iron, 3);
            hand = Joint(Hull, "Hand", Vector3.zero);
            Sculpt fist = new Sculpt().Lump(new Vector3(0f, 0f, 0.1f), new Vector3(0.4f, 0.36f, 0.36f), Quaternion.identity, 0.08f, 8, 5);
            for (int i = 0; i < 4; i++)
            {
                float y = (i - 1.5f) * 0.2f;
                fist.Tube(new[] { new Vector3(0.2f, y, 0f), new Vector3(0.36f, y, -0.5f), new Vector3(0.05f, y, -0.8f), new Vector3(-0.26f, y, -0.62f) }, new[] { 0.12f, 0.11f, 0.09f, 0f }, 5);
            }
            Forms.Put(hand, "Fist", fist, bone);
            for (int i = 0; i < Sparks; i++) sparks[i] = MeshKit.Child(Hull, "Spark", MeshKit.Octa(0.05f, 0.42f, 0.05f), Look.Glow(i % 3 == 0 ? Glow : Spark, 1.5f), Vector3.zero, Vector3.zero).transform;
            Heart("Light", 100, Star, R * 0.13f, -1.4f);
            Guard(away = new Timed(3.3f), Core);
            Pose(0f);
        }

        /// <summary>The chest: ribs of plate round a hollow with two shutters over it, a wide yoke of shoulders, and the blades folded behind.</summary>
        void BuildChest(Material pale, Material slate, Material iron, Material bone)
        {
            Sculpt ribs = new Sculpt(), yoke = new Sculpt(), fins = new Sculpt(), vents = new Sculpt(), back = new Sculpt();
            back.Box(new Vector3(0f, R * 0.4f, 0.75f), new Vector3(R * 0.36f, R * 0.4f, 0.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 4; k++)
                {
                    float y = R * (0.5f - 0.085f * k), w = R * (0.25f - 0.026f * k);
                    ribs.Tube(new[] { new Vector3(s * R * 0.05f, y + 0.1f, 0.6f), new Vector3(s * w, y, 0.2f), new Vector3(s * w * 0.98f, y - 0.2f, -0.6f), new Vector3(s * R * 0.14f, y - 0.4f, -1.15f) }, new[] { 0.22f, 0.27f, 0.22f, 0.1f }, 5);
                }
                yoke.Tube(new[] { new Vector3(0f, R * 0.62f, 0.2f), new Vector3(s * R * 0.2f, R * 0.64f, 0.1f), new Vector3(s * R * 0.4f, R * 0.57f, 0f) }, new[] { 0.5f, 0.72f, 0.55f }, 8);
                yoke.Lump(new Vector3(s * R * 0.35f, R * 0.61f, -0.1f), new Vector3(R * 0.16f, R * 0.14f, 1.2f), Quaternion.Euler(0f, 0f, s * -20f), 0.07f, 9, 5);
                // Broken stumps of plate stood up off the shoulders: what it welded with, once.
                for (int k = 0; k < 4; k++)
                {
                    Vector3 root = new Vector3(s * R * (0.23f + 0.065f * k), R * (0.66f - 0.012f * k), 0.1f), o = new Vector3(s * (0.16f + 0.16f * k), 1f - 0.16f * k, 0.1f).normalized;
                    float len = R * (0.3f - 0.03f * k + 0.09f * Forms.Hash(k, s + 4));
                    fins.Sheet(root + new Vector3(-s * 0.2f, 0f, 0f), root + new Vector3(s * 0.22f, 0f, 0f), root + o * len, root + o * len * 0.93f + new Vector3(-s * 0.12f, 0f, 0f)).Tube(new[] { root + Vector3.back * 0.1f, root + o * len * 0.8f }, new[] { 0.12f, 0f }, 4);
                }
                vents.Box(new Vector3(s * R * 0.35f, R * 0.63f, -1.02f), new Vector3(0.75f, 0.09f, 0.1f), Quaternion.Euler(0f, 0f, s * -20f)).Box(new Vector3(s * R * 0.33f, R * 0.585f, -1.02f), new Vector3(0.6f, 0.07f, 0.1f), Quaternion.Euler(0f, 0f, s * -20f));
                int i = (s + 1) / 2;
                doors[i] = Joint(tiers[3], "Shutter", new Vector3(0f, R * 0.34f, -1.65f));
                Vector3 a = new Vector3(s * 0.03f, R * 0.17f, 0f), b = new Vector3(s * R * 0.15f, R * 0.1f, 0.25f), c = new Vector3(s * R * 0.13f, -R * 0.1f, 0.25f), d = new Vector3(s * 0.03f, -R * 0.2f, 0f), z = Vector3.forward * 0.3f;
                Forms.Put(doors[i], "Shutter", new Sculpt().Sheet(a, b, c, d).Sheet(a, b, b + z, a + z).Sheet(b, c, c + z, b + z).Sheet(c, d, d + z, c + z).Sheet(d, a, a + z, d + z), slate);
                blades[i] = Joint(tiers[3], "Blade", new Vector3(s * R * 0.2f, R * 0.56f, 0.9f));
                var blade = new Sculpt();
                Vector3 elbow = new Vector3(s * R * 0.42f, R * 0.42f, 0.2f), tip = new Vector3(s * R * 0.95f, -R * 0.42f, -0.9f);
                blade.Tube(new[] { Vector3.zero, elbow * 0.6f, elbow }, new[] { 0.5f, 0.42f, 0.34f }, 6).Lump(elbow, Vector3.one * 0.62f, Quaternion.identity, 0.08f, 7, 4);
                blade.Tube(new[] { elbow, Vector3.Lerp(elbow, tip, 0.3f) + new Vector3(s * R * 0.1f, 0f, 0f), Vector3.Lerp(elbow, tip, 0.7f) + new Vector3(s * R * 0.05f, 0f, 0f), tip }, new[] { 0.3f, 0.8f, 0.5f, 0f }, 5, 0.35f);
                Forms.Put(blades[i], "Blade", blade, bone);
            }
            Forms.Put(tiers[3], "Back", back, slate);
            Forms.Put(tiers[3], "Ribs", ribs, pale);
            Forms.Put(tiers[3], "Yoke", yoke, pale);
            Forms.Put(tiers[3], "Fins", fins, iron);
            Light(3, tiers[3], vents, Spark, 1.8f);
        }

        /// <summary>No face: a tall blade of a helm, split down the front, and a broken fan of aerials behind it.</summary>
        void BuildHead(Material pale, Material bone)
        {
            Forms.Put(tiers[4], "Neck", new Sculpt().Tube(new[] { new Vector3(0f, R * 0.58f, 0f), new Vector3(0f, R * 0.8f, -0.25f), new Vector3(0f, R * 0.96f, 0f) }, new[] { 0.3f, 0.17f, 0.2f }, 7), pale);
            head = Joint(tiers[4], "Head", new Vector3(0f, R * 1.06f, 0f));
            head.localScale = new Vector3(1.35f, 1.55f, 1.6f);
            Sculpt helm = new Sculpt(), aerials = new Sculpt();
            Vector3 crown = new Vector3(0f, R * 0.3f, 0.1f), chin = new Vector3(0f, -R * 0.2f, -0.5f), ridge = new Vector3(0f, R * 0.02f, -0.95f), nape = new Vector3(0f, R * 0.02f, 0.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 g = Vector3.right * s * 0.035f, temple = new Vector3(s * R * 0.115f, R * 0.09f, -0.05f), jaw = new Vector3(s * R * 0.07f, -R * 0.1f, -0.2f), o = new Vector3(s, 0f, -1f), p = new Vector3(s, 0f, 1f);
                helm.Face(crown + g, temple, ridge + g, ridge + g, o + Vector3.up).Face(temple, jaw, ridge + g, ridge + g, o).Face(jaw, chin + g, ridge + g, ridge + g, o + Vector3.down);
                helm.Face(crown, temple, nape, nape, p + Vector3.up).Face(temple, jaw, nape, nape, p).Face(jaw, chin, nape, nape, p + Vector3.down);
                for (int k = 0; k < 4; k++)
                {
                    float a = (74f - 21f * k) * Mathf.Deg2Rad, len = R * (0.42f - 0.05f * k) * (s > 0 && k == 1 ? 0.55f : 1f);
                    Vector3 d = new Vector3(s * Mathf.Cos(a), Mathf.Sin(a), 0f), root = d * R * 0.1f + new Vector3(0f, 0f, 0.45f);
                    aerials.Tube(new[] { root, root + d * len * 0.5f, root + d * len + new Vector3(0f, 0f, 0.3f) }, new[] { 0.1f, 0.06f, 0f }, 4);
                }
            }
            Forms.Put(head, "Helm", helm, bone);
            Forms.Put(head, "Aerials", aerials, pale);
            Light(4, head, new Sculpt().Beam(crown + new Vector3(0f, -0.25f, -0.05f), ridge + Vector3.forward * 0.07f, 0.07f).Beam(ridge + Vector3.forward * 0.07f, chin + new Vector3(0f, 0.1f, 0.03f), 0.07f), Glow, 1.6f);
        }

        /// <summary>A length of arm, one unit along z: a sleeve with collars, and the rod that runs in it.</summary>
        Transform Piston(Material m, int collars)
        {
            var s = new Sculpt().Tube(new[] { new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, -0.32f), new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 0.5f) }, new[] { 0.62f, 1f, 0.8f, 0.5f }, 8);
            for (int i = 0; i < collars; i++) s.Tube(new[] { new Vector3(0f, 0f, -0.3f + i * 0.12f), new Vector3(0f, 0f, -0.26f + i * 0.12f) }, new[] { 1.25f, 1.25f }, 8);
            s.Tube(new[] { new Vector3(0f, 1.15f, -0.4f), new Vector3(0f, 1.15f, 0.36f) }, new[] { 0.3f, 0.3f }, 5);
            return Forms.Put(Hull, "Arm", s, m);
        }

        static void Span(Transform t, Vector3 a, Vector3 b, float wide)
        {
            t.localPosition = (a + b) * 0.5f;
            if ((b - a).sqrMagnitude > 0.0001f) t.localRotation = Quaternion.LookRotation(b - a);
            t.localScale = new Vector3(wide, wide, (b - a).magnitude);
        }

        // In, out, in by two: +1 brings the next gate through the ring, -1 takes the last one back out again.
        static readonly int[][] Windings = { new[] { 1, -1, 1, 1 }, new[] { 1, 1, -1, 1, 1 }, new[] { 1, -1, 1, 1, -1, 1 } };

        protected override IEnumerator Round()
        {
            int[] moves = Windings[Halved ? Random.Range(1, 3) : Random.Range(0, 2)];
            gates = WoundGates.Create(G.HazardRoot, G.Player.Angle, moves, Halved ? 1.15f : 1.35f, Halved ? 0.42f : 0f, Marks, Hot);
            G.AddHazard(gates);
            yield return Until(gates);
            gates = null;
            // It lets go, and looks behind it.
            away.Show(3.4f);
            AudioHub.I.Play(Sfx.Ping, 0.6f, 0.5f);
            yield return Wait(1.3f);
            if (Halved) StartCoroutine(Bunched(9));
            yield return Wait(2.4f);
            yield return Bunched(Halved ? 9 : 7);
            yield return Wait(1.2f);
        }

        /// <summary>Shots let go one after another that crowd together on the way, and all arrive at once.</summary>
        IEnumerator Bunched(int count)
        {
            float at = G.Player.Angle, all = 2.3f, every = 0.15f, step = 0.21f, side = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                Vector3 from = CentrePos + new Vector3(R * 0.6f, 0f, -2f);
                float left = all - i * every;
                G.Shots.FireEnemy(from, at + side * step * (i - (count - 1) * 0.5f), (from.magnitude + 2f) / left, 1.2f);
                AudioHub.I.Play(Sfx.Flick, 0.4f, 0.7f + 0.08f * i);
                yield return Wait(every);
            }
        }

        protected override void OnHalved()
        {
            foreach (Transform s in sparks) s.GetComponent<MeshRenderer>().sharedMaterial = Look.Glow(Hot, 1.6f);
            for (int i = 0; i < Tiers; i++) foreach (MeshRenderer l in lights[i]) l.sharedMaterial = Look.Glow(Hot, 1.7f);
            unfolded = 0.001f;
            Breakup.I.Scatter(tiers[1], CentrePos, Vector3.down * 2f, 0.9f, 1.4f, 0.4f, 12);
        }

        protected override IEnumerator HalfTime()
        {
            // It winds itself: out to where you can hardly see it, and then it is right there.
            Warn();
            loose = 9f;
            yield return Glide(0.9f, 0f, 0f, 62f);
            yield return Wait(0.45f);
            loose = -30f;
            AudioHub.I.Play(Sfx.BigBoom, 0.7f, 1.3f);
            yield return Glide(0.28f, 0f, 0f, 9f);
            Juice.I.Shake(0.5f);
            loose = 0f;
            yield return Wait(0.5f);
            yield return Home(0.9f);
        }

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, Mathf.Abs(CurrentZ - Z));
            if (State == St.Dying) return;
            CoreOpen = away.Open(Core);
            look = Mathf.MoveTowards(look, CoreOpen ? 1f : 0f, dt * 3f);
            grip = 1f - Tunnel.EaseInOut(look);
            float winding = gates != null ? gates.Winding : 0f;
            turn -= (winding * 9f + loose + (gates == null ? 0.4f * grip : 0f)) * dt;
            if (gates != null && State == St.Fight) CurrentZ = Z - 1.4f * winding;        // even it is a little nearer, or further
            float e = Tunnel.EaseInOut(look);
            figure.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(Time.time * 0.7f) + 5f * winding - 6f * e);
            head.localRotation = Quaternion.Euler(-12f * e, 105f * e, 16f * e);
            head.localPosition = new Vector3(-R * 0.09f * e, R * 1.06f, 0.2f * e);
            idle.localRotation = Quaternion.Euler(0f, 0f, -42f * e + 3f * Mathf.Sin(Time.time));
            wheel.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            Core.T.localPosition = new Vector3(0f, R * 0.34f, -1.3f);
            if (unfolded > 0f) unfolded = Mathf.MoveTowards(unfolded, 1f, dt * 1.3f);
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, f = Tunnel.EaseInOut(unfolded);
                doors[i].localPosition = new Vector3(s * R * 0.15f * e, R * 0.34f, -1.65f + 0.35f * e);
                doors[i].localRotation = Quaternion.Euler(0f, s * -48f * e, 0f);
                blades[i].localRotation = Quaternion.Euler(0f, 0f, s * (Mathf.Lerp(-52f, 6f, f) + 5f * winding + 2f * Mathf.Sin(Time.time * 1.3f + i)));
                blades[i].localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, f);
            }
            Arm();
            Fall(dt);
        }

        void Arm()
        {
            Vector3 shoulder = figure.localRotation * new Vector3(R * 0.49f, R * 0.58f, 0f);
            Vector3 on = Hub + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * R * 0.26f + new Vector3(0f, 0f, -1.1f);
            Vector3 off = shoulder + new Vector3(R * 0.42f, R * 0.18f, -1f);
            Vector3 to = Vector3.Lerp(off, on, grip), mid = (shoulder + to) * 0.5f;
            Vector3 elbow = mid + new Vector3(R * 0.2f, R * 0.2f, -0.3f);
            Span(upper, shoulder, elbow, 0.46f);
            Span(fore, elbow, to, 0.36f);
            hand.localPosition = to;
            hand.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(turn));
        }

        float fell;
        /// <summary>The sparks: they run off its shoulders and down, drawn in and out as it winds.</summary>
        void Fall(float dt)
        {
            fell += dt * (0.32f + (gates != null ? 0.9f * gates.Winding : 0f));
            for (int i = 0; i < Sparks; i++)
            {
                float u = Mathf.Repeat(fell + i * 0.618f, 1f), side = i % 2 * 2f - 1f, x = Mathf.Repeat(i * 0.3819f, 1f);
                // From the two shoulders, spreading as they drop.
                sparks[i].localPosition = new Vector3(side * R * (0.24f + 0.2f * x + 0.16f * u) + 0.25f * Mathf.Sin(u * 9f + i), R * Mathf.Lerp(0.62f, -1.35f, u * u * 0.6f + u * 0.4f), -0.6f + 1.4f * Mathf.Cos(i * 1.7f));
                sparks[i].localRotation = Quaternion.Euler(0f, 0f, side * 12f * u);
                sparks[i].localScale = Vector3.one * Mathf.Sin(Mathf.Clamp01(u * 1.02f) * Mathf.PI) * (0.6f + 0.6f * x);
            }
        }

        /// <summary>It takes the handle off the crank and holds it out to you, and the wheel runs away without it and bursts. Then it goes
        /// dark, from the feet up; and dark, there is nothing to hold it together, and it comes down the same way.</summary>
        protected override IEnumerator Die()
        {
            CoreOpen = false;
            Core.T.gameObject.SetActive(false);
            float look0 = look, turn0 = turn;
            // The hand finds the handle again, and the wheel comes to rest.
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 0.9f);
                look = Mathf.Lerp(look0, 0f, e); grip = 1f - look;
                head.localRotation = Quaternion.Euler(-12f * look + 10f * e, 105f * look, 16f * look);
                turn = Mathf.Lerp(turn0, turn0 - 0.6f, e);
                wheel.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
                Arm();
                Fall(Time.deltaTime);
                yield return null;
            }
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            Transform handle = NewNode("Handle");
            handle.position = hand.position;
            Forms.Put(handle, "Grip", new Sculpt().Tube(new[] { new Vector3(0f, 0f, -0.8f), new Vector3(0f, 0f, -0.6f), new Vector3(0f, 0f, 0.7f), new Vector3(0f, 0f, 0.8f) }, new[] { 0.2f, 0.27f, 0.23f, 0.3f }, 8).Tube(new[] { new Vector3(0f, 0f, 0.8f), new Vector3(0f, 0f, 1.5f) }, new[] { 0.13f, 0.1f }, 6), Skins.Of(Surface.Plate, Brass * 1.4f, 0.8f, 0.2f));
            knob.gameObject.SetActive(false);
            Vector3 shoulder = figure.localRotation * new Vector3(R * 0.49f, R * 0.58f, 0f), hand0 = hand.localPosition;
            float run = 0f;
            bool burst = false;
            for (float t = 0f; t < 2.1f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 1.3f);
                Vector3 to = Vector3.Lerp(hand0, new Vector3(R * 0.12f, R * 0.05f, -5f), e), elbow = (shoulder + to) * 0.5f + new Vector3(R * 0.12f, -R * 0.05f, 0f);
                Span(upper, shoulder, elbow, 0.46f); Span(fore, elbow, to, 0.36f);
                hand.localPosition = to;
                handle.position = Hull.TransformPoint(to + new Vector3(0f, 0f, -0.75f));
                handle.rotation = Quaternion.Euler(0f, 90f * e, 25f * e);
                run += Time.deltaTime * 14f * t;
                if (!burst) wheel.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg + run * 60f);
                if (!burst && t > 1.25f)
                {
                    burst = true;
                    Vfx.I.Fireball(crank.position, 2.4f, Star);
                    Breakup.I.Wreck(crank, crank.position, Vector3.right * 3f, 2f, 1.9f, 0.5f, 34);
                    AudioHub.I.Play(Sfx.BigBoom, 0.8f, 1f);
                    Juice.I.Shake(0.45f);
                }
                Fall(Time.deltaTime);
                yield return null;
            }
            // Dark, from the feet up.
            Material off = Look.Lit(new Color(0.03f, 0.035f, 0.05f)), dull = Skins.Of(Surface.Plate, new Color(0.07f, 0.075f, 0.1f), 2f, 0f);
            for (int i = 0; i < Tiers; i++)
            {
                foreach (MeshRenderer r in tiers[i].GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = lights[i].Contains(r) ? off : dull;
                foreach (Transform s in sparks) if (s.localPosition.y < R * (-0.7f + 0.4f * i)) s.gameObject.SetActive(false);
                AudioHub.I.Play(Sfx.Flick, 0.8f, 0.6f - 0.07f * i);
                yield return Wait(0.24f);
            }
            foreach (Transform s in sparks) s.gameObject.SetActive(false);
            yield return Wait(0.45f);
            // And down, the same way.
            for (int i = 0; i < Tiers - 1; i++)
            {
                Vector3 at = CentrePos + new Vector3(0f, R * (-0.8f + 0.4f * i), -1f);
                Vfx.I.Fireball(at, 1.7f + 0.35f * i, Star);
                Vfx.I.Fireball(at + (Vector3)Random.insideUnitCircle * R * 0.3f, 1.1f, Hot);
                if (i == 3)
                {
                    foreach (Transform a in new[] { upper, fore, hand, handle }) Breakup.I.Wreck(a, CentrePos, Vector3.down * 3f, 1.5f, 1.8f, 0.4f, 6);
                }
                Breakup.I.Wreck(tiers[i], CentrePos, Vector3.down * 5f, 1.6f, 2f, 0.55f, 34);
                AudioHub.I.Play(i == 3 ? Sfx.BigBoom : Sfx.Boom, 0.9f, 0.9f - 0.1f * i);
                Juice.I.Shake(0.3f + 0.12f * i);
                yield return Wait(0.3f);
            }
            Juice.I.Flash(Star, 0.3f);
        }
    }

    /// <summary>
    /// The Gatekeeper's gates: heavy solid rings marked off for measuring, each with one way through, hung one behind another
    /// down the lane. They don't fly; it winds the lane, and one comes in through the ring, or the last one goes back out. The
    /// next to move burns before it does. Where everything will be is settled from the start.
    /// </summary>
    public sealed class WoundGates : Hazard
    {
        sealed class Ring { public Transform T; public float Gap; public MeshRenderer[] Edges; public MeshRenderer Rule; }
        const float Apart = 11f, Arrive = 1.7f, Inner = 0.6f, Outer = 1.28f, GapHalf = 0.5f, Swing = 0.42f, Leave = 1.3f, Deep = 0.75f;
        readonly List<Ring> rings = new List<Ring>();
        int[] moves;
        float every, drift, age, end;
        int moved;
        Color hot;

        /// <summary>-1 to 1: how hard it is winding now, out or in; it swings the other way a little first.</summary>
        public float Winding { get; private set; }

        public static WoundGates Create(Transform parent, float ship, int[] moves, float every, float drift, Color pale, Color hot)
        {
            var go = new GameObject("Wound Gates");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<WoundGates>();
            g.moves = moves; g.every = every; g.drift = drift; g.hot = hot;
            g.end = Arrive + moves.Length * every + 0.35f;
            int most = 0, at = 0;
            foreach (int m in moves) { at += m; most = Mathf.Max(most, at); }
            float gap = ship, way = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i <= most; i++)
            {
                gap += way * (1.35f + 0.5f * (i % 2));
                if (i % 2 == 1) way = -way;
                g.rings.Add(Build(go.transform, gap, i, pale, hot));
            }
            AudioHub.I.Play(Sfx.Warning, 0.5f, 0.7f);
            g.Draw();
            return g;
        }

        static readonly Color Slate = new Color(0.17f, 0.21f, 0.34f);

        static Ring Build(Transform on, float gap, int number, Color pale, Color hot)
        {
            Transform t = new GameObject("Gate").transform;
            t.SetParent(on, false);
            var edges = new List<MeshRenderer>();
            float from = GapHalf, sweep = Tunnel.TwoPi - GapHalf * 2f;
            Material mark = Look.Lit(pale * 0.8f, 0.45f), edge = Look.Glow(hot, 2.4f);
            MeshRenderer rule = MeshKit.Child(t, "Rule", MeshKit.Arc(Inner, Outer, from, sweep, 40, 0.12f), Skins.Grown(Surface.Plate, Slate, 0.62f, 0.12f, pale * 0.5f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            // Marked off for measuring, a long stroke every fifth; buttresses across it, and hooked teeth either side of the way through.
            Sculpt marks = new Sculpt(), ribs = new Sculpt();
            for (int i = 1; i < 40; i++)
            {
                float a = from + sweep * i / 40f, len = i % 5 == 0 ? 0.2f : 0.09f, r = Outer - 0.05f - len * 0.5f;
                marks.Box(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.07f), new Vector3(len, 0.016f, 0.03f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                if (i % 5 == 0) ribs.Box(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.82f + new Vector3(0f, 0f, -0.07f), new Vector3(0.4f, 0.07f, 0.09f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
            }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    float r = 0.7f + 0.16f * k, a = GapHalf * s;
                    Vector3 root = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r, inward = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * s;
                    ribs.Tube(new[] { root - inward * 0.05f, root + inward * 0.03f }, new[] { 0.035f, 0f }, 4);
                }
            Forms.Put(t, "Marks", marks, mark);
            Forms.Put(t, "Ribs", ribs, Skins.Grown(Surface.Plate, Slate * 1.3f, 0.4f, 0.1f));
            foreach (float r in new[] { Inner, Outer }) edges.Add(MeshKit.Child(t, "Rim", MeshKit.Arc(r - 0.018f, r + 0.018f, from, sweep, 40, 0.06f), edge, new Vector3(0f, 0f, -0.06f), Vector3.zero).GetComponent<MeshRenderer>());
            for (int s = -1; s <= 1; s += 2)
            {
                float a = GapHalf * s, r = (Inner + Outer) * 0.5f;
                edges.Add(MeshKit.Child(t, "Post", MeshKit.Box(new Vector3(Outer - Inner, 0.05f, 0.16f)), edge, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.03f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)).GetComponent<MeshRenderer>());
            }
            return new Ring { T = t, Gap = gap, Edges = edges.ToArray(), Rule = rule };
        }

        /// <summary>How many gates have been wound in by then.</summary>
        float Wound(float at)
        {
            float w = 0f;
            for (int i = 0; i < moves.Length; i++) w += moves[i] * Tunnel.EaseInOut((at - (Arrive + (i + 1) * every - Swing)) / Swing);
            return w;
        }

        float ZAt(int i, float at)
        {
            float z = (i + 0.5f - Wound(at)) * Apart, inFrom = 1f - Tunnel.EaseOut(at / Arrive), gone = Mathf.Max(0f, at - end) / Leave;
            z += 135f * inFrom * inFrom;
            // Done with: those that are through go on past, the rest are wound right out.
            return at <= end ? z : z < 0f ? z - 26f * gone : z + 140f * gone * gone;
        }

        float GapAt(int i, float at) => rings[i].Gap + drift * (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(at * 0.9f);

        bool Blocks(int i, float at, Vector2 p, float hull)
        {
            float r = p.magnitude;
            if (r < Inner - hull || r > Outer + hull) return false;
            return Mathf.Abs(Tunnel.Delta(GapAt(i, at), Mathf.Atan2(p.y, p.x))) > GapHalf - Mathf.Atan(hull * 0.8f / Mathf.Max(0.1f, r));
        }

        public override void Tick(float dt, Game game)
        {
            float was = age;
            age += dt;
            PlayerShip ship = game.Player;
            if (ship.Alive)
                for (int i = 0; i < rings.Count; i++)
                {
                    float a = ZAt(i, was) - ship.Position.z, b = ZAt(i, age) - ship.Position.z;
                    if (Mathf.Min(a, b) > Deep || Mathf.Max(a, b) < -Deep) continue;
                    if (Blocks(i, age, (Vector2)ship.Position / Tunnel.RingRadius, HullHalf / Tunnel.RingRadius)) { game.PlayerCrash(); break; }
                }
            // Its arm: a draw back, then the pull.
            Winding = 0f;
            for (int i = 0; i < moves.Length; i++)
            {
                float t = age - (Arrive + (i + 1) * every - Swing);
                if (t > -0.35f && t < 0f) Winding = -0.25f * moves[i] * Mathf.Sin((t + 0.35f) / 0.35f * Mathf.PI);
                else if (t >= 0f && t < Swing) Winding = moves[i] * Mathf.Sin(t / Swing * Mathf.PI);
                if (t >= 0f && moved == i)
                {
                    moved++;
                    AudioHub.I.Play(Sfx.WallPass, 0.9f, moves[i] > 0 ? 0.8f : 1.25f);
                    Juice.I.Kick(moves[i] > 0 ? 7f : -7f);
                    Juice.I.Shake(0.12f);
                }
            }
            Draw();
            if (age > end + Leave) Remove();
        }

        /// <summary>The gate that the next winding will take through the ring; -1 when it is done.</summary>
        int Next(float at)
        {
            int k = Mathf.Clamp(Mathf.FloorToInt((at - Arrive) / every), 0, moves.Length);
            if (k >= moves.Length) return -1;
            int w = 0;
            for (int i = 0; i < k; i++) w += moves[i];
            return moves[k] > 0 ? w : w - 1;
        }

        void Draw()
        {
            int next = Next(age);
            float beat = Mathf.Repeat(Mathf.Max(0f, age - Arrive) / every, 1f), flash = 0.65f + 0.35f * Mathf.Sin(beat * beat * 40f);
            for (int i = 0; i < rings.Count; i++)
            {
                float z = ZAt(i, age);
                Ring r = rings[i];
                r.T.position = new Vector3(0f, 0f, z);
                r.T.localScale = Vector3.one * Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
                r.T.localRotation = Quaternion.Euler(0f, 0f, GapAt(i, age) * Mathf.Rad2Deg);
                float bright = (i == next ? 2.6f * flash : 0.55f) * PassDim(z);
                // One that has gone through hangs dim behind you, so it doesn't fill the view.
                float near = Mathf.Lerp(0.28f, 1f, Mathf.Clamp01((z + 5f) / 5f));
                Look.Fade(r.Rule, Slate * near, Slate * (0.12f * near), 0.999f);
                foreach (MeshRenderer m in r.Edges) Look.Fade(m, hot * bright, Color.black, 0.999f);
            }
        }

        public override bool Threatens(float angle, float within)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (float t = age; t <= age + within; t += 0.035f)
                for (int i = 0; i < rings.Count; i++)
                    if (Mathf.Abs(ZAt(i, t)) < Deep + 0.4f && Blocks(i, t, p, HullHalf / Tunnel.RingRadius + 0.02f)) return true;
            return false;
        }

        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game)
        {
            var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int i = 0; i < rings.Count; i++)
            {
                float at = ZAt(i, age);
                if (prevZ > at || z < at || !Blocks(i, age, p, 0.01f)) continue;
                Effects.I.Sparks(Tunnel.Point(angle, at), hot, 2);
                return true;
            }
            return false;
        }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
