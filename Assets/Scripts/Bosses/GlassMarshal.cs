using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Stage 12: the GLASS MARSHAL, flagship of the Hask Dominion. A long, thin, black command ship inside a crown of eight violet mirror
    /// plates, each on a jointed arm with a gun behind it. A plate swings aside for its gun to fire, and four of them together turn the light
    /// of the battle on the ring. Then it throws all eight, four and then the four between, end-on through the ring, and calls them back the
    /// long way round behind itself. While they are gone there is nothing between you and the hull. When the hull goes the plates go to
    /// pieces, and it fights on with the pieces: GlassMarshal.Second.cs (RSG-T313).
    /// </summary>
    public sealed partial class GlassMarshal : KitBoss
    {
        static readonly Color Bare = new Color(0.35f, 1f, 0.82f), Violet = new Color(0.62f, 0.4f, 1f), Pale = new Color(0.82f, 0.72f, 1f);
        const int Plates = 8;
        const float Bone = 2.4f, Rim = 3.6f, HalfWide = 1.3f, HalfLong = 2.3f;
        const float Out = 1.15f, Return = 1.35f;       // seconds a plate takes to go through the ring, and to come back

        enum Where { Held, Out, Gone, Coming, Lost }

        sealed class Plate
        {
            public Transform T, Muzzle;
            public Skeleton.Limb Arm;
            public Skeleton.Turret Gun;
            public Where At;
            public float Aside, Glare, Drawn;       // seconds left swung clear of its gun, turned to the light, or drawn back to throw
            public float Clock, Lane, From, Late;
            public Vector3 Start;
            public Quaternion Turn;
        }

        readonly Plate[] plates = new Plate[Plates];
        Skeleton.Float frame;
        Transform body, crown, seat, backlight;
        Shards shards;
        Material black, trim, steel, dark, deep, mid, bright, edge;
        float turn = 0.24f;
        int first;

        public override float Z => 18f;
        protected override float Uptime => 0.36f;
        protected override bool HullTurns => false;

        // ---------------------------------------------------------------- the body

        protected override void Build()
        {
            Body.Radius = 3.2f;
            black = Skins.Of(Surface.Plate, new Color(0.13f, 0.125f, 0.16f), 1.8f, 0.03f);
            trim = Skins.Of(Surface.Plate, new Color(0.27f, 0.2f, 0.4f), 1.4f, 0.04f);
            steel = Skins.Of(Surface.Plate, new Color(0.36f, 0.36f, 0.44f), 0.9f, 0.04f);
            dark = Skins.Of(Surface.Plate, new Color(0.09f, 0.09f, 0.115f), 1.1f, 0.03f);
            deep = Look.Lit(new Color(0.2f, 0.1f, 0.42f), 0.1f);
            mid = Look.Lit(new Color(0.42f, 0.25f, 0.78f), 0.12f);
            bright = Look.Lit(new Color(0.76f, 0.66f, 0.98f), 0.16f);
            edge = Look.Glow(Violet, 1.5f);
            backlight = Around.Backlight(NewNode("Light"), new Color(0.5f, 0.42f, 0.95f), 0.46f, R * 4.4f);

            body = NewNode("Flagship");
            Transform ship = flagship = Slipway.Warship(body, "CraizanStar", 3, 22.5f, new Vector3(9.5f, 3.4f, 22.5f), new Color(1.7f, 1.6f, 2.2f), black, trim);
            ship.localPosition = new Vector3(0f, 0.2f, 6.7f);
            BuildHull();
            crown = Slipway.Joint(body, "Crown");
            BuildCrown();
            frame = Bones.Hang(body, 0.5f, 0.65f);
            frame.Breath = 0.14f; frame.Roll = 0.8f;
            for (int i = 0; i < Plates; i++) BuildPlate(i);
            SpinSpeed = turn;
            BuildVeil();
        }

        /// <summary>What the plates hide: a line of heat ports down her back, and the reactor stood up in the middle of them.</summary>
        void BuildHull()
        {
            Transform t = Slipway.Joint(body, "Spine");
            Slipway.Bit(t, "Keel", Foundry.Hull("marshal keel", Slipway.Rib(-3.4f, 0.4f, 0.4f, 0.08f, -0.2f), Slipway.Rib(-1.6f, 1.7f, 1f, 0.3f), Slipway.Rib(2f, 2.4f, 1.5f, 0.4f), Slipway.Rib(8f, 1.8f, 1.1f, 0.3f)), black, new Vector3(0f, -0.1f, 0f));
            Slipway.Bit(t, "Cowl", Slipway.Turned("marshal cowl", 18, 1.4f, 0.7f, -0.1f, 0.86f, -0.5f, 0.98f, -0.6f, 1.12f, -0.3f, 1.3f, 1.4f, 1.35f), steel, new Vector3(0f, 0.35f, -1f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    Slipway.Of("CraizanStar_Wing2", trim).Fill(0.24f, 1.5f - 0.2f * k, 3.2f).Mirror(s < 0).Put(t, new Vector3(s * (0.8f + 0.5f * k), 1.1f - 0.35f * k, 0.8f + k), new Vector3(-14f, s * 10f, s * (-24f - 20f * k)));
                    Slipway.Bit(t, "Spar", Foundry.Rod("marshal spar" + s + k, 6, 0.16f, 0.09f, new Vector3(s * 0.9f, 0.1f, 0.4f + k), new Vector3(s * 2.1f, (k - 1) * 1.3f, 0.7f), new Vector3(s * 3.2f, (k - 1) * 1.7f, 0.9f)), dark);
                }
                Slipway.Of("CraizanStar_Armor1", black).Fill(1.4f, 0.4f, 2.6f).Mirror(s < 0).Put(t, new Vector3(s * 1.15f, 0.3f, -1.5f), new Vector3(8f, 180f, s * -18f));
            }
            Kitbash.Join(t);
            seat = Slipway.Joint(body, "Reactor", new Vector3(0f, 0.35f, -1.35f));
            Heart("Hull", 100, Bare, 0.76f);
            Ride(Core, seat);
            for (int k = 0; k < 4; k++)
                for (int s = -1; s <= 1; s += 2) Lamp(Core.T, MeshKit.Box(new Vector3(0.5f, 0.09f, 0.16f)), new Vector3(s * (1.35f + 0.26f * k), -0.1f - 0.06f * k, 0.1f + 0.4f * k));
        }

        void BuildCrown()
        {
            Transform t = Slipway.Joint(crown, "Ring");
            Slipway.Bit(t, "Race", Slipway.Turned("marshal race", 32, 1.6f, 3.1f, 0.4f, 3.15f, 0.2f, 3.35f, 0.3f, 3.7f, 0.8f, 3.85f, 1.6f, 3.6f), dark);
            Slipway.Bit(t, "Line", Slipway.Turned("marshal line", 32, 0.24f, 3.56f, 0.26f, 3.64f, 0.34f, 3.72f), Look.Glow(Violet, 0.9f));
            for (int i = 0; i < Plates; i++)
            {
                float a = i * Tunnel.TwoPi / Plates, b = a + Mathf.PI / Plates;
                Slipway.Bit(t, "Shoulder", Foundry.Hull("marshal shoulder", Slipway.Rib(0.1f, 0.9f, 0.8f, 0.2f), Slipway.Rib(0.7f, 1.2f, 0.95f, 0.26f), Slipway.Rib(1.7f, 0.8f, 0.6f, 0.2f)), black, Slipway.Polar(a, Rim, 0f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                Slipway.Of("CraizanStar_Wing", trim).Fill(0.2f, 1.3f, 2.4f).Put(t, Slipway.Polar(b, 4.1f, 1.3f), Quaternion.LookRotation(Vector3.forward, Slipway.Polar(b, 1f)).eulerAngles);
            }
            Kitbash.Join(t);
        }

        void BuildPlate(int i)
        {
            float a = i * Tunnel.TwoPi / Plates;
            var p = plates[i] = new Plate();
            Transform upper = Slipway.Joint(crown, "Arm", Slipway.Polar(a, Rim, 0.7f)), lower = Slipway.Joint(upper, "Forearm", new Vector3(0f, 0f, Bone)), hand = Slipway.Joint(lower, "Wrist", new Vector3(0f, 0f, Bone));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.6f, 0.8f, 0.6f).Put(upper);
            Slipway.Bit(upper, "Bone", Foundry.Hull("marshal upper", Slipway.Rib(0.1f, 0.34f, 0.42f, 0.1f), Slipway.Rib(1f, 0.4f, 0.5f, 0.12f), Slipway.Rib(2.2f, 0.28f, 0.34f, 0.08f)), black);
            Slipway.Of("CraizanStar_Detector", trim).Fill(0.3f, 0.3f, 1.7f).Put(upper, new Vector3(0f, 0.3f, 1.1f));
            Slipway.Of("Cylinderical_Joint", steel).Fill(0.48f, 0.66f, 0.48f).Put(lower);
            Slipway.Bit(lower, "Bone", Foundry.Hull("marshal fore", Slipway.Rib(0.1f, 0.28f, 0.34f, 0.08f), Slipway.Rib(1.4f, 0.24f, 0.3f, 0.08f), Slipway.Rib(2.2f, 0.18f, 0.2f, 0.05f)), dark);
            Slipway.Bit(hand, "Clasp", Slipway.Turned("marshal clasp", 10, -0.2f, 0f, -0.2f, 0.26f, 0.1f, 0.42f, 0.24f, 0.4f, 0.24f, 0f), steel);
            Kitbash.Join(lower, hand);
            Kitbash.Join(upper, lower);
            p.Arm = Bones.Arm(upper, lower, hand, 2.4f, 0.85f);
            p.Arm.Elbow = Slipway.Polar(a, 0.8f, 0.6f) + Slipway.Polar(a + Mathf.PI * 0.5f, 0.35f);

            Transform mount = Slipway.Joint(crown, "Gun mount", Slipway.Polar(a, 3.3f, -0.35f), new Vector3(0f, 180f, 0f)), yaw = Slipway.Joint(mount, "Yaw"), barrel = Slipway.Joint(yaw, "Gun");
            Slipway.Works("CraizanStar_TurretBase", 0.34f).Fill(0.8f, 0.7f, 0.7f).Put(yaw);
            Slipway.Bit(barrel, "Barrel", Slipway.Turned("marshal gun", 9, -0.4f, 0f, -0.4f, 0.2f, 0.3f, 0.24f, 0.34f, 0.13f, 1.3f, 0.1f, 1.32f, 0.17f, 1.55f, 0.17f, 1.55f, 0.07f, 1.3f, 0f), steel);
            Kitbash.Join(yaw, barrel);
            p.Muzzle = Slipway.Joint(barrel, "Muzzle", new Vector3(0f, 0f, 1.65f));
            p.Gun = Bones.Gun(yaw, barrel, 60f, 60f, 60f, 260f);

            p.T = NewNode("Plate");
            BuildMirror(p.T);
        }

        /// <summary>One plate: y runs out to its point, +z is its polished face. Bands of light and dark lie slantwise across it, as they do in any mirror.</summary>
        void BuildMirror(Transform t)
        {
            float Wide(float v) => HalfWide * (v < 0.55f ? Mathf.Lerp(0.36f, 1f, Mathf.Sin(v / 0.55f * Mathf.PI * 0.5f)) : Mathf.Lerp(1f, 0.05f, (v - 0.55f) / 0.45f));
            Vector3 At(float u, float v, float share, float lift)
            {
                float x = u * 2f - 1f;
                return new Vector3(x * Wide(v) * share, (v * 2f - 1f) * HalfLong, 0.34f * (1f - x * x * 0.8f) * Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI * 0.8f + 0.3f) + lift);
            }
            Slipway.Bit(t, "Edge", Foundry.Sheet("marshal edge", 4, 9, (u, v) => At(u, v, 1f, -0.12f), (u, v) => 0.05f), edge);
            Slipway.Bit(t, "Plate", Foundry.Sheet("marshal plate", 6, 9, (u, v) => At(u, 0.02f + v * 0.94f, 0.95f, 0f), (u, v) => 0.14f), deep);
            for (int k = 0; k < 4; k++)
            {
                float low = 0.08f + k * 0.21f, high = low + (k % 2 == 0 ? 0.13f : 0.07f);
                Slipway.Bit(t, "Band", Foundry.Sheet("marshal band" + k, 5, 2, (u, v) => { float at = Mathf.Lerp(low, high, v) + (u - 0.5f) * 0.16f; return At(u, Mathf.Clamp(at, 0.02f, 0.95f), 0.9f, 0.13f); }, (u, v) => 0.04f), k % 2 == 0 ? mid : bright);
            }
            Slipway.Bit(t, "Back rib", Foundry.Rod("marshal back rib", 6, 0.13f, 0.05f, new Vector3(0f, -HalfLong * 0.9f, -0.1f), new Vector3(0f, 0f, -0.2f), new Vector3(0f, HalfLong * 0.9f, -0.1f)), black);
            Slipway.Bit(t, "Boss", Slipway.Turned("marshal boss", 10, -0.36f, 0f, -0.36f, 0.3f, -0.1f, 0.44f, 0.1f, 0.44f, 0.1f, 0f), steel);
            Kitbash.Join(t);
        }

        // ---------------------------------------------------------------- how it moves

        float Bearing(int i) => Spin + i * Tunnel.TwoPi / Plates;

        protected override void Pose(float dt)
        {
            Around.Fade(backlight, CurrentZ - Z);
            if (Form == 2) { PoseCrown(dt); return; }
            crown.localRotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg);
            if (State == St.Fight) SpinSpeed = Mathf.MoveTowards(SpinSpeed, turn, 0.9f * dt);
            int held = 0;
            for (int i = 0; i < Plates; i++)
            {
                Plate p = plates[i];
                if (p.At == Where.Lost) continue;
                if (p.At == Where.Held) held++;
                p.Aside -= dt; p.Glare -= dt; p.Drawn -= dt;
                float local = i * Tunnel.TwoPi / Plates;
                bool aside = p.Aside > 0f, glare = p.Glare > 0f, drawn = p.Drawn > 0f;
                p.Arm.Reach = p.At != Where.Held ? Slipway.Polar(local, 4.6f, -2.6f) : aside ? Slipway.Polar(local + 0.22f, 5.5f, -0.9f) : glare ? Slipway.Polar(local, 4.3f, -2.7f) : drawn ? Slipway.Polar(local, 4.1f, -0.9f) : Slipway.Polar(local, 3.55f, -2f);
                if (PlayerReady && State == St.Fight && (aside || p.At != Where.Held)) p.Gun.Track(G.Player.Position); else p.Gun.Rest();
                Fly(p, i, dt, aside, glare, drawn);
            }
            CoreOpen = State == St.Fight && held <= 2;
            frame.Lean = new Vector3(held <= 2 ? -5f : 0f, 0f, 0f);
        }

        /// <summary>Where a plate is: on its arm, going out through the ring, or on the long way back.</summary>
        void Fly(Plate p, int i, float dt, bool aside, bool glare, bool drawn)
        {
            float a = Bearing(i);
            Vector3 outward = body.rotation * Slipway.Polar(a, 1f), hand = p.Arm.Grip.position;
            Vector3 face = aside ? -Slipway.Polar(a + Mathf.PI * 0.5f, 0.9f) + outward * 0.5f + Vector3.back * 0.4f : glare ? Vector3.back + outward * 0.1f : drawn ? outward * 0.9f + Vector3.back * 0.5f : Vector3.back * 0.9f + outward * 0.42f;
            Quaternion rest = Quaternion.LookRotation(face, drawn ? Vector3.back : outward);
            Vector3 seatAt = hand + p.T.forward * 0.36f;
            if (p.At == Where.Held)
            {
                p.T.SetPositionAndRotation(seatAt, Quaternion.Slerp(p.T.rotation, rest, 1f - Mathf.Exp(-9f * dt)));
                return;
            }
            p.Clock += dt;
            if (p.At == Where.Out)
            {
                // It curves onto its lane early and comes down it end-on and dead straight.
                float u = p.Clock / Out, z = Mathf.Lerp(p.Start.z, -9f, u), near = Mathf.Clamp01((p.Start.z - z) / p.Start.z);
                float r0 = new Vector2(p.Start.x, p.Start.y).magnitude, r = Mathf.Lerp(r0, Tunnel.RingRadius, Tunnel.EaseOut(near)) + Mathf.Max(0f, -z) * 0.35f;
                float at = p.From + Tunnel.Delta(p.From, p.Lane) * Tunnel.EaseInOut(Mathf.Clamp01(near / 0.65f));
                Vector3 radial = Slipway.Polar(at, 1f);
                p.T.SetPositionAndRotation(radial * r + new Vector3(0f, 0f, z), Quaternion.Slerp(p.Turn, Quaternion.LookRotation(radial, Vector3.back), Mathf.Clamp01(u * 4f)));
                if (u >= 1f) { p.At = Where.Gone; p.T.gameObject.SetActive(false); }
            }
            else if (p.At == Where.Coming)
            {
                float u = Mathf.Clamp01((p.Clock - p.Late) / Return);
                if (u <= 0f) return;
                // Wide of the ring all the way: past you, round behind the ship, and in to the arm.
                p.T.gameObject.SetActive(true);
                float e = Tunnel.EaseInOut(u);
                Vector3 from = Slipway.Polar(a, 21f, -2f), round = Slipway.Polar(a, 17f, Z + 12f), mark = Vector3.Lerp(from, round, e), to = Vector3.Lerp(round, hand, e), was = p.T.position;
                p.T.position = Vector3.Lerp(mark, to, e);
                Vector3 way = p.T.position - was;
                Quaternion along = way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(-outward, way) : p.T.rotation;
                p.T.rotation = Quaternion.Slerp(along, rest, Mathf.Clamp01((u - 0.72f) / 0.28f));
                if (u < 1f) return;
                p.At = Where.Held;
                p.Arm.Kick(new Vector3(0f, 0f, 4f));
                Effects.I.Sparks(hand, Pale, 4);
                AudioHub.I.Play(Sfx.Ping, 0.5f, 0.8f + 0.06f * i);
            }
        }

        // ---------------------------------------------------------------- the attacks

        /// <summary>The plates in flight. Solid: a roll is no way through one.</summary>
        sealed class Shards : Hazard
        {
            public GlassMarshal Of;

            public override void Tick(float dt, Game game)
            {
                if (Of == null || Of.State != St.Fight) { Remove(); return; }
                PlayerShip ship = game.Player;
                if (!ship.Alive) return;
                foreach (Plate p in Of.plates)
                {
                    if (p.At != Where.Out) continue;
                    Vector3 d = ship.Position - p.T.position;
                    if (Mathf.Abs(d.z) > HalfLong) continue;
                    // It narrows toward its point, which comes first.
                    float wide = HalfWide * Mathf.Clamp01(1.15f + d.z / HalfLong) + HullHalf * 0.8f;
                    if (Mathf.Abs(Vector3.Dot(d, p.T.right)) < wide && Mathf.Abs(Vector3.Dot(d, p.T.forward)) < 0.85f) { game.PlayerCrash(); return; }
                }
            }

            public override bool Threatens(float angle, float within)
            {
                if (Of == null) return false;
                foreach (Plate p in Of.plates)
                {
                    if (p.At != Where.Out && p.Drawn <= 0f) continue;
                    float due = p.At == Where.Out ? Out * (p.Start.z / (p.Start.z + 9f)) - p.Clock : p.Drawn + Out * 0.6f;
                    if (due > -0.2f && due < within + 0.2f && Mathf.Abs(Tunnel.Delta(p.Lane, angle)) < 0.3f) return true;
                }
                return false;
            }

            public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
        }

        /// <summary>Every other plate is drawn back edge-on, then goes. They hold their spacing, so between any two is a quarter of the ring.</summary>
        IEnumerator Throw(int odd, float wind)
        {
            if (shards == null || shards.Dead)
            {
                var go = new GameObject("Shards");
                go.transform.SetParent(G.HazardRoot, false);
                shards = go.AddComponent<Shards>();
                shards.Of = this;
                G.AddHazard(shards);
            }
            float veer = 0.3f * Mathf.Sign(turn);
            for (int i = odd; i < Plates; i += 2) { plates[i].Drawn = wind + 0.1f; plates[i].Lane = Tunnel.Wrap(Bearing(i) + SpinSpeed * wind + veer); }
            AudioHub.I.Play(Sfx.Warning, 0.6f, 1.5f);
            yield return Wait(wind);
            for (int i = odd; i < Plates; i += 2)
            {
                Plate p = plates[i];
                p.Drawn = 0f; p.Clock = 0f;
                p.Start = p.T.position; p.Turn = p.T.rotation; p.From = Tunnel.AngleOf(p.Start);
                p.At = Where.Out;
                p.Arm.Kick(new Vector3(0f, 0f, -7f));
                Effects.I.Sparks(p.Start, Pale, 4);
            }
            frame.Kick(new Vector3(0f, 0f, 3.5f), new Vector3(-10f, 0f, 0f));
            AudioHub.I.Play(Sfx.BigBoom, 0.5f, 1.9f);
            Juice.I.Shake(0.3f);
        }

        void Recall()
        {
            for (int i = 0; i < Plates; i++)
            {
                Plate p = plates[i];
                if (p.At != Where.Gone && p.At != Where.Out) continue;
                p.At = Where.Coming; p.Clock = 0f; p.Late = 0.07f * i;
                p.T.gameObject.SetActive(false);
            }
            AudioHub.I.Play(Sfx.Roll, 0.7f, 0.7f);
        }

        bool All(Where at) => System.Array.TrueForAll(plates, p => p.At == at);

        /// <summary>The plate swings clear, the gun behind it lays on you and fires, and the plate shuts over it again.</summary>
        IEnumerator Snipe(int i, int count, float every, float speed)
        {
            Plate p = plates[i];
            p.Aside = 0.45f + count * every + 0.1f;
            yield return Wait(0.45f);
            for (int k = 0; k < count; k++)
            {
                if (PlayerReady) Shoot(p, G.Player.Angle, speed);
                yield return Wait(every);
            }
        }

        void Shoot(Plate p, float angle, float speed)
        {
            G.Shots.FireEnemy(p.Muzzle.position, angle, speed, 1.1f);
            p.Gun.Fire(0.25f);
            Effects.I.Muzzle(p.Muzzle.position, Violet, 0.8f);
            AudioHub.I.Play(Sfx.Hit, 0.3f, 1.4f);
        }

        /// <summary>The plate that is nearest you, so many places round from it.</summary>
        int Facing(int off) => ((Mathf.RoundToInt((G.Player.Angle - Spin) / (Tunnel.TwoPi / Plates)) + off) % Plates + Plates) % Plates;

        /// <summary>Seven plates swing clear and seven guns fire together. There is nothing coming down the slice where the plate stayed shut.</summary>
        IEnumerator Broadside(float speed)
        {
            int shut = Random.Range(0, Plates);
            for (int i = 0; i < Plates; i++) if (i != shut) plates[i].Aside = 1.1f;
            AudioHub.I.Play(Sfx.Flick, 0.6f, 0.7f);
            yield return Wait(0.75f);
            for (int i = 0; i < Plates; i++)
                if (i != shut) for (int s = -1; s <= 1; s += 2) Shoot(plates[i], Bearing(i) + s * 0.19f, speed);
            frame.Kick(new Vector3(0f, 0f, 2.4f), Vector3.zero);
            yield return Wait(0.45f);
        }

        /// <summary>Four plates turn flat to you and throw the light of the battle down four slices of the ring.</summary>
        IEnumerator Glare()
        {
            int odd = Random.Range(0, 2);
            const float Notice = 1.05f;
            var at = new float[4];
            for (int k = 0; k < 4; k++) { int i = odd + k * 2; plates[i].Glare = Notice + 0.5f; at[k] = Bearing(i) + SpinSpeed * Notice; }
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.9f);
            yield return Until(Slices(0.24f, Pale, Notice, 0.45f, at));
        }

        protected override IEnumerator Round()
        {
            yield return Wait(0.3f);
            for (int k = 0; k < (Halved ? 3 : 2); k++) yield return Snipe(Facing(k == 0 ? 0 : k == 1 ? 2 : -2), 3, 0.15f, 17f);
            yield return Wait(0.35f);
            if (Halved || Random.value < 0.5f) { yield return Glare(); yield return Wait(0.2f); }
            else yield return Broadside(13f);

            first = 1 - first;
            yield return Throw(first, 0.85f);
            yield return Throw(1 - first, Halved ? 0.6f : 0.75f);
            yield return Wait(Out + 0.1f);
            // Bare: her guns do what they can until the plates are home.
            if (Halved) yield return Broadside(13f);
            else yield return Snipe(Facing(0), 3, 0.24f, 16f);
            Recall();
            while (!All(Where.Held)) yield return null;
            turn = -turn;
            yield return Wait(0.35f);
        }

        // ---------------------------------------------------------------- the end

        /// <summary>It lets go of whatever plates it still has, the hull freezes white and cracks, and it all goes to pieces; nothing calls them back.</summary>
        protected override IEnumerator Die()
        {
            SpinSpeed = 0f;
            if (Form == 2) { yield return DieCrowned(); yield break; }
            foreach (Plate p in plates)
            {
                bool seen = p.T.gameObject.activeSelf;
                p.At = Where.Lost;
                if (!seen) continue;
                Vector3 at = p.T.position;
                Bones.Shed(p.T, new Vector3(at.x, at.y, 0f).normalized * 3f + new Vector3(0f, 2f, 3f), 3.5f);
            }
            AudioHub.I.Play(Sfx.Ping, 0.8f, 0.5f);
            Bones.Jolt(1.2f);
            yield return Rupture(0.7f, 0f);
            yield return Shatter(1.2f);
        }
    }
}
