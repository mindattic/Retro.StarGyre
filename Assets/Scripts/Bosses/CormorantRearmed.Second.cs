using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Cormorant with the wreck off it (RSG-T313). Prow, bridge and frames go in one salvo, and what flies out of the middle of them is what it
    /// was before it was armed: a needle of a salvage tug, all engine and cable. It has four plates of the old hull on its grapples. It
    /// throws them down the lanes at you, comes about, and burns against the cables to tear them back through the ring from behind you:
    /// that is when its engine faces you. Or it drives them into the sides of the gorge, and winds itself round on the four cables. Shoot a
    /// winch while its cable is out, and it has one plate fewer.
    /// </summary>
    public sealed partial class CormorantRearmed
    {
        const int Lines = 4, Links = 12;
        const float Behind = -17f, Wall = 11.8f;

        enum Tow { Home, Loose, Out, Astern, Hauled, Wall, Gone }

        sealed class Plate
        {
            public Tow Is;
            public Transform T, Hook, Winch;
            public Part Reel;
            public LimbFall Run;
            public Vector3 From, Drift, Was;
            public Quaternion FromTurn;
            public float Clock, Due, Lane, Spin, Taut, Wide;
        }

        sealed class Paid : Lock
        {
            public CormorantRearmed Of;
            public override bool Open(Part p) { foreach (Plate l in Of.plates) if (l.Reel == p) return l.Is == Tow.Out || l.Is == Tow.Astern || l.Is == Tow.Hauled || l.Is == Tow.Wall; return false; }
        }
        sealed class Astern : Lock { public CormorantRearmed Of; public override bool Open(Part p) => Of.burning > 0f && Of.yaw > 120f; }

        readonly Plate[] plates = new Plate[Lines];
        readonly Vector3[] run = new Vector3[Links];
        readonly float[] runWide = new float[Links];
        Transform wreck, tower, needle;
        Weave cables;
        float burning, lean, shed, moorRoll;
        bool free;

        public override bool HasSecond => true;
        protected override int SecondCore => 70;
        protected override float SecondUptime => 0.42f;

        // ---------------------------------------------------------------- the ship inside

        void BuildLean()
        {
            needle = Smith.Node(ship, "Needle");
            Sculpt hull = new Sculpt(), trim = new Sculpt(), frame = new Sculpt(), lit = new Sculpt();
            // A long bow no wider than the men who flew it, blades down both sides of it, a slit to see out of.
            Forms.Loft(hull, new[] { Frame(0f, 0.62f, 0.14f, 0.2f, -0.12f), Frame(0f, 0.2f, 0.19f, 0.27f, -0.12f), Frame(0f, -0.2f, 0.2f, 0.33f, -0.05f), Frame(0f, -0.6f, 0.15f, 0.31f, 0.03f), Frame(0f, -0.95f, 0.09f, 0.25f, 0.07f), Frame(0f, -1.25f, 0.04f, 0.17f, 0.08f), Frame(0f, -1.44f, 0.01f, 0.12f, 0.1f) });
            for (int e = -1; e <= 1; e += 2)
            {
                for (int k = 0; k < 4; k++) trim.Box(new Vector3(e * (0.2f - 0.022f * k), 0.15f, 0.12f - 0.27f * k), new Vector3(0.02f, 0.16f - 0.018f * k, 0.23f), Quaternion.Euler(0f, e * (4f + 2f * k), e * -5f));
                for (int k = 0; k < 4; k++) lit.Box(new Vector3(e * (0.05f + 0.022f * k), 0.315f - 0.013f * k, -0.52f + 0.035f * k), new Vector3(0.02f, 0.02f, 0.05f), Quaternion.Euler(8f, e * 20f, 0f));
                // What the arm, the chin guns and the bolted drives are really made fast to.
                frame.Beam(new Vector3(e * 0.12f, 0.06f, -0.3f), new Vector3(e * 0.38f, 0.02f, -0.3f), 0.05f).Beam(new Vector3(e * 0.12f, 0.05f, 0f), new Vector3(e * 0.36f, 0f, -0.27f), 0.03f);
                frame.Beam(new Vector3(e * 0.1f, 0.05f, -0.5f), new Vector3(e * 0.19f, -0.02f, -0.52f), 0.045f).Beam(new Vector3(0f, -0.38f, 0.3f), new Vector3(e * 0.4f, -0.3f, 0.42f), 0.045f).Beam(new Vector3(e * 0.14f, -0.05f, 0.5f), new Vector3(e * 0.4f, -0.28f, 0.45f), 0.04f);
                // Swept fins, folded against the hull until now.
                frame.Beam(new Vector3(e * 0.17f, 0.1f, 0.28f), new Vector3(e * 0.31f, 0.13f, 0.62f), 0.03f);
            }
            for (int k = 0; k < 6; k++) frame.Beam(Yard.At(k * Mathf.PI / 3f, 0.17f, 0.35f + 0.06f * k), Yard.At((k + 1) * Mathf.PI / 3f, 0.17f, 0.41f + 0.06f * k), 0.022f);
            Forms.Put(needle, "Hull", hull, Plated(Gun * 1.25f));
            Forms.Put(needle, "Blades", trim, Plated(Navy * 1.5f, 1f));
            Forms.Put(needle, "Frame", frame, Plated(Dark * 1.3f, 0.8f));
            Forms.Put(needle, "Slits", lit, Look.Glow(Amber, 1.7f));

            for (int i = 0; i < Lines; i++) Winch(i);
            Guard(new Paid { Of = this }, System.Array.ConvertAll(plates, l => l.Reel));
            // A glow and not plate, so that a slack line can't kill: where one does, the marks say so.
            cables = new Weave(transform, "Cables", Look.Glow(new Color(0.42f, 0.36f, 0.28f), 0.7f));
            needle.gameObject.SetActive(false);
        }

        /// <summary>A cable drum on the hull, the grapple on its cable, and the piece of old plating that the grapple has hold of.</summary>
        void Winch(int i)
        {
            var l = plates[i] = new Plate();
            float a = (45f + 90f * i) * Mathf.Deg2Rad;
            l.Winch = Smith.Node(needle, "Winch", new Vector3(Mathf.Cos(a) * 0.27f, 0.07f + Mathf.Sin(a) * 0.24f, 0.02f));
            l.Winch.localRotation = Forge.Turn(a * Mathf.Rad2Deg - 90f);
            Forms.Put(l.Winch, "Bracket", new Sculpt().Beam(new Vector3(-0.085f, -0.12f, 0f), new Vector3(-0.085f, 0.02f, 0f), 0.028f).Beam(new Vector3(0.085f, -0.12f, 0f), new Vector3(0.085f, 0.02f, 0f), 0.028f), Plated(Dark * 1.5f, 0.6f));
            Quaternion lie = Quaternion.Euler(0f, 0f, 90f);
            Forms.Put(l.Winch, "Drum", new Sculpt().Lathe(new[] { new Vector2(0f, -0.075f), new Vector2(0.085f, -0.075f), new Vector2(0.085f, -0.06f), new Vector2(0.05f, -0.055f), new Vector2(0.05f, 0.055f), new Vector2(0.085f, 0.06f), new Vector2(0.085f, 0.075f), new Vector2(0f, 0.075f) }, 16, Vector3.zero, lie), Plated(Rust * 1.4f, 0.6f));
            Part p = l.Reel = WeakPoint("Winch " + (i + 1), a, 0.3f, 12, Amber, 0.3f, 0f, 1.1f);
            p.Form = 2;
            p.Targetable = false;
            Ride(p, l.Winch);
            const float W = 6.6f * Size * 0.67f;
            var hot = new Sculpt();
            for (int k = -2; k <= 2; k++) hot.Lathe(new[] { new Vector2(0.052f * W, (k * 0.02f - 0.007f) * W), new Vector2(0.066f * W, k * 0.02f * W), new Vector2(0.052f * W, (k * 0.02f + 0.007f) * W) }, 16, Vector3.zero, lie);
            Lamp(p.T, hot.Done("cormorant winch"), Vector3.zero);
            p.T.gameObject.SetActive(false);

            l.Hook = NewNode("Grapple");
            var claw = new Sculpt().Lathe(new[] { new Vector2(0f, -0.4f), new Vector2(0.2f, -0.34f), new Vector2(0.3f, 0f), new Vector2(0.17f, 0.4f), new Vector2(0f, 0.5f) }, 12, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            for (int k = 0; k < 4; k++) { Vector3 o = Forge.Turn(k * 90f + 45f) * Vector3.up; claw.Limb(new[] { o * 0.15f, o * 0.6f + Vector3.back * 0.2f, o * 0.72f + Vector3.back * 0.6f, o * 0.35f + Vector3.back * 0.95f }, new[] { 0.12f, 0.13f, 0.1f, 0f }, 7, 4); }
            Forms.Put(l.Hook, "Claw", claw, Plated(Bone * 1.1f, 0.6f));
            l.Hook.gameObject.SetActive(false);

            // Three courses of plate still riveted to the ribs they were on, one edge torn.
            l.T = NewNode("Old Plate");
            Sculpt face = new Sculpt(), ribs = new Sculpt(), mark = new Sculpt();
            for (int k = -1; k <= 1; k++)
            {
                float h = Forms.Hash(k + 2, i);
                face.Box(new Vector3(0.9f * k, 0.16f * (h - 0.5f), 0.09f * k), new Vector3(0.98f, 2.2f + 0.7f * h, 0.17f), Quaternion.Euler(4f * (h - 0.5f), 7f * k, 3f * (h - 0.5f)));
                ribs.Beam(new Vector3(-1.4f, 0.8f * k, 0.2f), new Vector3(1.4f, 0.8f * k + 0.1f, 0.2f), 0.2f).Rivets(new Vector3(0.9f * k - 0.38f, 1f, -0.1f), new Vector3(0.9f * k - 0.38f, -1f, -0.1f), 6, 0.06f);
                ribs.Thorn(new Vector3(1.3f, 0.7f * k, 0f), new Vector3(1.78f, 0.7f * k + 0.3f * (h - 0.5f), 0.1f), Vector3.zero, 0.2f);
            }
            for (int k = 0; k < 4; k++) mark.Box(new Vector3(-1.1f + 0.72f * k, -1.05f, -0.1f), new Vector3(0.36f, 0.32f, 0.06f), Forge.Turn(24f));
            Forms.Put(l.T, "Plate", face, Plated(i == 0 ? Navy * 1.3f : i == 1 ? Rust : i == 2 ? Gun : Bone * 0.85f, 1f));
            Forms.Put(l.T, "Ribs", ribs, Plated(Dark * 1.2f, 0.8f));
            Forms.Put(l.T, "Marks", mark, Skins.Of(Surface.Hazard, new Color(0.4f, 0.31f, 0.1f), 0.5f, 0.08f));
            l.T.gameObject.SetActive(false);
            l.Is = Tow.Gone;
        }

        // ---------------------------------------------------------------- the change

        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Guard(new Astern { Of = this }, Core);
            open.Hide();
            beam.enabled = false;
            cutting = 0f;
            ship.gameObject.SetActive(true);
            wantYaw = Quarter; wantSpread = 0.7f; wantBank = 0f;
            StartCoroutine(Glide(1f, BodyAngle, 0f, Z));
            // It chokes: no thrust, one light after another out, and then charges along every seam of the plating, bow to stern.
            AudioHub.I.Play(Sfx.Hit, 1f, 0.3f);
            yield return Wait(0.35f);
            for (int k = 0; k < 9; k++)
            {
                Vector3 at = ship.TransformPoint(new Vector3((k % 2 == 0 ? 0.3f : -0.3f) * (0.5f + 0.06f * k), 0.35f - 0.1f * (k % 3), -1f + 0.17f * k));
                Vfx.I.Fireball(at, 0.7f, Amber);
                Effects.I.Sparks(at, Amber, 5);
                roll.Kick(k % 2 == 0 ? 40f : -40f);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.7f + 0.06f * k);
                Juice.I.Shake(0.08f);
                yield return Wait(0.09f);
            }
            yield return Wait(0.12f);
            // All of it at once.
            Salvo();
            StartCoroutine(Turnover());
            yield return Wait(0.75f);
            // The four best pieces don't get far.
            for (int i = 0; i < Lines; i++)
            {
                Plate l = plates[i];
                l.Hook.gameObject.SetActive(true);
                l.Reel.T.gameObject.SetActive(true);
                l.Clock = 0f;
                l.Taut = 0f;
                float from = 0f;
                AudioHub.I.Play(Sfx.Flick, 0.8f, 0.7f + 0.08f * i);
                StartCoroutine(Become.Over(0.28f, t => { l.Taut = t; if (from == 0f && t >= 1f) { from = 1f; l.Drift *= 0.05f; Effects.I.Sparks(l.T.position, Amber, 8); AudioHub.I.Play(Sfx.Hit, 0.8f, 0.6f); roll.Kick(30f); } }));
                yield return Wait(0.13f);
            }
            yield return Wait(0.35f);
            foreach (Plate l in plates) Recall(l, 0.75f);
            AudioHub.I.Play(Sfx.Roll, 0.8f, 1.2f);
            yield return Wait(0.8f);
            wantSpread = 0.12f;
            Juice.I.Shake(0.15f);
            yield return Wait(0.45f);
            foreach (Plate l in plates) l.Reel.Targetable = true;
        }

        void Salvo()
        {
            free = true;
            Vector3 at = CentrePos;
            Vfx.I.Fireball(at, 4.4f, Amber);
            Effects.I.Shock(at, Amber, 14f, 0.6f);
            Breakup.I.Wreck(wreck, at, new Vector3(0f, 0f, 9f), 2f, 2.4f, 0.4f, 90);
            wreck.gameObject.SetActive(false);
            yoke.gameObject.SetActive(false);
            dish.gameObject.SetActive(false);
            Breakup.I.Wreck(tower, tower.TransformPoint(new Vector3(0.2f, 0.5f, 0.2f)), new Vector3(3f, 7f, 9f), 0.9f, 2.6f, 0.6f, 14);
            tower.gameObject.SetActive(false);
            needle.gameObject.SetActive(true);
            for (int i = 0; i < Lines; i++)
            {
                Plate l = plates[i];
                Vector3 way = Yard.At((45f + 90f * i) * Mathf.Deg2Rad, 1f);
                l.Is = Tow.Loose;
                l.T.gameObject.SetActive(true);
                l.T.SetPositionAndRotation(at + way * 1.9f, Quaternion.LookRotation(way) * Forge.Turn(40f * i));
                l.Drift = way * 7f + Vector3.forward * (1f + i);
                l.Spin = i % 2 == 0 ? 170f : -140f;
            }
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.7f);
            Juice.I.Shake(0.9f); Juice.I.Flash(Amber, 0.3f); Juice.I.Kick(3f);
        }

        /// <summary>Out of the smoke, right over once, and level.</summary>
        IEnumerator Turnover()
        {
            yield return Become.Over(1.15f, t => { lean = 360f * Become.Heavy(t, 0f, 0.9f); shed = Mathf.Sin(t * Mathf.PI); });
            lean = 0f; shed = 0f;
        }

        // ---------------------------------------------------------------- how it flies

        void PoseLean(float dt, float t)
        {
            burning -= dt;
            float was = yaw;
            if (State != St.Dying)
            {
                CoreOpen = !Turning && burning > 0f && yaw > 120f;
                if (Core.Hp < health) { sway.Kick(1.1f); roll.Kick(Random.Range(-30f, 30f)); }
                health = Core.Hp;
                yaw = Mathf.MoveTowards(yaw, wantYaw, dt * 330f);
                float face = yaw <= Quarter ? yaw * Mathf.Sin(t * 0.5f) : yaw, bob = Mathf.Sin(t * 1.7f), pull = burning > 0f && yaw > 120f ? 1f : 0f;
                float bank = roll.To(wantBank + (yaw - was) / Mathf.Max(dt, 0.001f) * 0.16f, dt, 70f, 10f);
                // Light now: it is never quite still, and hauling, it shakes from end to end.
                ship.localPosition = new Vector3(0.4f * Mathf.Sin(t * 1.1f), 0.3f * bob, -3f * shed + 0.4f * sway.To(0f, dt, 60f, 7f)) + Random.insideUnitSphere * (0.07f * pull);
                ship.localRotation = Quaternion.Euler(0f, 0f, bank + lean + moorRoll) * Quaternion.Euler(pitch.To(3f * bob + 7f * pull, dt, 40f, 7f), face, 0f);
                Work(dt, t);
                Core.T.position = ship.TransformPoint(Engine);
                Core.T.rotation = ship.rotation * Quaternion.Euler(0f, 0f, t * (CoreOpen ? 700f : 160f));
                for (int s = 0; s < 2; s++)
                {
                    Quaternion aim = yaw < 90f ? Quaternion.LookRotation(turrets[s].position - G.Player.Position) : ship.rotation;
                    turrets[s].rotation = Quaternion.Slerp(turrets[s].rotation, aim, 1f - Mathf.Exp(-dt * 9f));
                    turrets[s].localPosition = new Vector3((s == 0 ? -1f : 1f) * 0.19f, -0.06f, -0.52f + 0.4f * recoil[s].To(0f, dt, 160f, 13f));
                }
                Look.Fade(flare, Drive * (pull > 0f ? 0.32f + 0.08f * Mathf.Sin(t * 40f) : 0.75f), Color.black, 0.999f);
                if (free) Body.Radius = Mathf.MoveTowards(Body.Radius, 2.3f, dt * 2f);
            }
            if (!free) return;
            cables.Clear();
            foreach (Plate l in plates) if (l.Is != Tow.Gone) { Carry(l, dt); Cable(l, t); }
            cables.Done();
        }

        /// <summary>Where a plate rides when it is in: close against the hull over its own winch, like a shoulder.</summary>
        void Station(Plate l, out Vector3 at, out Quaternion turn)
        {
            Vector3 up = l.Winch.up;
            at = l.Winch.position + up * 1.15f + ship.forward * 0.6f;
            turn = Quaternion.LookRotation(-up, ship.forward) * Quaternion.Euler(-9f, 0f, 0f);
        }

        void Carry(Plate l, float dt)
        {
            l.Clock += dt;
            Vector3 before = l.T.position;
            bool slack = l.Is == Tow.Astern || l.Is == Tow.Out && l.Clock > l.Due || l.Is == Tow.Hauled && l.Due - l.Clock > 0.42f;
            l.Wide = Mathf.MoveTowards(l.Wide, slack ? 1f : 0f, dt * 5f);
            switch (l.Is)
            {
                case Tow.Loose:
                    l.T.position += l.Drift * dt;
                    l.T.Rotate(l.Spin * dt * 0.4f, 0f, l.Spin * dt, Space.Self);
                    if (!l.Reel.Alive && l.T.position.z > 60f) { l.Is = Tow.Gone; l.T.gameObject.SetActive(false); }
                    break;
                case Tow.Home:
                {
                    Station(l, out Vector3 at, out Quaternion turn);
                    float k = Tunnel.EaseInOut(l.Clock / Mathf.Max(0.05f, l.Due));
                    l.T.SetPositionAndRotation(Vector3.Lerp(l.From, at, k), Quaternion.Slerp(l.FromTurn, turn, k));
                    break;
                }
                case Tow.Out:
                {
                    // Swung back, let go, and it comes flat on and turning, down the line to its lane and on past you.
                    float k = l.Clock / l.Due, back = Mathf.Sin(Mathf.Clamp01(k / 0.3f) * Mathf.PI), go = Mathf.Clamp01((k - 0.25f) / 0.75f);
                    Vector3 to = Tunnel.Ring(l.Lane);
                    if (k < 1f) l.T.position = Vector3.Lerp(l.From, to, go * go * 0.35f + go * 0.65f) + new Vector3(l.From.x - CentrePos.x, l.From.y - CentrePos.y, 1.5f) * (0.5f * back);
                    else l.T.position += Vector3.back * (44f * dt);
                    l.T.rotation = Quaternion.Slerp(l.T.rotation, Quaternion.LookRotation(Vector3.forward, Quaternion.Euler(0f, 0f, l.Clock * 540f) * Vector3.up), 1f - Mathf.Exp(-9f * dt));
                    if (l.T.position.z < Behind) { l.T.position = new Vector3(l.T.position.x, l.T.position.y, Behind); l.Is = Tow.Astern; l.Clock = 0f; Juice.I.Shake(0.1f); AudioHub.I.Play(Sfx.Hit, 0.5f, 0.5f); }
                    break;
                }
                case Tow.Astern:
                    l.T.Rotate(0f, 0f, 60f * dt, Space.Self);
                    break;
                case Tow.Hauled:
                {
                    // It is dragged across to its lane out of sight behind you, and then the cable takes it.
                    const float Rush = 0.42f;
                    float left = l.Due - l.Clock;
                    Vector3 wait = Tunnel.Ring(l.Lane) + Vector3.forward * Behind;
                    if (left > Rush) l.T.position = Vector3.Lerp(l.From, wait, Tunnel.EaseInOut(l.Clock / Mathf.Max(0.1f, l.Due - Rush)));
                    else if (left > 0f) { float k = 1f - left / Rush; l.T.position = Vector3.Lerp(wait, Tunnel.Ring(l.Lane), k * k); }
                    else
                    {
                        l.T.position = Vector3.MoveTowards(l.T.position, l.Winch.position, 60f * dt);
                        if (l.T.position.z > 6f) Recall(l, 0.45f);
                    }
                    l.T.rotation = Quaternion.Slerp(l.T.rotation, Quaternion.LookRotation(Vector3.back, Quaternion.Euler(0f, 0f, l.Clock * -400f) * Vector3.up), 1f - Mathf.Exp(-9f * dt));
                    if (left < Rush && Random.value < 0.6f) Effects.I.Sparks(l.T.position, Amber, 1);
                    break;
                }
                case Tow.Wall:
                {
                    // Out wide at its own depth, forward outside the ring, and edge on into the rock.
                    float a = l.Run != null ? l.Run.At() : l.Lane, k = Mathf.Clamp01(l.Clock / 0.85f);
                    Vector3 wide = Yard.At(a, Wall, 7f), end = Yard.At(a, Wall, -1.4f);
                    l.T.position = k < 0.5f ? Vector3.Lerp(l.From, wide, Tunnel.EaseOut(k * 2f)) : Vector3.Lerp(wide, end, Tunnel.EaseInOut(k * 2f - 1f));
                    l.T.rotation = Quaternion.Slerp(l.T.rotation, Quaternion.LookRotation(Yard.At(a + 1.571f, 1f), Yard.At(a, 1f)), 1f - Mathf.Exp(-8f * dt));
                    if (l.Clock - dt < 0.85f && l.Clock >= 0.85f) { Effects.I.Debris(end, Bone, 6, 1.4f); Effects.I.Sparks(end, Amber, 8); AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f); Juice.I.Shake(0.15f); }
                    if (l.Clock > 0.9f && Random.value < 0.4f) Effects.I.Sparks(end, Amber, 1);
                    break;
                }
            }
            l.Was = (l.T.position - before) / Mathf.Max(dt, 0.004f);
            if (l.Is != Tow.Loose || l.Taut > 0f) l.Winch.GetChild(1).Rotate(Vector3.right, l.Was.magnitude * dt * 30f, Space.Self);
        }

        void Cable(Plate l, float t)
        {
            bool cut = !l.Reel.Alive;
            if (cut || !l.Hook.gameObject.activeSelf) { if (cut && l.Hook.gameObject.activeSelf) l.Hook.position = l.T.position; return; }
            Vector3 from = l.Winch.position, to = l.T.position, way = to - from;
            if (l.Is == Tow.Loose) to = from + way * l.Taut;
            float length = way.magnitude, slack = l.Is == Tow.Astern ? 1.6f : l.Is == Tow.Out ? 0.7f : l.Is == Tow.Home ? 0.15f : 0f, hum = l.Is == Tow.Hauled || l.Is == Tow.Wall ? 0.09f : 0f;
            Vector3 across = Vector3.Cross(way, Vector3.up).normalized;
            for (int i = 0; i < Links; i++)
            {
                float u = i / (Links - 1f), s = Mathf.Sin(u * Mathf.PI);
                run[i] = transform.InverseTransformPoint(Vector3.Lerp(from, to, u) + Vector3.down * (slack * s) + across * (hum * s * Mathf.Sin(t * 55f + l.Lane) + 0.4f * slack * s * Mathf.Sin(t * 5f - u * 7f)));
                // A line gone slack behind you hangs outside the ring, and comes in to its lane only with what is on it.
                Vector3 at = run[i] = transform.TransformPoint(run[i]);
                float near = l.Wide * Mathf.Clamp01((9f - at.z) / 5f) * Mathf.Clamp01((at.z - Behind) / 4f), r = new Vector2(at.x, at.y).magnitude;
                if (near > 0f && r < 11.4f) { Vector2 way2 = r > 0.5f ? new Vector2(at.x, at.y) / r : (Vector2)Yard.At(l.Lane, 1f); run[i] = new Vector3(way2.x, way2.y, 0f) * Mathf.Lerp(r, 11.4f, near) + Vector3.forward * at.z; }
                run[i] = transform.InverseTransformPoint(run[i]);
                runWide[i] = 0.085f;
            }
            Sinew.Limb(cables, run, runWide, 5);
            l.Hook.position = to;
            if (length > 0.1f) l.Hook.rotation = Quaternion.LookRotation(-way);
        }

        void Recall(Plate l, float seconds)
        {
            if (l.Is == Tow.Gone || !l.Reel.Alive) return;
            l.Is = Tow.Home; l.From = l.T.position; l.FromTurn = l.T.rotation; l.Clock = 0f; l.Due = seconds; l.Run = null;
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            float way = Random.value < 0.5f ? 1f : -1f;
            yield return Strafe(way);
            if (Held() == 0) { yield return Bare(); yield break; }
            yield return Cast(way);
            yield return Haul(way);
            yield return Moor(-way);
            yield return Cast(-way);
            yield return Haul(-way);
        }

        int Held() { int n = 0; foreach (Plate l in plates) if (l.Reel.Alive) n++; return n; }

        /// <summary>Quick across the gorge, banked right over, guns going.</summary>
        IEnumerator Strafe(float way)
        {
            for (int n = 0; n < (Halved ? 3 : 2); n++)
            {
                float side = n % 2 == 0 ? way : -way, to = G.Player.Angle + side * 1.2f;
                wantBank = -48f * side;
                AudioHub.I.Play(Sfx.WallPass, 0.5f, 1.3f);
                StartCoroutine(Glide(0.75f, to, 0.5f, Z - 1.5f + 3f * (n % 2)));
                for (int i = 0; i < 4; i++)
                {
                    if (PlayerReady) G.Shots.FireEnemy(Muzzle(i % 2), G.Player.Angle, 16f, 1.1f);
                    Vfx.I.Wake(Muzzle(i % 2), Amber, 1.6f);
                    recoil[i % 2].Kick(1.6f);
                    AudioHub.I.Play(Sfx.Hit, 0.45f, 0.8f);
                    yield return Wait(0.2f);
                }
            }
            wantBank = 0f;
        }

        /// <summary>The plates, one after another, each to where you are when it lets go.</summary>
        IEnumerator Cast(float way)
        {
            yield return Glide(0.5f, BodyAngle, 0.15f, Z);
            int most = Halved ? 4 : 3;
            foreach (Plate l in plates)
            {
                if (!l.Reel.Alive || l.Is != Tow.Home || most-- == 0) continue;
                float lane = G.Player.Angle + way * Random.Range(-0.05f, 0.3f);
                l.Is = Tow.Out; l.From = l.T.position; l.Clock = 0f; l.Lane = lane;
                l.Run = LimbFall.Create(G.HazardRoot, 1.1f, 0.14f, 6f, 10f, 1.35f, _ => lane);
                l.Due = l.Run.Until;
                G.AddHazard(l.Run);
                roll.Kick(way * 90f); sway.Kick(3f);
                AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.9f);
                yield return Wait(Halved ? 0.42f : 0.5f);
            }
            yield return Wait(1.1f);
        }

        /// <summary>It comes about and burns. The cables come up out of slack, and what is on the ends of them comes back up the gorge behind you.</summary>
        IEnumerator Haul(float way)
        {
            wantYaw = 180f; wantSpread = 0.3f;
            AudioHub.I.Play(Sfx.PowerUp, 0.8f, 0.6f);
            yield return Wait(0.6f);
            burning = Halved ? 3.4f : 3.8f;
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.5f);
            LimbFall last = null;
            foreach (Plate l in plates)
            {
                if (!l.Reel.Alive || l.Is != Tow.Astern) continue;
                float lane = G.Player.Angle + way * 0.35f;
                l.Is = Tow.Hauled; l.From = l.T.position; l.Clock = 0f; l.Lane = lane;
                last = l.Run = LimbFall.Create(G.HazardRoot, 1.15f, 0.14f, 6f, 10f, 1.35f, _ => lane);
                l.Due = l.Run.Until;
                G.AddHazard(l.Run);
                AudioHub.I.Play(Sfx.Hit, 0.7f, 0.35f);
                sway.Kick(-3f);
                yield return Wait(Halved ? 0.5f : 0.65f);
            }
            if (last != null) yield return Until(last);
            while (burning > 0f) yield return null;
            wantYaw = Quarter; wantSpread = 0.12f;
            yield return Wait(0.55f);
        }

        /// <summary>Every plate it has left into the sides of the gorge, and it winds itself round between them on the cables.</summary>
        IEnumerator Moor(float way)
        {
            int many = Held();
            if (many == 0) yield break;
            Warn();
            StartCoroutine(Glide(0.9f, BodyAngle, 0f, 7f));
            const float warn = 1.45f, ramp = 0.7f;
            float hold = Halved ? 3.6f : 3f, rate = way * (Halved ? 1.35f : 1.05f), from = G.Player.Angle + Mathf.PI / many;
            float Turned(float t) { float k = Mathf.Min(t, ramp); return rate * (k * k / (2f * ramp) + Mathf.Max(0f, t - ramp)); }
            LimbFall any = null;
            int n = 0;
            foreach (Plate l in plates)
            {
                if (!l.Reel.Alive) continue;
                float a = from + n++ * Tunnel.TwoPi / many;
                l.Is = Tow.Wall; l.From = l.T.position; l.Clock = 0f; l.Lane = a;
                any = l.Run = LimbFall.Create(G.HazardRoot, warn, hold, 2.6f, 13f, 0.3f, t => a + Turned(t));
                G.AddHazard(l.Run);
                AudioHub.I.Play(Sfx.Flick, 0.8f, 0.7f);
            }
            yield return Wait(warn);
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.8f);
            float shot = 0.6f;
            while (any != null && !any.Over)
            {
                moorRoll = Turned(-any.Until) * Mathf.Rad2Deg;
                if ((shot -= Time.deltaTime) <= 0f) { shot = Halved ? 0.5f : 0.75f; StartCoroutine(AimedBurst(() => Muzzle(0), 1, 0.1f, 13f)); recoil[0].Kick(1.4f); }
                yield return null;
            }
            foreach (Plate l in plates) if (l.Is == Tow.Wall) { Effects.I.Debris(l.T.position, Bone, 4, 1.2f); Unwall(l); }
            float turned = Mathf.DeltaAngle(0f, moorRoll);
            StartCoroutine(Become.Over(0.7f, t => moorRoll = turned * (1f - Tunnel.EaseInOut(t))));
            yield return Glide(0.8f, BodyAngle, 0f, Z);
            yield return Wait(0.3f);
        }

        /// <summary>Back in the way it went out: outside the ring until it is past it.</summary>
        void Unwall(Plate l)
        {
            Plate mine = l;
            Vector3 at = l.T.position;
            l.Is = Tow.Loose; l.Drift = Vector3.zero; l.Taut = 1f;
            StartCoroutine(Become.Over(0.35f, t =>
            {
                if (mine.Is != Tow.Loose || !mine.Reel.Alive) return;
                mine.T.position = Vector3.Lerp(at, new Vector3(at.x, at.y, 7f), Tunnel.EaseInOut(t));
                if (t >= 1f) Recall(mine, 0.6f);
            }));
        }

        /// <summary>No cable left: the torch, close to, and then it has to turn its back to cool.</summary>
        IEnumerator Bare()
        {
            cutting = 1f;
            yield return Glide(0.6f, BodyAngle, 0f, Z);
            float way = Random.value < 0.5f ? -1f : 1f;
            yield return Until(Cone(G.Player.Angle - way * 1.1f, 0.2f, way * 2.4f, 1.6f, Torch, 0.9f));
            cutting = 0f;
            wantYaw = 180f;
            yield return Wait(0.6f);
            burning = 2.6f;
            for (int i = 0; i < 2; i++) { Wave(Drive, 0.9f, 0.6f, 0.5f, G.Player.Angle + 0.9f, G.Player.Angle - 1.6f); yield return Wait(1.3f); }
            wantYaw = Quarter;
            yield return Wait(0.5f);
        }

        protected override void OnPartDestroyed(Part p)
        {
            foreach (Plate l in plates)
            {
                if (l.Reel != p) continue;
                Become.Give(l.Winch.position, Amber, 1.6f);
                if (l.Run != null && !l.Run.Dead) l.Run.LetGo();
                // Whatever was on the end of it goes on the way it was going, but never back across the ring.
                Vector3 at = l.T.position;
                float r = new Vector2(at.x, at.y).magnitude;
                l.Hook.gameObject.SetActive(false);
                if (at.z < 6f) { Breakup.I.Wreck(l.T, at, new Vector3(at.x, at.y, 0f) * (8f / Mathf.Max(1f, r)) + Vector3.back * 6f, 1.1f, 1.5f, 0f, 9, 0f); l.T.gameObject.SetActive(false); l.Is = Tow.Gone; }
                else { l.Is = Tow.Loose; l.Drift = new Vector3(at.x, at.y, 0f) * 0.5f + Vector3.forward * 12f; l.Spin = 200f; }
                roll.Kick(140f); sway.Kick(4f);
            }
        }

        protected override void OnSecondHalved()
        {
            Tear(1);
            roll.Kick(200f); sway.Kick(6f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>The cables part one after another with the load still on them. Then it does what it always meant to.</summary>
        IEnumerator CutLoose()
        {
            foreach (Plate l in plates)
            {
                if (l.Is == Tow.Gone || !l.Reel.Alive) continue;
                l.Reel.Alive = false;
                OnPartDestroyed(l.Reel);
                yield return Wait(0.16f);
            }
            cables.Clear(); cables.Done();
            moorRoll = 0f;
        }
    }
}
