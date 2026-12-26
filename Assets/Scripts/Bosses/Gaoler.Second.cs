using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Gaoler with its cells gone (RSG-T313). It lets every hull go and keeps the chains: three of its booms break off, four come round
    /// square, and from a winch on each it swings a flail as long as itself. The furnace house is blown off from inside by what
    /// was locked up in it, a gun as long as the ship, with the furnace's rods round its breech. A winch is only bare while its chain is run
    /// out, so it can be shot when its flail is on the ring; the rods only while the gun cools.
    /// </summary>
    public sealed partial class Gaoler
    {
        const int Flails = 4, Links = 13;
        const float LinkLong = 1.05f, Close = 11f;
        static readonly int[] Kept = { 0, 2, 4, 5 };

        /// <summary>A winch is bare while its flail is out.</summary>
        sealed class PaidOut : Lock
        {
            public Gaoler Of;
            public override bool Open(Part p) { int i = System.Array.IndexOf(Of.winches, p); return i >= 0 && Of.flails[i].Out > 0f; }
        }

        sealed class Flail
        {
            public Transform Head;
            public PaidLine Chain;
            public Vector3 At, Speed, Lag;
            public LimbFall Blow;
            public float Out, Roll;
            public bool Gone;
        }

        readonly Transform[] booms = new Transform[Blocks], tips = new Transform[Blocks];
        readonly Skeleton.Hinge[] boomJoints = new Skeleton.Hinge[Blocks];
        readonly Flail[] flails = new Flail[Flails];
        readonly Part[] winches = new Part[Flails];
        Transform prow, furnace, rods, gun, barrel, sleeve, muzzle;
        Quaternion shipWas;
        Skeleton.Spring kick, slide;
        float square, armed, loose, gunAt, gunTo, muzzleHeat;
        bool venting;

        public override bool HasSecond => true;
        protected override int SecondCore => 66;
        protected override float SecondUptime => 0.44f;

        void BuildFlails(Material steel, Material pale, Material dark)
        {
            for (int i = 0; i < Blocks; i++) boomJoints[i] = Bones.Bend(booms[i], Vector3.right, -40f, 40f, 1.5f, 0.45f);
            for (int i = 0; i < Flails; i++)
            {
                var f = flails[i] = new Flail();
                Transform chain = NewNode("Flail chain");
                var links = new Transform[Links];
                for (int k = 0; k < Links; k++)
                {
                    links[k] = SiegeYard.Node(chain, "Link", Vector3.zero);
                    for (int e = -1; e <= 1; e += 2)
                        SiegeYard.Put(links[k], "Side", Foundry.Rod("gaoler flail link" + e, 6, 0.13f, 0.13f, new Vector3(0f, 0f, -0.62f), new Vector3(e * 0.27f, 0f, -0.42f), new Vector3(e * 0.27f, 0f, 0.42f), new Vector3(0f, 0f, 0.62f)), k % 3 == 0 ? steel : pale);
                    Kitbash.Join(links[k]);
                }
                f.Chain = new PaidLine(links, LinkLong);
                f.Chain.Hide();
                // What held a cell hull, closed into a fist: the drum, a collar of plate, and studs all over it.
                f.Head = NewNode("Flail head");
                SiegeYard.Put(f.Head, "Drum", Foundry.Lathe("gaoler flail drum", 8, new Vector2(-1.5f, 0f), new Vector2(-1.5f, 0.4f), new Vector2(-0.9f, 0.95f), new Vector2(-0.2f, 1.2f), new Vector2(0.5f, 1.15f), new Vector2(1.05f, 0.7f), new Vector2(1.25f, 0f)), steel);
                SiegeYard.Put(f.Head, "Collar", Foundry.Lathe("gaoler flail collar", 8, new Vector2(-0.75f, 1f), new Vector2(-0.7f, 1.22f), new Vector2(-0.35f, 1.34f), new Vector2(-0.2f, 1.1f)), pale);
                for (int r = 0; r < 2; r++)
                    for (int k = 0; k < 6; k++)
                        SiegeYard.Put(f.Head, "Stud", MeshKit.Pyramid(4, 0.26f, 0.7f), r == 0 ? pale : dark, Quaternion.Euler(0f, 0f, k * 60f + r * 30f) * new Vector3(0f, r == 0 ? 1.12f : 0.8f, r == 0 ? 0.1f : 0.85f), new Vector3(r == 0 ? -90f : -45f, 0f, 0f));
                foreach (Transform c in f.Head) if (c.name == "Stud") { Vector3 o = c.localPosition; c.localRotation = Quaternion.LookRotation(Vector3.back, new Vector3(o.x, o.y, Mathf.Max(0f, o.z - 0.1f))); }
                Kitbash.Join(f.Head);
                f.Head.gameObject.SetActive(false);

                Part p = winches[i] = WeakPoint("Winch " + (i + 1), 0f, 0.36f, 15, Live, 1f, 0f, 1.2f);
                p.Form = 2;
                p.Targetable = false;
                Ride(p, tips[Kept[i]]);
                Transform drum = SiegeYard.Node(p.T, "Winch", Vector3.zero);
                for (int e = -1; e <= 1; e += 2)
                {
                    SiegeYard.Put(drum, "Cheek", Foundry.Lathe("gaoler winch cheek", 10, new Vector2(-0.12f, 0f), new Vector2(-0.12f, 0.95f), new Vector2(0.06f, 1.08f), new Vector2(0.16f, 0.8f), new Vector2(0.16f, 0f)), dark, new Vector3(e * 0.72f, 0f, 0f), new Vector3(0f, e * 90f, 0f));
                    SiegeYard.Put(drum, "Yoke", Foundry.Hull("gaoler winch yoke", new Foundry.Rib(-1.2f, 0.24f, 0.9f, 0.08f), new Foundry.Rib(0f, 0.28f, 1.3f, 0.1f), new Foundry.Rib(0.9f, 0.2f, 0.6f, 0.06f)), pale, new Vector3(e * 0.98f, 0f, -0.2f));
                }
                Kitbash.Join(drum);
                for (int k = 0; k < 3; k++) Lamp(p.T, MeshKit.Prism(10, 0.66f, 0.26f), new Vector3((k - 1) * 0.4f, 0f, 0f)).localRotation = Quaternion.Euler(0f, 90f, 0f);
                p.T.gameObject.SetActive(false);
            }
            Guard(new PaidOut { Of = this }, winches);
            BuildLockedGun(steel, pale, dark);
        }

        /// <summary>Two long rails with a barrel between them, stiffened with hoops; a sleeve over its breech that runs forward to let it cool.</summary>
        void BuildLockedGun(Material steel, Material pale, Material dark)
        {
            gun = SiegeYard.Node(furnace, "Locked gun", new Vector3(0f, 0f, -7.5f));
            barrel = SiegeYard.Node(gun, "Barrel", Vector3.zero);
            SiegeYard.Put(barrel, "Tube", Foundry.Lathe("gaoler gun tube", 12, new Vector2(-1.6f, 0f), new Vector2(-1.6f, 0.8f), new Vector2(-0.4f, 0.9f), new Vector2(0.2f, 0.62f), new Vector2(5.6f, 0.5f), new Vector2(5.7f, 0.78f), new Vector2(6.7f, 0.82f), new Vector2(6.8f, 0.5f), new Vector2(6.3f, 0.34f), new Vector2(4f, 0.3f)), steel);
            for (int e = -1; e <= 1; e += 2)
            {
                SiegeYard.Put(barrel, "Rail", Foundry.Hull("gaoler gun rail", new Foundry.Rib(-1.8f, 0.5f, 1f, 0.1f), new Foundry.Rib(1.5f, 0.42f, 0.9f, 0.1f), new Foundry.Rib(5.2f, 0.3f, 0.5f, 0.08f)), dark, new Vector3(e * 0.82f, 0f, 0f));
                Kitbash.Of("SpaceExcalibur_Thrusters_Big").Paint(Livery.Grey, Black, 0f).Fill(0.5f, 0.5f, 3f).Put(barrel, new Vector3(0f, e * 0.9f, 2f));
            }
            for (int k = 0; k < 4; k++) SiegeYard.Put(barrel, "Hoop", Foundry.Lathe("gaoler gun hoop", 12, new Vector2(-0.16f, 0.5f), new Vector2(-0.16f, 0.8f), new Vector2(0.16f, 0.8f), new Vector2(0.16f, 0.5f)), pale, new Vector3(0f, 0f, 2.6f + 0.9f * k));
            Kitbash.Join(barrel);
            muzzle = SiegeYard.Node(barrel, "Muzzle", new Vector3(0f, 0f, 6.9f));
            sleeve = SiegeYard.Node(barrel, "Sleeve", Vector3.zero);
            SiegeYard.Put(sleeve, "Mantlet", Foundry.Lathe("gaoler mantlet", 8, new Vector2(-1.1f, 1.5f), new Vector2(-1.1f, 1.85f), new Vector2(-0.6f, 2f), new Vector2(0.9f, 1.9f), new Vector2(1.4f, 1.3f), new Vector2(1.4f, 0.95f)), steel);
            for (int k = 0; k < 4; k++) SiegeYard.Put(sleeve, "Strake", Foundry.Hull("gaoler mantlet strake", new Foundry.Rib(-1.2f, 0.5f, 0.3f, 0.06f), new Foundry.Rib(0.9f, 0.4f, 0.26f, 0.06f), new Foundry.Rib(1.5f, 0.2f, 0.16f, 0.04f)), pale, Quaternion.Euler(0f, 0f, k * 90f + 45f) * new Vector3(0f, 1.95f, 0f), new Vector3(0f, 0f, k * 90f + 45f));
            Kitbash.Join(sleeve);
            gun.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- the change

        /// <summary>It opens every coupling and throws the block off; something breaks out of its tower; it takes up its chains.</summary>
        protected override IEnumerator Metamorphosis()
        {
            Become.Clear(G);
            Unlock(null);
            Unguard(Core);          // the lamp opened it before; now it is the gun, when it cools
            Sign(0, Live);
            lamp.Hide();
            shipWas = ship.localRotation;
            for (int i = 0; i < Blocks; i++)
            {
                Transform k = couplings[i].T;
                if (blocks[i].Free) { if (k.gameObject.activeSelf) Drop(k); continue; }
                Vector3 at = k.position;
                Release(blocks[i]);
                Drop(k);
                Become.Give(at, Live, 1f);
                boomJoints[i].Kick(i % 2 == 0 ? 130f : -130f);
                frame.Kick(new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, i % 2 == 0 ? 12f : -12f));
                yield return Wait(0.11f);
            }
            // Three blows from inside the tower, and the third brings the front of it off.
            for (int k = 0; k < 3; k++)
            {
                Effects.I.Sparks(furnace.position + Vector3.back, Flame, 8);
                AudioHub.I.Play(Sfx.BigBoom, 0.4f + 0.15f * k, 0.9f - 0.1f * k);
                frame.Kick(new Vector3(0f, 0f, -2.5f), new Vector3(9f, 0f, 0f));
                Juice.I.Shake(0.15f + 0.1f * k);
                yield return Wait(0.24f);
            }
            Become.Give(furnace.position + Vector3.back * 1.5f, Flame, 2.4f);
            Breakup.I.Wreck(furnace.Find("House"), furnace.position, new Vector3(0f, 2f, 4f), 1.8f, 1.8f, 0.4f, 24);
            furnace.Find("House").gameObject.SetActive(false);
            foreach (Skeleton.Hinge s in shutters) Bones.Shed(s.T, new Vector3(Random.Range(-4f, 4f), 5f, 9f));
            Bones.Shed(prow, new Vector3(0f, -4f, 10f), 3f);
            gun.gameObject.SetActive(true);
            slide.At = 1f;
            foreach (int b in new[] { 1, 3, 6 }) Bones.Shed(booms[b], (Vector3)(Vector2)(tips[b].position - CentrePos).normalized * 6f + new Vector3(0f, 1f, 8f), 3f);
            for (int i = 0; i < Flails; i++) { winches[i].T.gameObject.SetActive(true); winches[i].T.localScale = Vector3.one * 0.05f; }
            AudioHub.I.Play(Sfx.Roll, 0.9f, 0.4f);
            yield return Become.Over(1.35f, t =>
            {
                armed = Become.Heavy(t, 0f, 0.8f);
                square = Become.Part(t, 0.15f, 1f);
                foreach (Part p in winches) p.T.localScale = Vector3.one * Mathf.Max(0.05f, Become.Heavy(t, 0.1f, 0.6f));
            });
            // The chains run out, all four at once, and are brought up short.
            for (int i = 0; i < Flails; i++)
            {
                Flail f = flails[i];
                f.At = tips[Kept[i]].position; f.Speed = Vector3.zero;
                f.Head.gameObject.SetActive(true);
            }
            for (int k = 0; k < 5; k++) AudioHub.I.Play(Sfx.Ping, 0.4f, 0.4f + 0.06f * k);
            loose = 1f;
            yield return Wait(0.75f);
            AudioHub.I.Play(Sfx.BigBoom, 0.8f, 0.55f);
            Juice.I.Shake(0.45f);
            foreach (int b in Kept) boomJoints[b].Kick(110f);
            yield return Wait(0.45f);
            loose = 0f;
            foreach (Part p in winches) p.Targetable = true;
        }

        void Drop(Transform t)
        {
            Breakup.I.Wreck(t, t.position, new Vector3(0f, 0f, 4f), 1.2f, 1.3f, 0.2f, 9);
            t.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- how it moves

        void PoseFlails(float dt)
        {
            bool dying = State == St.Dying;
            foreach (Skeleton.Turret g in guns) g.Track(G.Player.Position);
            foreach (Skeleton.Hinge h in bays) h.Aim = 0f;
            Spin = Tunnel.Wrap(Spin + Mathf.Sin(FightTime * 0.4f) * 0.16f * square * dt);
            for (int i = 0; i < Flails; i++)
            {
                int b = Kept[i];
                float now = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f - (b * Tunnel.TwoPi / Blocks + 0.2f);
                booms[b].parent.localRotation = Quaternion.Euler(0f, 0f, Mathf.Rad2Deg * Tunnel.Wrap(now) * square);
                boomJoints[b].Aim = flails[i].Out > 0f ? 9f : 0f;
            }
            // She turns bow on: the gun looks straight down the lane, and follows you as far as the ship can.
            gunAt = Tunnel.Wrap(gunAt + Tunnel.Delta(gunAt, gunTo) * (1f - Mathf.Exp(-6f * dt)));
            ship.localRotation = Quaternion.Slerp(shipWas, Quaternion.Euler(-4f, 180f, 0f), Mathf.Clamp01(armed));
            Vector3 to = Forge.Polar(gunAt, 1f);
            if (!dying)
            {
                frame.Lean = new Vector3(-to.y * 9f, to.x * 9f, 0f) * armed;
                frame.Shift = new Vector3(0f, -1.4f, 0f) * armed;
            }
            kick.Tick(0f, 1.7f, 0.8f, dt);
            slide.Tick(venting ? 0f : 1f, 2.2f, 0.6f, dt);
            gun.localPosition = new Vector3(0f, 0f, Mathf.LerpUnclamped(-7.5f, -0.4f, armed) + Mathf.Clamp(kick.At, -2.2f, 0.4f));
            sleeve.localPosition = new Vector3(0f, 0f, 0.4f + 2.6f * (1f - slide.At));
            rods.localPosition = new Vector3(0f, 0f, Mathf.Lerp(0.1f, gun.localPosition.z + 0.5f, armed));
            int n = 0;
            foreach (Transform c in Core.T)
            {
                // The rods that stood in the furnace's rack lie round the breech now.
                Vector3 row = new Vector3(-0.9f + 0.6f * n, 0f, 0f), round = Forge.Polar(n * Mathf.PI * 0.5f + 0.785f, 1.22f);
                c.localPosition = Vector3.Lerp(row, round, armed);
                c.localRotation = Quaternion.Slerp(Quaternion.Euler(90f, 0f, 0f), Quaternion.identity, armed);
                n++;
            }
            if (!dying) CoreOpen = !Turning && (venting || Disarmed);
            muzzleHeat = Mathf.MoveTowards(muzzleHeat, 0f, dt * 0.7f);
            Look.Fade(beam, Flame * (CoreOpen ? 0.8f : 0.5f * muzzleHeat), Color.black, 0.999f);
            if (venting && Random.value < dt * 9f) Vfx.I.Burn(rods.position + (Vector3)Random.insideUnitCircle * 1.6f, 1.2f, Random.value);
            for (int i = 0; i < Flails; i++) PoseFlail(i, dt);
        }

        bool Disarmed => System.Array.TrueForAll(flails, f => f.Gone);

        /// <summary>A flail hauled in swings on a short chain below its winch; thrown, it is where its blow says.</summary>
        void PoseFlail(int i, float dt)
        {
            Flail f = flails[i];
            if (f.Gone || !f.Head.gameObject.activeSelf) return;
            Transform winch = tips[Kept[i]];
            f.Out = Mathf.Max(0f, f.Out - dt);
            Vector3 from = winch.position, away = ((Vector3)(Vector2)(from - CentrePos)).normalized, was = f.At;
            float t = FightTime * 1.7f + i * 1.4f, quick = 0.22f;
            Vector3 to = from + (away * 0.7f + Vector3.down * 0.8f).normalized * (2.6f + 2.2f * loose) + new Vector3(Mathf.Sin(t) * 0.7f, 0f, -0.6f + Mathf.Cos(t) * 0.5f);
            if (f.Blow != null && !f.Blow.Over)
            {
                f.Out = 1.3f;
                float left = f.Blow.Until, a = f.Blow.At(0.04f);
                if (left > 0.42f)
                {
                    // Whirled up behind it first, wider and wider.
                    float u = Mathf.Clamp01(1f - (left - 0.42f) / 0.9f), round = left * 9f + i;
                    to = from + away * (1.4f + 2.6f * u) + (Vector3)Forge.Polar(round, 2.2f * u) + Vector3.forward * (2.4f * u);
                    quick = 0.08f;
                }
                else { to = Forge.Polar(a, 8.7f, 0f); quick = Mathf.Lerp(0.035f, 0.12f, Mathf.Clamp01(left / 0.42f)); }
                if (left < 0f && Random.value < 0.4f) Effects.I.Sparks(Tunnel.Ring(a), new Color(1f, 0.7f, 0.35f), 1);
            }
            f.At = Vector3.SmoothDamp(f.At, to, ref f.Speed, quick, 300f, Mathf.Max(dt, 0.0001f));
            f.Lag = Vector3.Lerp(f.Lag, Vector3.ClampMagnitude(-f.Speed * 0.05f, 2.2f), 1f - Mathf.Exp(-8f * dt));
            Vector3 line = f.At - from;
            f.Head.position = f.At;
            f.Roll += f.Speed.magnitude * 14f * dt;
            if (line.sqrMagnitude > 0.01f) f.Head.rotation = Quaternion.LookRotation(line, Vector3.up) * Quaternion.Euler(0f, 0f, f.Roll);
            float slack = Mathf.Clamp(1.1f - line.magnitude * 0.05f, 0.15f, 1f);
            f.Chain.Lay(from, f.At - line.normalized * 1.2f, f.Lag + Vector3.down * slack);
        }

        // ---------------------------------------------------------------- what it does

        protected override IEnumerator SecondRound()
        {
            yield return Glide(1f, 0f, 0f, Close);
            yield return Thrash(Halved ? 5 : 4);
            if (!Disarmed) yield return Windmill();
            yield return Glide(1.1f, 0f, 0f, Z);
            yield return Battery();
        }

        Flail Next(int n)
        {
            for (int k = 0; k < Flails; k++) { Flail f = flails[(n + k) % Flails]; if (!f.Gone && (f.Blow == null || f.Blow.Over)) return f; }
            return null;
        }

        /// <summary>One flail after another comes down where you are; every other one is hauled along the ring before it goes back.</summary>
        IEnumerator Thrash(int count)
        {
            for (int n = 0; n < count; n++)
            {
                Flail f = Next(n);
                if (f == null) { yield return Wait(0.3f); continue; }
                float a = G.Player.Angle, way = Random.value < 0.5f ? 1f : -1f, far = n % 2 == 1 ? 1.25f : 0f, hold = far > 0f ? 0.95f : 0.4f;
                f.Blow = LimbFall.Create(G.HazardRoot, 1.15f, hold, 6.9f, 11f, 1.35f, t => a + way * far * Tunnel.EaseInOut(t / hold));
                G.AddHazard(f.Blow);
                AudioHub.I.Play(Sfx.Roll, 0.5f, 0.9f);
                yield return Wait(Halved ? 0.75f : 0.95f);
            }
            yield return Wait(1.3f);
        }

        /// <summary>Every flail it has comes down at once, square to each other, and they go round the ring like the sails of a mill: go with them.</summary>
        IEnumerator Windmill()
        {
            float way = Random.value < 0.5f ? 1f : -1f, from = G.Player.Angle + Mathf.PI * 0.25f, rate = way * (Halved ? 1.65f : 1.3f);
            const float hold = 3.4f;
            Warn();
            LimbFall last = null;
            for (int i = 0; i < Flails; i++)
            {
                if (flails[i].Gone) continue;
                // Each takes the quarter nearest its own boom, so that no two chains cross.
                float mine = from + Mathf.Round(Tunnel.Wrap(Tunnel.AngleOf(tips[Kept[i]].position) - from) / (Mathf.PI * 0.5f)) * Mathf.PI * 0.5f;
                flails[i].Blow = last = LimbFall.Create(G.HazardRoot, 1.5f, hold, 6.9f, 11f, 1.3f, t => mine + rate * (t * t < 1f ? 0.5f * t * t : t - 0.5f));
                G.AddHazard(last);
            }
            float at = Spin;
            for (float t = 0f; last != null && !last.Over; t += Time.deltaTime)
            {
                // The ring they hang on is dragged round after them.
                float going = Mathf.Max(0f, t - 1.5f);
                Spin = Tunnel.Wrap(at + rate * (going < 1f ? 0.5f * going * going : going - 0.5f));
                yield return null;
            }
            turn = Spin;
            yield return Wait(0.6f);
        }

        /// <summary>The gun: it lays on you, and each round takes out the slice of the lane it is laid on. Then the sleeve runs forward off the hot rods.</summary>
        IEnumerator Battery()
        {
            int rounds = Halved ? 4 : 3;
            for (int n = 0; n < rounds; n++)
            {
                gunTo = G.Player.Angle;
                AudioHub.I.Play(Sfx.PowerUp, 0.5f, 0.45f + 0.08f * n);
                Downpour shot = Column(gunTo, 0.3f, Flame, 0.95f, 0.3f);
                yield return Wait(0.95f);
                if (shot != null) AudioHub.I.Play(Sfx.BigBoom, 0.9f, 0.6f);
                kick.Speed = -26f;
                muzzleHeat = 1f;
                Vfx.I.Fireball(muzzle.position, 1.7f, Flame);
                frame.Kick(new Vector3(0f, 0f, 5f), new Vector3(-20f, 0f, 0f));
                Juice.I.Shake(0.35f);
                yield return Wait(0.25f);
            }
            venting = true;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.5f);
            yield return Wait(0.8f);
            StartCoroutine(Volley(Halved ? 6 : 4, 0.4f, 14f));
            yield return Wait(Halved ? 3.2f : 3.6f);
            venting = Disarmed;
            AudioHub.I.Play(Sfx.Hit, 0.9f, 0.7f);
            yield return Wait(0.3f);
        }

        void WinchGone(Part p)
        {
            int i = System.Array.IndexOf(winches, p);
            if (i < 0) return;
            LoseFlail(i);
            Become.Give(tips[Kept[i]].position, Live, 1.5f);
            boomJoints[Kept[i]].Droop = 24f;
            boomJoints[Kept[i]].Limp = true;
            frame.Kick(Vector3.zero, new Vector3(0f, 0f, 30f * Mathf.Sign(PartPos(p).x)));
            if (Disarmed) venting = true;
        }

        /// <summary>The chain parts at the winch, and it and what is on the end of it fly off the way they were going.</summary>
        void LoseFlail(int i)
        {
            Flail f = flails[i];
            if (f.Gone) return;
            f.Gone = true;
            if (f.Blow != null && !f.Blow.Dead) f.Blow.LetGo();
            if (f.At.z < 5f)
            {
                // Down on the ring it breaks up where it is, so that it can't hurt anyone after it is beaten.
                Breakup.I.Wreck(f.Head, f.At, new Vector3(0f, 0f, 6f), 1.2f, 1.3f, 0.2f, 8);
                f.Head.gameObject.SetActive(false);
            }
            else Bones.Shed(f.Head, Vector3.ClampMagnitude(f.Speed, 7f) + new Vector3(0f, 0f, 8f), 3f);
            Transform chain = f.Chain[0].parent;
            Breakup.I.Wreck(chain, tips[Kept[i]].position, new Vector3(0f, -1f, 5f), 1.2f, 1.5f, 0f, 13, 0f);
            chain.gameObject.SetActive(false);
        }

        protected override void OnSecondHalved()
        {
            Become.Give(ship.TransformPoint(new Vector3(-2.2f, 1f, 0f)), Flame, 2f);
            frame.Kick(new Vector3(-2f, 0f, 2f), new Vector3(10f, 0f, -40f));
        }

        // ---------------------------------------------------------------- the end

        /// <summary>A round goes off in the gun with the sleeve jammed. The chains part one after another as she rolls, and she burns from the breech aft.</summary>
        IEnumerator DieArmed()
        {
            venting = true;
            gunTo = gunAt;
            for (int i = 0; i < Flails; i++)
            {
                if (flails[i].Gone) continue;
                LoseFlail(i);
                AudioHub.I.Play(Sfx.Hit, 0.9f, 0.45f + 0.08f * i);
                frame.Kick(Vector3.zero, new Vector3(0f, 0f, i % 2 == 0 ? 20f : -20f));
                yield return Wait(0.16f);
            }
            kick.Speed = -40f;
            Become.Give(rods.position + Vector3.back, Flame, 3f);
            AudioHub.I.Play(Sfx.BigBoom, 1f, 0.5f);
            Juice.I.Flash(Flame, 0.35f);
            Bones.Shed(sleeve, new Vector3(3f, 6f, 5f), 3f);
            Bones.Shed(barrel, new Vector3(-2f, 4f, 7f), 3f);
            foreach (MeshRenderer r in Core.T.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Look.Lit(Dark);
            float z = CurrentZ;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float e = Tunnel.EaseInOut(t / 2.4f);
                CurrentZ = Mathf.Lerp(z, Z + 3f, e);
                frame.Lean = new Vector3(18f * e, 0f, 48f * e);
                frame.Shift = new Vector3(0f, -1.4f - 3f * e, 2f * e);
                if (Random.value < 0.08f + 0.14f * e) { Vfx.I.Fireball(ship.TransformPoint(new Vector3(Random.Range(-2f, 2f), Random.Range(0f, 4f), Random.Range(-5f, 4f))), Random.Range(0.8f, 1.8f), Flame); AudioHub.I.Play(Sfx.Boom, 0.6f, Random.Range(0.6f, 1f)); }
                yield return null;
            }
            Blast(6f);
        }
    }
}
