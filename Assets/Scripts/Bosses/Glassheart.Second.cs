using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Glassheart sown (RSG-T313). The ball bursts, its eight arms are flung out to the rim of the dark, root there by the wrong end, and grow
    /// inward: a wheel of crystal spokes that turns slowly, and in it, small and bare, the heart, going from cell to cell. It roots
    /// itself to a spoke to feed, behind shut jaws, and then the knot on that spoke is alight: shoot it out and the spoke goes, and the
    /// heart hangs stunned. It shines through its cells onto the ring, and sets crystal growing in from the rim.
    /// </summary>
    public sealed partial class Glassheart
    {
        const float RootOut = 10.4f, Cell = 4.25f, Small = 0.56f;
        static readonly Color Fed = new Color(1f, 0.45f, 0.75f);

        /// <summary>Only the knot it feeds from.</summary>
        sealed class Feeding : Lock { public Part Now; public override bool Open(Part p) => p == Now && p.Alive; }
        /// <summary>The bare heart: while its jaws are off the seed.</summary>
        sealed class Jaws : Lock { public Glassheart Of; public override bool Open(Part p) => Of.bared > 0f; }

        readonly Part[] knots = new Part[Arms];
        readonly Transform[] growth = new Transform[Arms];
        readonly float[] rooted = new float[Arms], grown = new float[Arms], flash = new float[Arms];
        readonly Vector3[] armFrom = new Vector3[Arms];
        readonly Quaternion[] armTurn = new Quaternion[Arms];
        Transform grove;
        PaidLine feed;
        Feeding feeding;
        float groveAt, groveRate, shrunk, bared, fedBy, stun, bright, duck;
        int cellNow, spokeFed = -1;
        bool sown, moving;

        public override bool HasSecond => true;
        protected override int SecondCore => 78;
        protected override float SecondUptime => 0.46f;

        void BuildGrove()
        {
            grove = NewNode("Grove");
            for (int i = 0; i < Arms; i++)
            {
                // What grows on the arm once it has rooted: long crystals on past the claw, blades down both its edges, and a root mass behind it.
                Transform t = growth[i] = Smith.Node(arm[i], "Growth");
                Sculpt pale = new Sculpt(), deep = new Sculpt();
                for (int k = 0; k < 9; k++)
                {
                    float h = Forms.Hash(k, i + 20), x = 0.4f + 0.72f * k, e = k % 2 == 0 ? 1f : -1f;
                    (k % 3 == 0 ? pale : deep).Spar(new Vector3(x, e * 0.12f, 0.1f), new Vector3(x + 0.9f + 0.7f * h, e * (0.7f + 0.75f * h), -0.5f + 0.5f * Forms.Hash(k, 4)), 0.2f + 0.1f * h, k + i * 5);
                }
                for (int k = 0; k < 5; k++) { float a = k * 1.256f + i; deep.Spar(new Vector3(0.3f, 0f, 0f), new Vector3(-1.6f - 0.5f * Forms.Hash(k, i), Mathf.Cos(a) * 1.7f, Mathf.Sin(a) * 1.3f), 0.42f, k + 40); }
                Forms.Put(t, "Pale Growth", pale, Crystal(new Color(0.55f, 0.42f, 0.85f), 0.4f));
                Forms.Put(t, "Deep Growth", deep, Crystal(Flesh));
                t.gameObject.SetActive(false);

                Part p = knots[i] = WeakPoint("Knot " + (i + 1), 0f, 0.26f, 9, Fed, 1f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, joint[i, 1].T);
                var bud = new Sculpt();
                for (int k = 0; k < 7; k++) { float a = k * 0.898f; bud.Spar(new Vector3(-0.1f, 0f, -0.1f), new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, -0.75f - 0.35f * Forms.Hash(k, i)), 0.3f, k + i); }
                Lamp(p.T, bud.Done("glassheart knot"), Vector3.zero);
                p.T.gameObject.SetActive(false);
            }
            var cord = new Transform[9];
            for (int k = 0; k < cord.Length; k++)
            {
                cord[k] = NewNode("Feeding cord");
                Forms.Put(cord[k], "Cord", new Sculpt().Spar(new Vector3(0f, 0f, -0.42f), new Vector3(0f, 0f, 0.5f), 0.2f - 0.008f * k, k), Look.Glow(Fed, 1.4f));
            }
            feed = new PaidLine(cord, 0.62f);
            feed.Hide();
            Guard(feeding = new Feeding(), knots);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Guard(new Jaws { Of = this }, Core);
            want = 1f;
            walls = null;
            turnTo = turn.At;
            groveAt = turn.At;
            // One long note under it, and every plate of the husk that is left cracks off.
            for (int n = 0; n < 5; n++)
            {
                Note(0.4f + 0.09f * n, 0.8f);
                Bones.Jolt(0.5f + 0.2f * n);
                Effects.I.Sparkle(CentrePos + Random.insideUnitSphere * 3f + Vector3.back * 2f, Glow, 10, 1.4f);
                Juice.I.Shake(0.08f + 0.04f * n);
                yield return Wait(0.16f);
            }
            Vfx.I.Fireball(CentrePos, 3f, Glow);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 1.1f);
            Juice.I.Shake(0.7f); Juice.I.Flash(Glow, 0.3f);
            for (int i = 0; i < Arms; i++)
            {
                if (!stripped[i]) foreach (Transform s in husk[i]) Shell(s);
                stripped[i] = true;
                armFrom[i] = arm[i].position - transform.position;
                armTurn[i] = arm[i].rotation;
                arm[i].SetParent(grove, true);
                growth[i].gameObject.SetActive(true);
                growth[i].localScale = Vector3.one * 0.02f;
                whip[i] = 0f;
            }
            Transform trunk = body.T;
            Shell(trunk.Find("Back"));
            sown = true;
            // Out to the rim, end over end, and in by the root; what is left in the middle draws itself small.
            StartCoroutine(Become.Over(1.5f, t => shrunk = Become.Heavy(t, 0.05f, 0.8f)));
            yield return Become.Over(1.35f, t => { for (int i = 0; i < Arms; i++) rooted[i] = Mathf.Pow(Mathf.Clamp01((t - 0.03f * (i * 3 % Arms)) / 0.76f), 1.7f); });
            for (int i = 0; i < Arms; i++)
            {
                int n = i * 3 % Arms;
                Effects.I.Sparkle(arm[n].position, Glow, 10, 1.6f);
                Effects.I.Debris(arm[n].position, Husk * 1.6f, 3, 1.2f);
                AudioHub.I.Play(Sfx.Hit, 0.6f, 0.5f + 0.05f * i);
                Juice.I.Shake(0.1f);
                flash[n] = 1f;
                yield return Wait(0.05f);
            }
            // It grows, from the rim in.
            AudioHub.I.Play(Sfx.Roll, 0.7f, 1.3f);
            for (int i = 0; i < Arms; i++) { knots[i].T.gameObject.SetActive(true); knots[i].T.localScale = Vector3.one * 0.03f; }
            yield return Become.Over(1.1f, t =>
            {
                for (int i = 0; i < Arms; i++)
                {
                    grown[i] = Become.Heavy(t, 0.03f * i, 0.78f + 0.03f * i);
                    knots[i].T.localScale = Vector3.one * Mathf.Max(0.03f, grown[i]);
                }
            });
            cellNow = 6;
            yield return Cross(cellNow, 0.7f);
            bright = 1f;
            Note(1.1f, 0.9f);
            Effects.I.Shock(CentrePos, Glow, 11f, 0.5f);
            yield return Wait(0.4f);
            foreach (Part p in knots) p.Targetable = true;
            groveRate = 0.16f;
        }

        void Shell(Transform s)
        {
            if (s == null || !s.gameObject.activeSelf) return;
            Breakup.I.Wreck(s, s.position, (s.position - CentrePos).normalized * 3f + Vector3.forward * 4f, 1.3f, 1.6f, 0f, 9, 0f);
            s.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- how it moves

        float SpokeAngle(int i) => Tunnel.Wrap(groveAt + i * Eighth);
        float CellAngle(int c) => Tunnel.Wrap(groveAt + (c + 0.5f) * Eighth);

        void PoseSown(float dt)
        {
            float now = FightTime;
            sing = Mathf.MoveTowards(sing, 0f, dt * 1.3f);
            bright = Mathf.MoveTowards(bright, 0f, dt * 0.9f);
            bared -= dt;
            stun = Mathf.MoveTowards(stun, 0f, dt);
            if (State == St.Fight) groveAt = Tunnel.Wrap(groveAt + groveRate * dt);
            if (AllGone && State == St.Fight && !Turning) bared = Mathf.Max(bared, 0.3f);
            if (State == St.Fight) CoreOpen = !Turning && bared > 0f;
            // It goes with its cell.
            if (sown && !moving && !Turning) { BodyAngle = CellAngle(cellNow); BodyOut = Cell / Tunnel.ConeRadius(CurrentZ); }
            transform.position = BodyPos;
            Body.Radius = Mathf.Lerp(R * 0.84f, 1.55f, shrunk);
            grove.SetPositionAndRotation(new Vector3(0f, 0f, CurrentZ), Quaternion.identity);
            backlight.position = new Vector3(0f, 0f, CurrentZ + 6f);

            beast.localScale = Vector3.one * Mathf.Lerp(1f, Small, shrunk);
            beast.localRotation = Forge.Turn((turn.At + (sown ? 0.5f * Mathf.Sin(now * 0.7f) : 0f)) * Mathf.Rad2Deg);
            Core.T.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, shrunk);
            body.Shift = new Vector3(0f, 0f, -2.6f * duck / Small);
            body.Lean = new Vector3(0f, 0f, stun > 0f ? 22f * Mathf.Sin(now * 21f) * Mathf.Clamp01(stun * 0.4f) : 0f);
            float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(now * 2.3f)), 5f);
            blaze.localScale = Vector3.one * (7f + 1.4f * pulse + 7f * bright + 2.5f * sing);
            mane.localScale = Vector3.one * (1f + 0.05f * pulse + 0.12f * bright);
            for (int k = 0; k < jaws.Length; k++) jaws[k].Aim = (bared > 0f ? -44f : 10f) + 4f * Mathf.Sin(now * 3.1f + k * 1.6f) + 8f * sing;

            for (int i = 0; i < Arms; i++)
            {
                if (dead[i] || !sown) continue;
                // Thrown out root first, so that its claw comes to point at the middle.
                float a = SpokeAngle(i), k = rooted[i];
                Vector3 seat = Yard.At(a, RootOut, i % 2 == 0 ? -0.6f : 0.4f);
                Quaternion faces = Forge.Turn(a * Mathf.Rad2Deg + 180f);
                Vector3 off = Vector3.Lerp(transform.position + armFrom[i], grove.position + seat, k);
                arm[i].SetPositionAndRotation(off + Vector3.back * (2f * Mathf.Sin(k * Mathf.PI)), Quaternion.Slerp(armTurn[i], faces, Tunnel.EaseInOut(k * 1.2f)));
                float g = Mathf.Max(0.02f, grown[i]);
                growth[i].localScale = new Vector3(g, Mathf.Lerp(0.3f, 1f, g), Mathf.Lerp(0.3f, 1f, g));
                flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 1.6f);
                bool eaten = i == spokeFed;
                for (int n = 0; n < Links; n++)
                {
                    joint[i, n].Aim = Mathf.Lerp(16f, n == 0 ? 3f : 5f, k) + Mathf.Sin(now * 1.2f - i * 0.8f - n) * 1.6f + (eaten ? 3f * Mathf.Sin(now * 11f + n) : 0f) + 7f * flash[i];
                    MeshRenderer v = vein[i * Links + n];
                    // The light runs down a spoke to the heart as it feeds.
                    bool on = !eaten || Mathf.Repeat(now * 2.2f - n * 0.33f, 1f) < 0.6f;
                    if (v.enabled != on) v.enabled = on;
                }
            }
            fedBy = Mathf.MoveTowards(fedBy, spokeFed >= 0 && !Turning ? 1f : 0f, dt * 2.6f);
            if (spokeFed >= 0 && fedBy > 0.02f && !dead[spokeFed])
            {
                Vector3 from = joint[spokeFed, 1].T.position + Vector3.back * 0.4f;
                feed.Lay(from, Vector3.Lerp(from, CentrePos + Vector3.back * 0.7f, fedBy), new Vector3(0f, 0f, -0.5f) + (Vector3)Yard.At(now * 3f, 0.15f), false);
            }
            else feed.Hide();
        }

        bool AllGone { get { for (int i = 0; i < Arms; i++) if (!dead[i]) return false; return true; } }

        /// <summary>From cell to cell, over the front of the spokes between: the only time its jaws are off without being made to.</summary>
        IEnumerator Cross(int to, float seconds)
        {
            moving = true;
            float a0 = BodyAngle, o0 = BodyOut;
            if (o0 < 0.05f) a0 = CellAngle(to);
            AudioHub.I.Play(Sfx.WallPass, 0.4f, 1.5f);
            for (float t = 0f; t < 1f;)
            {
                t += Time.deltaTime / seconds;
                float e = Tunnel.EaseInOut(t);
                BodyAngle = Tunnel.Wrap(a0 + Tunnel.Delta(a0, CellAngle(to)) * e);
                BodyOut = Mathf.Lerp(o0, Cell / Tunnel.ConeRadius(CurrentZ), e);
                duck = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                yield return null;
            }
            duck = 0f;
            cellNow = to;
            moving = false;
            body.Kick(new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, 60f));
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            // Two or three cells round, spitting splinters as it lands.
            int way = Random.value < 0.5f ? 1 : -1;
            for (int n = 0; n < (Halved ? 3 : 2); n++)
            {
                bared = Mathf.Max(bared, 1.5f);
                yield return Cross((cellNow + way * (n == 0 ? 2 : 1) + Arms) % Arms, 0.62f);
                StartCoroutine(AimedBurst(() => CentrePos + Vector3.back * 1.5f, Halved ? 3 : 2, 0.13f, 14f));
                yield return Wait(0.55f);
            }
            yield return Creep();
            yield return Feed();
        }

        /// <summary>Crystal comes in from the rim, one stand of it after another, running round the ring behind you.</summary>
        IEnumerator Creep()
        {
            Note(0.6f, 0.9f);
            bright = 0.7f;
            float run = Random.value < 0.5f ? 1f : -1f, from = G.Player.Angle - run * 0.25f;
            int count = Halved ? 12 : 9;
            RimGrowth growing = RimGrowth.Create(G.HazardRoot, from, run * 0.4f, count, 1.05f, 0.17f, 1f);
            G.AddHazard(growing);
            if (Halved) { yield return Wait(0.9f); StartCoroutine(AimedBurst(() => CentrePos + Vector3.back * 1.5f, 3, 0.25f, 12f)); }
            yield return Until(growing);
        }

        /// <summary>It ties itself to the spoke beside it that is nearer you and drinks, and all it drinks goes out again as light, through every
        /// other cell and then the rest. Cut it off and it hangs there.</summary>
        IEnumerator Feed()
        {
            int a = cellNow, b = (cellNow + 1) % Arms;
            int spoke = dead[a] ? b : dead[b] ? a : Mathf.Abs(Tunnel.Delta(SpokeAngle(a), G.Player.Angle)) < Mathf.Abs(Tunnel.Delta(SpokeAngle(b), G.Player.Angle)) ? a : b;
            if (dead[spoke])
            {
                // Both are gone: it has to go and find one.
                for (int k = 1; k < Arms; k++) if (!dead[(cellNow + k) % Arms]) { bared = 1.2f; yield return Cross((cellNow + k) % Arms, 0.9f); spoke = cellNow; break; }
                if (dead[spoke]) { yield return Starve(); yield break; }
            }
            spokeFed = spoke;
            feeding.Now = knots[spoke];
            Note(0.5f, 0.6f);
            int odd = Random.Range(0, 2);
            for (int n = 0; n < (Halved ? 3 : 2) && spokeFed >= 0; n++)
            {
                const float warn = 1.15f;
                yield return Shine((odd + n) % 2, warn);
                for (float t = 0f; t < 0.4f && spokeFed >= 0; t += Time.deltaTime) yield return null;
            }
            for (float t = 0f; t < 1f && spokeFed >= 0; t += Time.deltaTime) yield return null;
            bool cut = spokeFed < 0;
            feeding.Now = null;
            spokeFed = -1;
            if (cut) yield return Wait(3.4f);
            yield return Wait(0.4f);
        }

        /// <summary>Light down every other cell. The wheel turns under it, so the marks lead it by as much.</summary>
        IEnumerator Shine(int odd, float warn)
        {
            var at = new float[Arms / 2];
            for (int k = 0; k < at.Length; k++) at[k] = Tunnel.Wrap(CellAngle(odd + k * 2) + groveRate * warn);
            for (int k = 0; k < Arms; k++) flash[k] = 1f;
            bright = 0.5f;
            LightFan light = Slices(0.29f, Fed, warn, 0.45f, at);
            yield return Wait(warn);
            bright = 1f;
            yield return Until(light);
        }

        IEnumerator Starve()
        {
            bared = 3f;
            for (int k = 0; k < 2; k++) yield return Shine(k, 1.15f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(knots, p);
            if (i < 0) return;
            LoseSpoke(i);
            if (i != spokeFed) return;
            spokeFed = -1;
            stun = 3.2f;
            bared = Mathf.Max(bared, 3.4f);
            Note(1.2f, 0.9f);
            Bones.Jolt(1.4f);
        }

        void LoseSpoke(int i)
        {
            if (dead[i]) return;
            dead[i] = true;
            Vector3 at = joint[i, 1].T.position;
            Vfx.I.Fireball(at, 1.5f, Fed);
            Effects.I.Sparkle(at, Shards.Cyan, 14, 1.8f);
            Breakup.I.Wreck(arm[i], at, new Vector3(0f, 0f, 5f), 1.5f, 1.8f, 0f, 24, 0f);
            arm[i].gameObject.SetActive(false);
            knots[i].T.gameObject.SetActive(false);
            AudioHub.I.Play(Sfx.Boom, 0.8f, 1.5f);
            Juice.I.Shake(0.35f);
        }

        protected override void OnSecondHalved()
        {
            groveRate = -0.26f;
            foreach (MeshRenderer h in hearts) h.sharedMaterial = Look.Glow(Fed, 2.1f);
            bright = 1f;
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The spokes ring one after another and break, round the whole wheel and quicker and quicker, until there is only the heart, and it goes white.</summary>
        IEnumerator DieSown()
        {
            spokeFed = -1;
            feeding.Now = null;
            stun = 4f;
            bared = 5f;
            float pitch = 0.6f;
            for (int n = 0; n < Arms; n++)
            {
                int i = (cellNow + 1 + n) % Arms;
                Note(pitch *= 1.09f, 0.8f);
                if (!dead[i]) { flash[i] = 1f; LoseSpoke(i); yield return Wait(Mathf.Lerp(0.3f, 0.1f, n / 7f)); }
                bright = Mathf.Max(bright, n / 8f);
            }
            float out0 = BodyOut;
            moving = true;
            yield return Become.Over(0.7f, t => { BodyOut = Mathf.Lerp(out0, 0f, Tunnel.EaseInOut(t)); bright = t; });
            Note(1.6f, 1f);
            still = true;
            backlight.gameObject.SetActive(false);
            blaze.gameObject.SetActive(false);
            yield return Shatter(0.6f);
        }
    }

    /// <summary>
    /// Stands of crystal that grow in across the ring from the rim, one after another (RSG-T313): each is marked, comes in, stands a moment and goes
    /// to pieces. They run round the ring slower than you can.
    /// </summary>
    public sealed class RimGrowth : Standing
    {
        const float Half = 0.17f, In = 0.72f, Come = 0.16f, Gone = 0.3f;
        Transform[] stand;
        MeshRenderer[] marks;
        bool[] grew, broke;
        float from, step, every, each;

        public static RimGrowth Create(Transform parent, float from, float step, int count, float warn, float every, float each)
        {
            RimGrowth g = New<RimGrowth>(parent, "Rim Growth", warn, every * (count - 1) + each + Gone, true);
            g.from = from; g.step = step; g.every = every; g.each = each;
            g.stand = new Transform[count]; g.marks = new MeshRenderer[count]; g.grew = new bool[count]; g.broke = new bool[count];
            for (int i = 0; i < count; i++)
            {
                int kind = i % 3;
                Transform t = g.stand[i] = Smith.Node(g.transform, "Stand");
                float a = from + step * i;
                t.localPosition = Yard.At(a, 12.4f, 0.3f);
                t.localRotation = Forge.Turn(a * Mathf.Rad2Deg + 180f);
                // Its own +x runs in toward the middle: a tall one, and lesser ones leaning off it.
                Act01A.Weld(t, "rim-growth-" + kind, Skins.Of(Surface.Ice, new Color(0.42f, 0.22f, 0.76f), 1.8f, 0.28f), w =>
                {
                    w.Spar(Vector3.zero, new Vector3(6.5f, 0.1f, -0.2f), 0.72f, kind + 3);
                    for (int k = 0; k < 7; k++)
                    {
                        float h = Forms.Hash(k, kind + 2), e = k % 2 == 0 ? 1f : -1f;
                        w.Spar(new Vector3(0.2f * k, e * 0.3f, 0f), new Vector3(3f + 2.8f * h, e * (0.35f + 0.85f * Forms.Hash(k, kind)), -0.8f + 1.4f * h), 0.34f + 0.14f * h, k * 3 + kind);
                    }
                });
                Act01A.Weld(t, "rim-growth-light-" + kind, Look.Glow(new Color(1f, 0.3f, 0.75f), 1.6f), w => w.Spar(new Vector3(0.4f, 0f, -0.75f), new Vector3(5f, 0.1f, -0.65f), 0.12f, kind));
                t.gameObject.SetActive(false);
                g.marks[i] = Mark(g.transform, a, Half);
            }
            return g;
        }

        float Due(int i) => WarnTime + every * i;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            float r = p.magnitude;
            if (r < In - hull) return false;
            float a = Mathf.Atan2(p.y, p.x), wide = Half + hull / Mathf.Max(0.3f, r);
            for (int i = 0; i < stand.Length; i++) if (at >= Due(i) - 0.03f && at < Due(i) + each && Mathf.Abs(Tunnel.Delta(from + step * i, a)) < wide) return true;
            return false;
        }

        protected override void Draw(float dt)
        {
            for (int i = 0; i < stand.Length; i++)
            {
                float left = Due(i) - Age;
                marks[i].enabled = left > 0f && left < WarnTime + 0.2f && Mathf.Repeat(Age * Mathf.Lerp(12f, 5f, Mathf.Clamp01(left)), 1f) < 0.55f;
                if (!grew[i] && left < Come)
                {
                    grew[i] = true;
                    stand[i].gameObject.SetActive(true);
                    AudioHub.I.Play(Sfx.Hit, 0.55f, 1.2f + 0.05f * i);
                    Juice.I.Shake(0.08f);
                }
                if (!grew[i] || broke[i]) continue;
                float k = Mathf.Clamp01(1f - left / Come);
                stand[i].localScale = new Vector3(Mathf.Max(0.02f, k), Mathf.Lerp(0.5f, 1f, k), Mathf.Lerp(0.5f, 1f, k));
                if (Age < Due(i) + each) continue;
                broke[i] = true;
                Breakup.I.Wreck(stand[i], stand[i].position, new Vector3(0f, 0f, -3f), 1.2f, 1.1f, 0f, 8, 0f);
                Effects.I.Sparkle(Tunnel.Ring(from + step * i), Shards.Cyan, 6, 1.3f);
                stand[i].gameObject.SetActive(false);
            }
        }
    }
}
