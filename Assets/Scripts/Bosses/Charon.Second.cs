using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// Charon's second form (RSG-T313). The ship is let go, pall and hull and lanterns; what goes on is the wheel at her bow. It breaks along its rim into two that turn
    /// against each other, six casemates to each, and her eight sweeps are shipped between them, four to a wheel, for blades. She still keeps the
    /// stroke. On every beat all eight come down through the ring and the iron flower at the hub starts open; then they lift and the wheels step round, one
    /// a place forward and the other two places back, so that the free places move by one. Move with the beat, and shoot on it.
    /// </summary>
    public sealed partial class Charon
    {
        const int Oars = 8;
        const float OarLong = 8.7f;
        readonly Transform[] oars = new Transform[Oars];
        readonly Vector3[] lies = new Vector3[Oars];
        Transform shaft;
        float turnF, turnR, goF, goR, oarF, oarR, fell, apart, shipped, wide, wideTo, ringing;      // the wheels, their pace; the two sets of blades, how far down they are
        bool split;

        public override bool HasSecond => true;
        protected override float SecondUptime => 0.34f;

        void BuildSecond()
        {
            Material gilt = Skins.Of(Surface.Plate, new Color(0.5f, 0.34f, 0.1f), 3f, 0.09f), steel = Skins.Of(Surface.Plate, new Color(0.2f, 0.19f, 0.18f), 1.8f, 0.05f);
            // The shaft both turn on, and the two toothed rings the blades are stepped in.
            shaft = Joint(bow, "Shaft", default);
            Bit(shaft, "Shaft", Turned("charon shaft", 18, -1.7f, 0f, -1.7f, 1.35f, -1.4f, 1.5f, -1.2f, 1.2f, 1.6f, 1.2f, 1.8f, 1.6f, 2.2f, 1.6f, 2.2f, 0f), steel);
            for (int n = 0; n < 2; n++)
            {
                Bit(shaft, "Step ring", Turned("charon step ring", 32, -0.28f, 2.9f, -0.28f, 3.55f, 0.28f, 3.55f, 0.28f, 2.9f, -0.28f, 2.9f), gilt, P(0f, 0f, -0.75f + 0.8f * n));
                for (int k = 0; k < 6; k++)
                {
                    float a = (k + 0.5f * n) * Tunnel.TwoPi / 6f;
                    Bit(shaft, "Spoke", Foundry.Rod("charon step spoke", 6, 0.2f, 0.15f, P(1.1f, 0f, 0f), P(2f, 0f, 0.1f), P(3f, 0f, 0f)), steel, P(0f, 0f, -0.75f + 0.8f * n), P(0f, 0f, a * Mathf.Rad2Deg));
                }
            }
            Kitbash.Join(shaft);
        }

        protected override void PoseSecond(float dt)
        {
            if (!split) { Show(shaft, false); return; }
            if (State == St.Dying) { wideTo = 1f; goF = Mathf.MoveTowards(goF, 0f, dt * 0.5f); goR = Mathf.MoveTowards(goR, 0f, dt * 0.5f); }
            turnF += goF * dt; turnR += goR * dt;
            wide = Mathf.MoveTowards(wide, wideTo, dt * 5f);
            ringing = Mathf.MoveTowards(ringing, 0f, dt * 2.5f);
            float e = Tunnel.EaseInOut(apart), shake = 0.05f * ringing * Mathf.Sin(Time.time * 60f);
            front.localPosition = P(shake, 0f, -2.1f * e);
            rear.localPosition = P(-shake, 0f, 0.9f * e);
            front.localRotation = Quaternion.Euler(0f, 0f, turnF * Mathf.Rad2Deg);
            rear.localRotation = Quaternion.Euler(0f, 0f, turnR * Mathf.Rad2Deg);
            shaft.localRotation = Quaternion.Euler(0f, 0f, (turnF + turnR) * 0.5f * Mathf.Rad2Deg);
            // The vault comes forward out of the hub as the flower opens, past the rim to where it can be seen.
            seat.localPosition = P(0f, 0f, Mathf.Lerp(-1.3f, -2.95f, Tunnel.EaseInOut(wide)));
            foreach (Skeleton.Hinge p in petals) p.Aim = 104f * wide + 2f * Mathf.Sin(FightTime * 2f);
            if (State == St.Dying || shipped <= 0f) return;
            if (stance <= 0f) { oarF += goF * 0.3f * dt; oarR += goR * 0.3f * dt; }
            for (int i = 0; i < Oars; i++)
            {
                bool f = i % 2 == 0;
                float a = (f ? oarF : oarR) + i / 2 * Tunnel.TwoPi / 4f;
                Transform t = oars[i];
                Vector3 root = bow.TransformPoint(P(0f, 0f, f ? -0.75f : 0.05f)) + Forge.Polar(a, 3.3f);
                // Standing out from the wheel; cocked toward you; and down through the ring.
                Vector3 rest = Forge.Polar(a, 1f, f ? -0.16f : 0.22f).normalized, up = (Forge.Polar(a, 11.5f, 1.8f) - root).normalized, down = (Forge.Polar(a, 8.4f, -0.2f) - root).normalized;
                Vector3 way = Vector3.Slerp(rest, Vector3.Slerp(up, down, fell), stance);
                lies[i] = lies[i] == Vector3.zero ? way : Vector3.Slerp(lies[i], way, 1f - Mathf.Exp(-dt * (fell > 0f ? 60f : 12f))).normalized;
                var across = P(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                Quaternion turn = Quaternion.LookRotation(across, Vector3.Cross(across, lies[i]));
                float s = Tunnel.EaseInOut(shipped);
                t.SetPositionAndRotation(Vector3.Lerp(t.position, root, s), Quaternion.Slerp(t.rotation, turn, s));
            }
        }
        float stance;          // 1 when the blades are over the ring to strike

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Guard(new When(p => CoreOpen), Core);
            CoreOpen = false;
            vault.Bare = false;
            for (int i = 0; i < Ports; i++) { ports[i].Open = ports[i].Fires = ports[i].Dry = false; guns?.Stop(i); }
            keel.Kick(P(0f, -1f, 2.5f), P(14f, 0f, 16f));
            Vfx.I.Fireball(ship.position, 3f, Fire);
            AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.45f);
            Juice.I.Shake(0.5f);
            // The oars trail; the pall goes, and the lanterns, one by one.
            foreach (Sweep s in sweeps) { s.Swing.Limp = s.Dip.Limp = s.Blade.Limp = true; s.Dip.Droop = -30f; s.Blade.Droop = -16f; }
            yield return Wait(0.35f);
            Bones.Shed(canopy, P(-2f, 7f, 5f), 2.4f);
            for (int k = 0; k < 4; k++)
            {
                Effects.I.Sparks(lanterns[k].position, Lamplight, 8);
                Bones.Shed(lanterns[k], P(k % 2 == 0 ? -4f : 4f, 1f + k, 3f), 2f);
                AudioHub.I.Play(Sfx.Hit, 0.5f, 0.7f + 0.1f * k);
                yield return Wait(0.11f);
            }
            // The wheel strains to turn against itself. It jams twice, and the third time breaks its rim.
            split = true;
            foreach (Skeleton.Hinge p in petals) p.Kick(120f);
            for (int n = 0; n < 2; n++)
            {
                goF = 1.1f + n; goR = -goF;
                yield return Wait(0.16f);
                goF = goR = 0f;
                ringing = 1f;
                Rehang.Clang(bow.position + Forge.Polar(1f + 2f * n, 4f, -1f), Fire, 0.7f);
                yield return Wait(0.17f);
            }
            for (int i = 0; i < Ports; i++) ports[i].In.parent.SetParent(i % 2 == 0 ? front : rear, true);
            seat.SetParent(rear, false);
            shaft.gameObject.SetActive(true);
            goF = 3.4f; goR = -3.4f; ringing = 1f;
            for (int k = 0; k < Ports; k++) Effects.I.Sparks(bow.position + Forge.Polar(k * Slice, 4.1f, -1f), Fire, 5);
            Vfx.I.Fireball(bow.position, 3.4f, Fire);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.75f); Juice.I.Flash(Lamplight, 0.2f);
            Bones.Shed(ship, P(1f, -3f, 11f), 2.8f);

            // The sweeps come in over the rim, one after another, and are stepped.
            var go = new Rehang();
            for (int i = 0; i < Oars; i++)
            {
                Sweep s = sweeps[i];
                foreach (Skeleton.Hinge h in new[] { s.Swing, s.Dip, s.Blade }) { h.Limp = false; h.Aim = 0f; }
                Transform root = oars[i] = s.Swing.T.parent;
                int n = i;
                float a = (i % 2 == 0 ? 0f : Tunnel.TwoPi / 12f * 2f) + i / 2 * Tunnel.TwoPi / 4f;
                go.Take(root, bow, Forge.Polar(a, 3.3f, i % 2 == 0 ? -0.75f : 0.05f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), 0.35f + 0.13f * i, 0.8f, Forge.Polar(a, 4f, -3f), OarLong / 7.5f, () => { Rehang.Clang(oars[n].position, Lamplight, 0.45f); ringing = 0.6f; });
            }
            oarF = 0f; oarR = Tunnel.TwoPi / 12f * 2f;
            yield return go.Run(t =>
            {
                apart = Mathf.Clamp01(t / 1.1f);
                goF = Mathf.Lerp(3.4f, 0.45f, t / 1.6f); goR = -goF;
            });
            apart = 1f;
            StartCoroutine(Over(0.6f, e => shipped = Mathf.Max(0.01f, e)));          // each blade turns its flat to the stroke
            // One slow stroke of the bell, and the flower opens and shuts on what is inside.
            wideTo = 1f;
            Vfx.I.Warp(bow.position, Lamplight, 3.2f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.35f);
            Juice.I.Shake(0.5f);
            yield return Wait(0.55f);
            wideTo = 0f;
            yield return Wait(0.3f);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Strokes(Halved ? 8 : 6);
            yield return Broadside(Halved ? 4f : 3.4f);
            // She rests on her oars.
            CoreOpen = true; wideTo = 1f;
            yield return AimedBurst(() => seat.position, Halved ? 3 : 2, 0.35f, 13f, () => State != St.Fight);
            yield return Wait(Halved ? 1.3f : 1.8f);
            CoreOpen = false; wideTo = 0f;
            yield return Wait(0.4f);
        }

        /// <summary>The ring in twelve places: four to one set of blades, four to the other, four free. All of it moves on by one with every beat.</summary>
        IEnumerator Strokes(int beats)
        {
            const float Place = Tunnel.TwoPi / 12f, Hold = 0.5f;
            float warn = Halved ? 0.98f : 1.12f;
            StartCoroutine(Glide(1.2f, BodyAngle, 0f, 9.4f));
            float me = PlayerReady ? G.Player.Angle : 0f, f0 = oarF, r0 = oarR;
            // The first beat leaves you where you are.
            float f = f0 + Mathf.Repeat(me + Place - f0, Place * 3f), r = r0 - Mathf.Repeat(r0 - me - Place * 2f, Place * 3f);
            float way = Random.value < 0.5f ? 1f : -1f;
            var at = new float[Oars];
            float first = 1.35f;
            for (int n = 0; n < beats; n++)
            {
                float takes = n == 0 ? first : warn;
                for (int i = 0; i < Oars; i++) at[i] = (i % 2 == 0 ? f : r) + i / 2 * Tunnel.TwoPi / 4f;
                G.AddHazard(Oarstroke.Create(G.HazardRoot, at, takes, Hold, Fire));
                for (float t = 0f; t < takes; t += Time.deltaTime)
                {
                    // The last stroke is still down as this one is shown; it lifts, the wheels step, and down.
                    float lift = n == 0 ? 0f : 1f - Tunnel.EaseInOut((t - (Hold - 0.25f)) / 0.2f), drop = Mathf.Clamp01((t - takes + 0.16f) / 0.16f), step = Tunnel.EaseInOut((t - (n == 0 ? 0.2f : 0.42f)) / (takes - (n == 0 ? 0.4f : 0.6f)));
                    stance = n == 0 ? Tunnel.EaseInOut(t / 0.8f) : 1f;
                    fell = Mathf.Max(lift, drop * drop);
                    oarF = Mathf.Lerp(f0, f, step); oarR = Mathf.Lerp(r0, r, step);
                    if (n > 0 && t > 0.42f) { CoreOpen = false; wideTo = 0f; }
                    yield return null;
                }
                fell = 1f; oarF = f0 = f; oarR = r0 = r;
                strokeTo += 0.5f; ringing = 0.7f;
                CoreOpen = true; wideTo = 1f;
                AudioHub.I.Play(Sfx.BigBoom, 0.6f, n % 2 == 0 ? 0.4f : 0.5f);
                Juice.I.Shake(0.25f);
                keel.Kick(P(0f, 0f, -1.6f), P(0f, 0f, way * 6f));
                // One wheel a place on, the other two places the other way: the free ones follow the first.
                if (n % 3 == 2 && Random.value < 0.6f) way = -way;
                f += way * Place; r -= way * Place * 2f;
                yield return Wait(0.25f);
            }
            yield return Wait(Hold - 0.25f);
            StartCoroutine(Home(1.2f));
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { fell = 1f - Tunnel.EaseInOut(t / 0.25f); stance = 1f - Tunnel.EaseInOut((t - 0.2f) / 0.4f); yield return null; }
            fell = stance = 0f;
            CoreOpen = false; wideTo = 0f;
            yield return Wait(0.3f);
        }

        /// <summary>Both wheels fire as they turn, so that two spirals cross on the ring; and the wheels change over halfway.</summary>
        IEnumerator Broadside(float seconds)
        {
            Warn();
            foreach (Casemate p in ports) p.Open = true;
            goF = 1.3f; goR = -1.3f;
            yield return Wait(0.9f);
            float every = Halved ? 0.2f : 0.25f;
            int n = 0;
            for (float t = 0f, next = 0f; t < seconds; t += Time.deltaTime)
            {
                if (t > seconds * 0.5f && goF > 0f) { goF = -1.3f; goR = 1.3f; ringing = 0.5f; AudioHub.I.Play(Sfx.Hit, 0.7f, 0.4f); }
                if (t >= next)
                {
                    next += every;
                    for (int w = 0; w < 2; w++)
                    {
                        // Two guns straight across from each other, one wheel's and the other's on every shot.
                        int k = (n * 2 + w + (n / 3 % 2) * 6) % Ports;
                        Casemate p = ports[k];
                        G.Shots.FireEnemy(p.Muzzle.position, p.Angle + (w == 0 ? turnF : turnR), 12f, 1f);
                        p.Out.Speed -= 5f;
                    }
                    n++;
                    if (n % 2 == 0) AudioHub.I.Play(Sfx.Boom, 0.3f, 1.1f);
                }
                yield return null;
            }
            foreach (Casemate p in ports) p.Open = false;
            goF = 0.45f; goR = -0.45f;
            yield return Wait(0.8f);
        }

        /// <summary>The lamps of three casemates go out in fire; the wheel runs rougher after it.</summary>
        protected override void OnSecondHalved()
        {
            for (int i = 0; i < Ports; i += 4)
            {
                Transform t = ports[i].In.parent;
                Vfx.I.Fireball(t.position, 1.3f, Fire);
                ports[i].Dark = true;
            }
            foreach (Skeleton.Hinge p in petals) p.Kick(300f);
            ringing = 1f;
            keel.Kick(P(0f, 0.6f, 3f), P(10f, 0f, 12f));
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.6f);
            Juice.I.Shake(0.4f);
        }
    }

    /// <summary>One stroke of Charon's eight blades (RSG-T313): each place is marked, and struck. Solid.</summary>
    public sealed class Oarstroke : Standing
    {
        const float Half = 0.165f;
        float[] at;
        MeshRenderer[] marks;

        public static Oarstroke Create(Transform parent, float[] at, float warn, float hold, Color color)
        {
            Oarstroke h = New<Oarstroke>(parent, "Oarstroke", warn, hold, true);
            h.at = (float[])at.Clone();
            h.marks = new MeshRenderer[at.Length];
            for (int i = 0; i < at.Length; i++) h.marks[i] = Mark(h.transform, at[i], Half);
            return h;
        }

        protected override bool Covers(Vector2 p, float hull, float t)
        {
            float r = p.magnitude;
            if (r < 0.74f - hull || r > 1.4f) return false;
            float a = Mathf.Atan2(p.y, p.x);
            foreach (float b in at) if (Mathf.Abs(Tunnel.Delta(b, a)) < Half + hull) return true;
            return false;
        }

        protected override void Draw(float dt) { foreach (MeshRenderer m in marks) m.enabled = Age < WarnTime && Blink; }
    }
}
