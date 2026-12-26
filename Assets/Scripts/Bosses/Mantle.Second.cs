using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Mantle inside out (RSG-T313). It throws its arms back over its own head until the head is gone, and opens again the other way: a funnel
    /// of web with its rim out past the ring, and at the bottom of it the beak, on a neck. It is black. Light runs only along the
    /// suckers, down the arms that are about to come over the rim. The beak strikes up out of the funnel to where you are, and when it has
    /// struck it has to breathe: then the gills round it are open. A lit arm can be crippled at the knot in it.
    /// </summary>
    public sealed partial class Mantle
    {
        const float Eighth = Tunnel.TwoPi / Arms, Rim = 9.7f, RimZ = 5.2f;

        sealed class Panting : Lock { public Mantle Of; public override bool Open(Part p) => Of.gaping > 0f; }
        sealed class Lit : Lock { public Mantle Of; public override bool Open(Part p) { int i = System.Array.IndexOf(Of.knots, p); return i >= 0 && Of.falls[i * 2] != null && !Of.falls[i * 2].Dead; } }

        readonly Part[] knots = new Part[Arms / 2];
        readonly Transform[] seats = new Transform[Arms / 2];
        readonly LimbFall[] falls = new LimbFall[Arms];
        readonly bool[] slack = new bool[Arms];
        readonly Vector3[] neck = new Vector3[10];
        readonly float[] neckWide = new float[10];
        LimbFall bite;
        Vector3 biteAt;
        float back, flare, wheel, wheelRate, gaping, gape, gulp, swallow, coil;

        public override bool HasSecond => true;
        protected override int SecondCore => 74;
        protected override float SecondUptime => 0.42f;

        void BuildFunnel()
        {
            for (int i = 0; i < knots.Length; i++)
            {
                Part p = knots[i] = WeakPoint("Nerve " + (i + 1), 0f, 0.26f, 12, Blue, 1f, 0f, 1.1f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, seats[i] = Smith.Node(Hull, "Nerve Seat"));
                // A swollen cup among the suckers, with a crown of light organs in it.
                var s = new Sculpt();
                s.Hoop(Vector3.zero, Vector3.right, Vector3.up, 0.62f, 0.17f, 14, 6);
                for (int k = 0; k < 7; k++) { Vector3 o = Brine.At(k * Tunnel.TwoPi / 7f, 0.62f, 0f); s.Tube(new[] { o * 0.5f, o + Vector3.back * 0.25f, o * 1.25f + Vector3.back * 0.55f }, new[] { 0.12f, 0.13f, 0f }, 6); }
                Lamp(p.T, s.Done("mantle nerve"), Vector3.zero);
                p.T.gameObject.SetActive(false);
            }
            Guard(new Lit { Of = this }, knots);
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Guard(new Panting { Of = this }, Core);
            open.Of = null; wantWrap = 0f; wantLean = 24f; wantSeen = 1f; jet = 1f; flinch = 1f;
            wheel = slit;
            // Every arm goes stiff; the colour goes off it.
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.5f);
            Juice.I.Shake(0.5f);
            sway.V += 260f; breath.V += 7f;
            Effects.I.Sparkle(CentrePos, Blue, 24, 2f);
            yield return Wait(0.55f);
            // Back over its head, all of them, and the skin between them after.
            AudioHub.I.Play(Sfx.WallPass, 0.9f, 0.3f);
            wantSeen = 0.4f;
            yield return Become.Over(1.15f, t =>
            {
                back = Become.Heavy(t, 0f, 0.92f);
                // What it had lost of two of them it has kept rolled up in the root.
                for (int k = 0; k < Arms; k++) if (rise[k] < 0f) rise[k] = Mathf.Min(rise[k], 0f) * (1f - Mathf.Clamp01(t * 1.2f - 0.2f)) - 0.0001f;
            });
            for (int k = 0; k < Arms; k++) rise[k] = 0f;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.3f);
            Juice.I.Shake(0.25f);
            // It holds there, shut, a breath; swells; and the beak comes through the middle of it.
            yield return Become.Over(0.5f, t => coil = Mathf.Sin(t * Mathf.PI));
            coil = 0f;
            yield return Become.Over(0.45f, t => gulp = Become.Heavy(t, 0f, 0.9f));
            AudioHub.I.Play(Sfx.Hit, 1f, 0.5f);
            gape = 1f;
            // Then it opens the other way.
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.26f);
            Vfx.I.Fireball(CentrePos, 2.6f, new Color(0.05f, 0.12f, 0.2f));
            for (int k = 0; k < 5; k++) Effects.I.Debris(CentrePos + Random.insideUnitSphere * 2f, new Color(0.03f, 0.05f, 0.06f), 7, 2.2f);
            Juice.I.Shake(0.6f);
            foreach (Part p in knots) p.T.gameObject.SetActive(true);
            wantSeen = 0f;
            yield return Become.Over(1.05f, t => flare = Become.Heavy(t, 0f, 0.85f));
            yield return Wait(0.45f);
            foreach (Part p in knots) p.Targetable = true;
            wheelRate = 0.22f;
        }

        // ---------------------------------------------------------------- how it is held

        float ArmAngle(int k) => Tunnel.Wrap(wheel + k * Eighth);

        /// <summary>How far an arm is over the rim: a little below 0 while it draws out to come, 1 when it lies in the ring.</summary>
        float Down(int k)
        {
            LimbFall f = falls[k];
            if (f == null || f.Dead) return 0f;
            float left = f.Until;
            if (f.Over) return 1f - f.Gone01;
            return left > 0.24f ? 0f : 1f - Mathf.Clamp01(left / 0.24f);
        }
        float Drawn(int k)
        {
            LimbFall f = falls[k];
            if (f == null || f.Dead || f.Over || f.Until <= 0f) return 0f;
            return Mathf.Clamp01(f.Coming01 * 1.6f) * Mathf.Clamp01(f.Until / 0.24f);
        }

        /// <summary>Where a joint is, back over the head, in the funnel, or over the rim of it.</summary>
        Vector3 Turned(int k, float u, float a, float t, Vector3 rest)
        {
            // Back: out round the head like the ribs of a bud, and shut behind it.
            float shutR = 1.7f + 3.1f * Mathf.Sin(Mathf.Min(1f, u * 1.15f) * Mathf.PI) * (1f + 0.22f * coil) + 0.5f * u, along = -1.5f + 9.5f * u;
            Vector3 bud = Brine.At(a + 0.5f * u, shutR, along);
            // The funnel: every arm a little spiralled, a swallow running down it from the rim to the beak.
            float run = 0.55f * Mathf.Exp(-22f * Sqr(u - (1.2f - 1.4f * swallow))) * (swallow > 0f ? 1f : 0f);
            float r = 1.7f + (Rim - 1.7f) * Mathf.Sin(u * 1.5f) + 0.22f * Mathf.Sin(t * 1.3f + k * 0.8f - u * 4f) * u - run * 2.2f, z = Mathf.Lerp(1.6f, RimZ - CurrentZ, Mathf.Pow(u, 1.25f));
            Vector3 cone = Brine.At(a + (0.3f - 0.75f * u) * u + 0.05f * Mathf.Sin(t * 0.9f + k * 1.7f - u * 3f), r, z);
            if (slack[k]) cone += new Vector3(0f, -1.6f * u * u, 2.6f * u * u) - Brine.At(a, 1.5f * u * u);
            float pull = Drawn(k), down = Down(k);
            if (pull > 0f) cone += Brine.At(a, 1.8f * pull * u * u) + Vector3.forward * (1.6f * pull * u * u);
            if (down > 0f)
            {
                // Up over the rim and in across the ring, the tip last.
                const float bend = 0.6f;
                float v = Mathf.Clamp01(u / bend), i = Mathf.Clamp01((u - bend) / (1f - bend));
                Vector3 over = Brine.At(a, u < bend ? 1.7f + 8.9f * Mathf.Sin(v * 1.571f) : Mathf.Lerp(10.6f, 4.9f, i), Mathf.Lerp(1.6f, 1.6f - CurrentZ, v) - 2.2f * i + 0.2f * Mathf.Sin(t * 13f + u * 9f));
                cone = Vector3.Lerp(cone, over, Mathf.Clamp01(down * 1.7f - 0.7f * u * (1f - down)));
            }
            // From the one to the other it opens from the root, and its rim comes round by the outside.
            float f = Mathf.Clamp01(flare * 1.5f - 0.5f * u);
            Vector3 p = Vector3.Lerp(bud, cone, f) + Brine.At(a, 2.4f * u * Mathf.Sin(Mathf.PI * f));
            float b = Mathf.Clamp01(back * 1.4f - 0.4f * u);
            return Vector3.Lerp(rest, p, b) + Brine.At(a, 3f * u * Mathf.Sin(Mathf.PI * b) * (1f - flare));
        }

        static float Sqr(float x) => x * x;

        /// <summary>The light on the suckers: next to none, but down an arm that is coming it runs from the root out, and stays.</summary>
        float Along(int k, int j, float t)
        {
            LimbFall f = falls[k];
            float idle = 0.12f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.2f - j * 0.5f + k * 0.8f), 6f);
            if (slack[k]) return idle * 0.3f;
            if (f == null || f.Dead) return idle + (Turning ? 0.5f : 0f);
            return f.Over ? 1.5f : j / (float)Joints < f.Coming01 * 1.8f ? 1.35f + 0.5f * Mathf.Sin(t * 22f - j) : idle;
        }

        /// <summary>The neck the beak is on: from the bottom of the funnel to wherever the beak has got to, in folds.</summary>
        void Throat(float t)
        {
            Vector3 from = new Vector3(0f, 0f, 1.4f), to = mouth.localPosition, line0 = to - from;
            Vector3 side = Vector3.Cross(line0.normalized, Vector3.up).normalized;
            for (int i = 0; i < neck.Length; i++)
            {
                float u = i / (neck.Length - 1f), s = Mathf.Sin(u * Mathf.PI);
                // It comes up the middle of the funnel first and bends over at the ring.
                neck[i] = from + new Vector3(line0.x * u * u, line0.y * u * u, line0.z * Mathf.Sin(u * 1.571f)) + side * (0.35f * s * Mathf.Sin(t * 2.6f - u * 5f));
                neckWide[i] = Mathf.Lerp(1.75f, 1.15f, u) * (1f + 0.09f * Mathf.Sin(i * 2.6f + t * 3f)) * gulp + 0.02f;
            }
            Sinew.Limb(belly, neck, neckWide, 12);
        }

        void PoseFunnel(float dt, float t)
        {
            gaping -= dt;
            if (State == St.Fight) wheel = Tunnel.Wrap(wheel + wheelRate * dt);
            slit = wheel;
            swallow = swallow > 0f ? Mathf.Max(0f, swallow - dt / 1.1f) : 0f;
            breath.Tick(0.5f + 0.5f * Mathf.Sin(t * (gaping > 0f ? 5f : 1.5f)) - 1.4f * jet, 40f, 5f, dt);
            lean.Tick(wantLean * (1f - back), 18f, 6f, dt);
            sway.Tick(9f * Mathf.Sin(t * 0.5f) * (1f - back), 14f, 4f, dt);
            turn.Tick(0f, 14f, 4f, dt);
            wrap.Tick(0f, 30f, 8f, dt);
            // The sac lies back along the well and goes in behind its own arms.
            body.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.82f, back);
            body.localPosition = Vector3.Lerp(new Vector3(0f, 0.1f, 0.9f), new Vector3(0f, 0f, 3.2f), back) + Random.insideUnitSphere * (0.06f * flinch);
            body.localRotation = Quaternion.Euler(Mathf.Lerp(lean.X * -0.55f, 90f, back), turn.X, sway.X);
            Beak(t, dt);
            Sac(t, 0f);
            Reach(t, dt, 0f);
            Eyes(t, dt);
            Hide(dt);
            for (int i = 0; i < knots.Length; i++)
            {
                if (!knots[i].Alive || !knots[i].T.gameObject.activeSelf) continue;
                // On the inside of its arm, a third of the way up.
                Vector3 at = arm[i * 2, 6], toward = new Vector3(-at.x, -at.y, -6f).normalized;
                seats[i].localPosition = at + toward * (thick[6] * 0.9f);
                seats[i].localRotation = Quaternion.LookRotation(-toward);
                bool lit = falls[i * 2] != null && !falls[i * 2].Dead;
                knots[i].T.localScale = Vector3.one * Mathf.MoveTowards(knots[i].T.localScale.x, (lit ? 1.3f + 0.12f * Mathf.Sin(t * 18f) : 0.7f) * Mathf.Clamp01(flare), dt * 4f);
            }
            if (State == St.Fight) CoreOpen = !Turning && gaping > 0f;
        }

        void Beak(float t, float dt)
        {
            Vector3 home = Vector3.Lerp(new Vector3(0f, -2.2f, -1.6f), new Vector3(0.25f * Mathf.Sin(t * 0.9f), 0.25f * Mathf.Cos(t * 0.7f), Mathf.Lerp(-1.6f, -3.6f, gulp)), back), way = Vector3.back;
            float wide = 0.25f + 0.2f * Mathf.Sin(t * 2.3f);
            if (bite != null && !bite.Dead)
            {
                float a = bite.At();
                Vector3 ring = Brine.At(a, 6.1f, 0.8f - CurrentZ);
                if (!bite.Over && bite.Until > 0f)
                {
                    // It looks along the way it will go, draws right down into the funnel, and comes.
                    float left = bite.Until, w = Tunnel.EaseInOut(bite.Coming01 * 1.5f), go = Mathf.Clamp01(1f - left / 0.26f);
                    biteAt = Vector3.Lerp(home + new Vector3(0f, 0f, 2.4f * w) + Brine.At(a, 1.1f * w), ring, go * go);
                    way = Vector3.Slerp(Vector3.back, (ring - biteAt).normalized, w);
                    wide = Mathf.Lerp(0.4f, 1.35f, w);
                }
                else
                {
                    float gone = bite.Over ? 1f - Mathf.Clamp01(bite.Gone01) : 1f;
                    biteAt = Vector3.Lerp(home, ring, Tunnel.EaseInOut(gone));
                    way = Vector3.Slerp(Vector3.back, new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.7f).normalized, gone);
                    wide = 0.5f + 0.5f * Mathf.Cos(t * 26f);
                }
                mouth.localPosition = biteAt;
            }
            else mouth.localPosition = biteAt = Vector3.Lerp(biteAt, home, Turning ? 1f : 1f - Mathf.Exp(-9f * dt));
            if (gaping > 0f) wide = 1.25f + 0.22f * Mathf.Sin(t * 5f);
            gape = Mathf.Lerp(gape, wide, 1f - Mathf.Exp(-20f * dt));
            mouth.localRotation = Quaternion.Slerp(mouth.localRotation, Quaternion.FromToRotation(Vector3.back, way), Turning ? 1f : 1f - Mathf.Exp(-16f * dt));
            mouth.localScale = Vector3.one * Mathf.Lerp(0.78f, 2.15f, gulp);
            beak[0].localRotation = Quaternion.Euler(30f * gape, 0f, 0f);
            beak[1].localRotation = Quaternion.Euler(-30f * gape, 0f, 0f);
            // The gills have drawn in round the neck, right behind the lips.
            heart.localPosition = Vector3.Lerp(new Vector3(0f, -0.3f, -1.95f), mouth.localPosition + mouth.localRotation * new Vector3(0f, 0f, 0.1f), back);
            heart.localRotation = mouth.localRotation * Forge.Turn(wheel * Mathf.Rad2Deg);
            heart.localScale = Vector3.one * (1f + (gaping > 0f ? 0.28f + 0.1f * Mathf.Sin(t * 5f) : -0.12f) * back);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            wantSeen = 0f;
            int odd = Random.Range(0, 2);
            for (int n = 0; n < (Halved ? 3 : 2); n++) yield return Over((odd + n) % 2);
            wheelRate = (Random.value < 0.5f ? 1f : -1f) * (Halved ? 0.4f : 0.22f);
            yield return Wait(0.35f);
            for (int n = 0; n < (Halved ? 3 : 2); n++) yield return Strike(n);
            yield return Pant();
        }

        /// <summary>Every other arm comes over the rim at once. Once it is badly hurt the rest come before the first have gone.</summary>
        IEnumerator Over(int odd)
        {
            wheelRate = 0f;
            AudioHub.I.Play(Sfx.Ping, 0.5f, 0.3f);
            float warn = Halved ? 1.05f : 1.2f, hold = Halved ? 0.75f : 0.5f;
            LimbFall last = null;
            for (int k = odd; k < Arms; k += 2)
            {
                if (slack[k]) continue;
                float a = ArmAngle(k);
                last = falls[k] = LimbFall.Create(G.HazardRoot, warn, hold, 4.6f, 10.8f, 0.72f, _ => a);
                G.AddHazard(last);
            }
            if (last == null) yield break;
            yield return Wait(warn);
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.7f);
            yield return Wait(Halved ? 0.2f : 0.75f);
        }

        /// <summary>The beak, up out of the funnel to where you are. Hurt, it drags after you a little before it lets go.</summary>
        IEnumerator Strike(int n)
        {
            float a = G.Player.Angle, warn = n == 0 ? 1.15f : 0.95f, run = Halved ? (Random.value < 0.5f ? 1f : -1f) * 0.9f : 0f, hold = Halved ? 0.7f : 0.45f;
            bite = LimbFall.Create(G.HazardRoot, warn, hold, 3.6f, 9.8f, 1.5f, t => a + run * Mathf.Clamp(t, 0f, hold));
            G.AddHazard(bite);
            swallow = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.35f);
            yield return Wait(warn);
            AudioHub.I.Play(Sfx.Hit, 1f, 0.4f);
            Effects.I.Shock(Tunnel.Ring(a), Blue, 3f, 0.3f);
            yield return Until(bite);
            yield return Wait(0.25f);
        }

        /// <summary>Spent: the beak hangs open and the gills with it, and what comes out of it is ink, a jet at a time, at you.</summary>
        IEnumerator Pant()
        {
            gaping = Halved ? 3.4f : 3.8f;
            jet = 1f;
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.25f);
            yield return Wait(0.8f);
            var ink = new Color(0.16f, 0.3f, 0.55f);
            for (int n = 0; n < (Halved ? 4 : 3); n++)
            {
                swallow = 1f;
                Column(G.Player.Angle, 0.24f, ink, 0.75f, 0.4f);
                if (Halved) Column(G.Player.Angle + Mathf.PI * (n % 2 == 0 ? 0.5f : -0.5f), 0.24f, ink, 0.95f, 0.4f);
                Effects.I.Debris(mouth.position + Vector3.back, new Color(0.03f, 0.05f, 0.07f), 8, 1.8f);
                yield return Wait(Halved ? 0.62f : 0.8f);
            }
            while (gaping > 0f) yield return null;
            yield return Wait(0.3f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            int i = System.Array.IndexOf(knots, p);
            if (i < 0) return;
            int k = i * 2;
            // The arm goes dead where it is and falls back out of the ring.
            slack[k] = true;
            if (falls[k] != null && !falls[k].Dead) falls[k].LetGo();
            Vector3 at = Hull.TransformPoint(arm[k, 6]);
            Become.Give(at, Blue, 1.8f);
            Effects.I.Sparkle(Hull.TransformPoint(arm[k, 12]), Blue, 14, 1.8f);
            p.T.gameObject.SetActive(false);
            gaping = Mathf.Max(gaping, 1.6f);
            flinch = 1f;
        }

        protected override void OnSecondHalved()
        {
            flinch = 1f; seen = 1f; swallow = 1f;
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The funnel can't hold itself open. The light goes out of it from the rim in, it shuts like a flower, and goes down shut.</summary>
        IEnumerator DieFunnel()
        {
            bite = null; wheelRate = 0f; flinch = 1f; wantSeen = 1f;
            gaping = 1.2f;
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.4f);
            Juice.I.Shake(0.6f);
            for (int n = 0; n < Arms; n++)
            {
                int k = n * 3 % Arms;
                slack[k] = true;
                Effects.I.Sparkle(Hull.TransformPoint(arm[k, 13]), Blue, 8, 1.5f);
                AudioHub.I.Play(Sfx.Ping, 0.4f, 1f - 0.09f * n);
                yield return Wait(0.13f);
            }
            AudioHub.I.Play(Sfx.WallPass, 0.8f, 0.22f);
            Vector3 from = transform.position;
            for (float s = 0f; s < 3.1f; s += Time.deltaTime)
            {
                death = Mathf.Clamp01(s / 2.4f);
                flare = 1f - Tunnel.EaseInOut(s / 1.5f);
                float sunk = Mathf.Clamp01((s - 1.1f) / 2f);
                transform.position = from + new Vector3(0.6f * Mathf.Sin(s * 1.3f), -24f * sunk * sunk, 24f * sunk * sunk);
                yield return null;
            }
            HideAll();
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 0.2f);
        }
    }
}
