using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The jungle planet's boss (RSG-T72): a carnivorous plant the size of a moon's crater, rooted across the canopy.
    /// A huge bloom sits in the middle of the ring, its petals folded shut over a glowing pollen heart, fanned leaves
    /// behind it; six snapping jaw-pods ride round the ring on long thorny stems. Its attacks, each shown first:
    ///   - SNAP: a pod gapes, swings round toward you (a blinking marker on the ring shows its lane), locks on, and
    ///     lunges down to the ring and slams shut. Be elsewhere when it bites.
    ///   - SPIT: the pods gape together and spit seeds at you.
    ///   - LASH: a thorn vine whips round the ring (the shared sweeping beam).
    ///   - POLLEN: the bloom puffs a ring of pollen with one gap.
    /// A pod's hide turns every shot - except while its jaws are open: shoot into its mouth. Kill all six pods and the
    /// petals peel back, laying the heart bare: burn it out to kill the plant.
    /// </summary>
    public sealed class Thornmother : Boss
    {
        public override string Title => "THORNMOTHER";
        public override string Subtitle => "Shoot the jaws while they gape - then burn the open bloom";
        public override float Z => 19f;

        const int PodCount = 6;
        const int PetalCount = 8;
        const int LeafCount = 6;
        const float SnapHalf = 0.22f;      // a bite catches the ship within this angle of its lane

        static readonly Color Stem = new Color(0.2f, 0.38f, 0.12f);
        static readonly Color StemDark = new Color(0.12f, 0.26f, 0.08f);
        static readonly Color JawGreen = new Color(0.5f, 0.75f, 0.2f);
        static readonly Color JawInner = new Color(0.9f, 0.15f, 0.22f);
        static readonly Color Tooth = new Color(0.95f, 0.92f, 0.78f);
        static readonly Color Petal = new Color(0.85f, 0.2f, 0.5f);
        static readonly Color PetalTip = new Color(1f, 0.55f, 0.2f);
        static readonly Color Pollen = new Color(1f, 0.88f, 0.3f);
        static readonly Color LeafColor = new Color(0.14f, 0.42f, 0.14f);

        sealed class Pod
        {
            public Part P;
            public float Rest;                // rest angle relative to the body's spin
            public float Lane;                // world angle it swings to and bites at
            public float Swing;               // 0 at rest, 1 swung onto the lane
            public float Extend;              // 0 at rest, 1 down at the player's ring
            public float Open, OpenTarget;
            public bool Busy, Telegraph, ShowMarker;
            public Transform Head, JawTop, JawBottom, Throat;
            public Transform[] Bones;
            public Transform Marker;
            public MeshRenderer MarkerR;
            public float Phase;
        }

        readonly Pod[] pods = new Pod[PodCount];
        Transform bloom, heart, leaves;
        Transform[] petals;
        Material markerMat, markerHotMat;
        float petalOpen, petalOpenTarget;
        int cycle;
        float lashDir = 1f;

        // ---------------------------------------------------------------- build

        protected override void Build()
        {
            markerMat = Look.Glow(Look.Danger, 0.8f);
            markerHotMat = Look.Glow(Look.Danger, 3f);
            Material stemMat = Look.Lit(Stem, 0.05f);
            Material stemDarkMat = Look.Lit(StemDark);
            Material jawMat = Look.Lit(JawGreen, 0.12f);
            Material innerMat = Look.Glow(JawInner, 1.6f);
            Material toothMat = Look.Lit(Tooth, 0.1f);

            // Leaves fanned out behind the bloom.
            leaves = NewNode("Leaves");
            for (int i = 0; i < LeafCount; i++)
            {
                float a = i * 360f / LeafCount + 30f;
                var pivot = new GameObject("Leaf" + i).transform;
                pivot.SetParent(leaves, false);
                pivot.localRotation = Quaternion.Euler(0f, 0f, a);
                MeshKit.Child(pivot, "Blade", MeshKit.Octa(1.3f, 3.6f, 0.15f), Look.Lit(LeafColor), new Vector3(0f, 4.2f, 0f), new Vector3(20f, 0f, 0f));
                MeshKit.Child(pivot, "Vein", MeshKit.Box(new Vector3(0.12f, 6.5f, 0.1f)), stemDarkMat, new Vector3(0f, 4f, -0.2f), new Vector3(20f, 0f, 0f));
            }

            // The bloom: a pollen heart with petals folded shut over it. It is the core.
            bloom = NewNode("Bloom");
            MeshKit.Child(bloom, "Calyx", MeshKit.Prism(8, 1.5f, 0.8f), stemMat, new Vector3(0f, 0f, 0.6f), Vector3.zero);
            heart = MeshKit.Child(bloom, "Heart", MeshKit.Ico(1.05f, 1, 0.12f, 2), Look.Glow(Pollen, 2.4f), Vector3.zero, Vector3.zero).transform;
            for (int s = 0; s < 6; s++)
            {
                float a = s * 60f * Mathf.Deg2Rad;
                MeshKit.Child(bloom, "Stamen", MeshKit.Pyramid(3, 0.1f, 1.1f), Look.Glow(PetalTip, 2f), new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, -0.6f), new Vector3(-90f, 0f, 0f));
            }
            petals = new Transform[PetalCount];
            for (int i = 0; i < PetalCount; i++)
            {
                var pivot = new GameObject("Petal" + i).transform;
                pivot.SetParent(bloom, false);
                pivot.localPosition = Quaternion.Euler(0f, 0f, i * 360f / PetalCount) * new Vector3(0f, 0.9f, 0f);
                MeshKit.Child(pivot, "Petal", MeshKit.Octa(0.95f, 2f, 0.22f), Look.Lit(Petal, 0.25f), new Vector3(0f, 1.8f, 0f), Vector3.zero);
                MeshKit.Child(pivot, "Tip", MeshKit.Pyramid(3, 0.3f, 0.9f), Look.Lit(PetalTip, 0.4f), new Vector3(0f, 3.6f, 0f), Vector3.zero);
                petals[i] = pivot;
            }
            Core = new Part { Name = "Bloom", T = bloom, Hp = 50, Max = 50, Color = Pollen, Size = 2.6f };

            // The jaw-pods on their stems. Built with the mouth facing the camera (-Z), hinged at the back.
            Mesh bone = MeshKit.Box(Vector3.one);
            for (int i = 0; i < PodCount; i++)
            {
                var pod = new Pod { Rest = i * Tunnel.TwoPi / PodCount + Mathf.PI / PodCount, Phase = i * 1.3f };
                pod.Head = NewNode("Pod" + i);
                MeshKit.Child(pod.Head, "Bulb", MeshKit.Ico(0.6f, 1, 0.08f, i % 6), jawMat, new Vector3(0f, 0f, 0.45f), Vector3.zero);
                pod.Throat = MeshKit.Child(pod.Head, "Throat", MeshKit.Ico(0.35f, 0), Look.Glow(Pollen, 2.4f), new Vector3(0f, 0f, -0.1f), Vector3.zero).transform;
                pod.JawTop = Jaw(pod.Head, "Jaw Top", 1f, jawMat, innerMat, toothMat);
                pod.JawBottom = Jaw(pod.Head, "Jaw Bottom", -1f, jawMat, innerMat, toothMat);

                pod.Bones = new Transform[3];
                Transform stemRoot = NewNode("Stem" + i);
                for (int b = 0; b < 3; b++) pod.Bones[b] = MeshKit.Make("Stem", bone, b == 1 ? stemDarkMat : stemMat, stemRoot).transform;
                pod.Marker = MeshKit.Make("Marker", MeshKit.Box(new Vector3(0.24f, 1.4f, 0.1f)), markerMat, stemRoot).transform;
                pod.MarkerR = pod.Marker.GetComponent<MeshRenderer>();
                pod.Marker.gameObject.SetActive(false);

                pod.P = AddPart("Pod" + i, pod.Head, pod.Rest, 0.26f, 16, JawGreen, 1.4f, 0.75f);
                pod.P.Targetable = false;
                pods[i] = pod;
            }

            SpinSpeed = 0.1f;
            Spin = Random.value * Tunnel.TwoPi;
        }

        /// <summary>One jaw: a shell lined red inside, teeth along its lip; up = +1 for the upper jaw.</summary>
        static Transform Jaw(Transform head, string name, float up, Material shell, Material inner, Material tooth)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(head, false);
            hinge.localPosition = new Vector3(0f, 0f, 0.3f);
            MeshKit.Child(hinge, "Shell", MeshKit.Octa(1f, 0.28f, 0.8f), shell, new Vector3(0f, up * 0.2f, -0.7f), Vector3.zero);
            MeshKit.Child(hinge, "Lining", MeshKit.Octa(0.85f, 0.06f, 0.65f), inner, new Vector3(0f, up * 0.02f, -0.7f), Vector3.zero);
            for (int t = 0; t < 5; t++)
            {
                float x = -0.7f + t * 0.35f;
                float zz = -0.7f - Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) * 0.75f;
                MeshKit.Child(hinge, "Tooth", MeshKit.Pyramid(3, 0.07f, 0.32f), tooth, new Vector3(x, 0f, zz), new Vector3(up > 0f ? 180f : 0f, 0f, 0f));
            }
            return hinge;
        }

        // ---------------------------------------------------------------- per frame

        static void PlaceBone(Transform t, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            t.position = (a + b) * 0.5f;
            if (len > 1e-4f) t.rotation = Quaternion.LookRotation(d / len, Vector3.forward);
            t.localScale = new Vector3(thick, thick, Mathf.Max(0.01f, len + thick));
        }

        float PodWorldAngle(Pod pod)
        {
            float rest = Tunnel.Wrap(pod.Rest + Spin);
            return Tunnel.Wrap(rest + Tunnel.Delta(rest, pod.Lane) * pod.Swing);
        }

        Vector3 HeadPos(Pod pod) => pod.Head.position;

        protected override void Animate(float dt)
        {
            bool fighting = State == St.Fight;
            float t = Time.time;

            // The bloom in the middle, breathing; petals fold shut over the heart or peel right back.
            petalOpen = Mathf.MoveTowards(petalOpen, petalOpenTarget, dt * 0.8f);
            bloom.position = CentrePos + new Vector3(0f, 0f, 0.5f);
            bloom.rotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg * 0.5f);
            float breathe = 1f + 0.05f * Mathf.Sin(t * 2.2f);
            bloom.localScale = Vector3.one * breathe * (CoreOpen ? 1f + Mathf.Sin(t * 9f) * 0.05f : 1f);
            for (int i = 0; i < PetalCount; i++)
            {
                float fold = Mathf.Lerp(-78f, 12f, Tunnel.EaseInOut(petalOpen)) + Mathf.Sin(t * 1.7f + i) * 4f;
                petals[i].localRotation = Quaternion.Euler(0f, 0f, i * 360f / PetalCount) * Quaternion.Euler(fold, 0f, 0f);
            }
            heart.localScale = Vector3.one * (0.8f + 0.2f * petalOpen + 0.06f * Mathf.Sin(t * 5f));
            leaves.position = CentrePos + new Vector3(0f, 0f, 1.6f);
            leaves.rotation = Quaternion.Euler(0f, 0f, Spin * Mathf.Rad2Deg * 0.3f + Mathf.Sin(t * 0.5f) * 6f);

            for (int i = 0; i < PodCount; i++)
            {
                Pod pod = pods[i];
                if (!pod.P.Alive) continue;
                pod.Open = Mathf.MoveTowards(pod.Open, pod.OpenTarget, dt * (pod.OpenTarget > pod.Open ? 3f : 12f));
                pod.P.Targetable = fighting && pod.Open > 0.5f;

                float world = PodWorldAngle(pod);
                pod.P.Angle = Tunnel.Wrap(world - Spin);
                float idle = Mathf.Sin(t * 1.4f + pod.Phase);
                Vector3 rest = Tunnel.Point(world, CurrentZ - 1.5f + idle * 0.4f, 0.74f + idle * 0.03f);
                Vector3 strike = Tunnel.Ring(world) * 0.96f + new Vector3(0f, 0f, 0.6f);
                float e = pod.Extend * pod.Extend;
                Vector3 head = Vector3.Lerp(rest, strike, e);
                pod.Head.position = head;
                pod.Head.rotation = Tunnel.FaceCentre(world) * Quaternion.Euler(-25f + 45f * e + idle * 6f, 0f, Mathf.Sin(t * 2f + pod.Phase) * 8f);
                float gape = pod.Open * 50f + (pod.Telegraph ? Mathf.Sin(FightTime * 18f) * 6f : 0f);
                pod.JawTop.localRotation = Quaternion.Euler(gape, 0f, 0f);
                pod.JawBottom.localRotation = Quaternion.Euler(-gape, 0f, 0f);
                pod.Throat.localScale = Vector3.one * (0.4f + 0.8f * pod.Open);

                // The stem: from the bloom's rim, bowing outward and back, to the pod's head.
                float restWorld = Tunnel.Wrap(pod.Rest + Spin);
                Vector3 root = Tunnel.Point(restWorld, CurrentZ + 0.3f, 0.22f);
                Vector3 mid = (root + head) * 0.5f;
                Vector3 outward = new Vector3(mid.x, mid.y, 0f).normalized;
                Vector3 side = Vector3.Cross(outward, Vector3.forward);
                Vector3 k1 = Vector3.Lerp(root, head, 0.33f) + outward * 1.4f + side * Mathf.Sin(t * 1.9f + pod.Phase) * 0.6f + new Vector3(0f, 0f, 0.8f);
                Vector3 k2 = Vector3.Lerp(root, head, 0.68f) + outward * 0.9f - side * Mathf.Sin(t * 2.3f + pod.Phase) * 0.5f;
                PlaceBone(pod.Bones[0], root, k1, 0.5f);
                PlaceBone(pod.Bones[1], k1, k2, 0.42f);
                PlaceBone(pod.Bones[2], k2, head + new Vector3(0f, 0f, 0.4f), 0.36f);

                bool showMarker = fighting && pod.ShowMarker;
                pod.Marker.gameObject.SetActive(showMarker);
                if (showMarker)
                {
                    pod.Marker.position = Tunnel.Ring(pod.Lane) * 1.02f + new Vector3(0f, 0f, -0.2f);
                    pod.Marker.rotation = Tunnel.FaceCentre(pod.Lane);
                    pod.MarkerR.sharedMaterial = !pod.Telegraph || Mathf.Repeat(FightTime * 8f, 1f) < 0.5f ? markerHotMat : markerMat;
                }
            }
        }

        protected override void OnPartDestroyed(Part p)
        {
            for (int i = 0; i < PodCount; i++)
            {
                Pod pod = pods[i];
                if (pod.P != p) continue;
                pod.ShowMarker = false;
                pod.Marker.gameObject.SetActive(false);
                foreach (Transform b in pod.Bones) b.gameObject.SetActive(false);
                Effects.I.Burst(HeadPos(pod), JawInner, 2f, 16);
                Effects.I.Burst(pod.Bones[1].position, Stem, 1.4f, 10, false);
            }
            AudioHub.I.Play(Sfx.Boom, 0.6f, 0.8f);
            if (!CoreOpen && LivePods == 0)
            {
                // Every pod dead: the petals peel back and the heart lies open.
                CoreOpen = true;
                petalOpenTarget = 1f;
                AudioHub.I.Play(Sfx.Warning, 0.7f, 0.7f);
                Juice.I.Shake(0.6f);
                Juice.I.Flash(Pollen, 0.3f);
            }
        }

        int LivePods
        {
            get { int n = 0; for (int i = 0; i < PodCount; i++) if (pods[i].P.Alive) n++; return n; }
        }

        Pod RandomIdlePod()
        {
            int n = 0;
            for (int i = 0; i < PodCount; i++) if (pods[i].P.Alive && !pods[i].Busy) n++;
            if (n == 0) return null;
            int pick = Random.Range(0, n);
            for (int i = 0; i < PodCount; i++)
                if (pods[i].P.Alive && !pods[i].Busy && pick-- == 0) return pods[i];
            return null;
        }

        // ---------------------------------------------------------------- the fight

        protected override IEnumerator Fight()
        {
            yield return Wait(0.5f);
            while (true)
            {
                if (CoreOpen)
                {
                    // Laid open: it thrashes - pollen rings, a spiral of seeds from the heart, the vine lash.
                    SpinSpeed = 0.3f * lashDir;
                    yield return RingVolley(18, 52f, 13f);
                    yield return Wait(0.6f);
                    yield return SpiralStream(28, 0.3f, 0.07f, 14f, () => heart.position);
                    yield return Wait(0.5f);
                    if (PlayerReady) yield return SweepBeam(Tunnel.Wrap(G.Player.Angle + Mathf.PI), 0.9f * lashDir, 0.9f, 2.4f, 0.11f);
                    lashDir = -lashDir;
                    yield return Wait(0.6f);
                    continue;
                }

                int dead = PodCount - LivePods;
                cycle++;

                // Bites: one after another, overlapping as it gets angrier.
                int snaps = 2 + dead / 2;
                float telegraph = Mathf.Max(0.6f, 1.05f - 0.07f * dead);
                for (int s = 0; s < snaps; s++)
                {
                    Pod pod = RandomIdlePod();
                    if (pod == null) break;
                    if (dead >= 3 && s < snaps - 1)
                    {
                        StartCoroutine(Snap(pod, telegraph));
                        yield return Wait(telegraph * 0.6f);
                    }
                    else yield return Snap(pod, telegraph);
                    yield return Wait(0.35f);
                }
                while (AnyBusy) yield return null;
                yield return Wait(0.4f);
                if (CoreOpen) continue;

                // Spit: every idle pod gapes and spits seeds - the window to shoot them.
                yield return Spit(dead);
                yield return Wait(0.5f);
                if (CoreOpen) continue;

                // Alternate the lash and the pollen ring.
                if (cycle % 2 == 0 && PlayerReady)
                {
                    yield return SweepBeam(Tunnel.Wrap(G.Player.Angle + Mathf.PI * 0.8f * lashDir), 0.75f * lashDir, 1f, 2.2f, 0.1f);
                    lashDir = -lashDir;
                }
                else
                {
                    yield return RingVolley(14 + dead, 60f, 12f);
                    yield return Wait(0.4f);
                    if (dead >= 2) yield return RingVolley(14 + dead, 55f, 12f);
                }
                yield return Wait(0.6f);
            }
        }

        bool AnyBusy
        {
            get { for (int i = 0; i < PodCount; i++) if (pods[i].P.Alive && pods[i].Busy) return true; return false; }
        }

        /// <summary>
        /// One bite: the pod gapes and swings round to the player's lane (the marker blinking), locks on, lunges down
        /// to the ring and slams shut, then pulls back. The ship dies if it is in the lane when the jaws close.
        /// </summary>
        IEnumerator Snap(Pod pod, float telegraph)
        {
            pod.Busy = true;
            pod.Telegraph = true;
            pod.ShowMarker = true;
            pod.OpenTarget = 1f;
            pod.Swing = 0f;
            pod.Lane = PlayerReady ? G.Player.Angle : PodWorldAngle(pod);
            AudioHub.I.Play(Sfx.Warning, 0.35f, 1.4f);
            float t = 0f;
            while (t < telegraph)
            {
                t += Time.deltaTime;
                if (t < telegraph * 0.65f && PlayerReady) pod.Lane = G.Player.Angle;     // tracking, then locked
                pod.Swing = Mathf.MoveTowards(pod.Swing, 1f, Time.deltaTime * 3f);
                yield return null;
            }
            pod.Swing = 1f;
            pod.Telegraph = false;

            // The lunge.
            bool bit = false;
            t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                pod.Extend = Mathf.Clamp01(t / 0.2f);
                if (!bit && pod.Extend >= 0.85f)
                {
                    bit = true;
                    pod.OpenTarget = 0f;
                    AudioHub.I.Play(Sfx.Hit, 0.7f, 0.55f);
                    Juice.I.Shake(0.2f);
                    PlayerShip ship = G.Player;
                    if (pod.P.Alive && ship.Alive && !ship.Invulnerable && Mathf.Abs(Tunnel.Delta(pod.Lane, ship.Angle)) < SnapHalf)
                    {
                        Effects.I.Sparks(Tunnel.Ring(pod.Lane), JawInner, 6);
                        G.PlayerHit();
                    }
                }
                yield return null;
            }
            pod.Extend = 1f;
            yield return Wait(0.3f);

            // Pull back to rest.
            pod.ShowMarker = false;
            t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.55f);
                pod.Extend = 1f - Tunnel.EaseInOut(u);
                pod.Swing = 1f - Tunnel.EaseInOut(u);
                yield return null;
            }
            pod.Extend = 0f;
            pod.Swing = 0f;
            pod.Busy = false;
        }

        /// <summary>Every idle pod gapes at once and spits seeds at the player; open, they can be shot.</summary>
        IEnumerator Spit(int dead)
        {
            for (int i = 0; i < PodCount; i++)
                if (pods[i].P.Alive && !pods[i].Busy) { pods[i].OpenTarget = 1f; pods[i].Busy = true; }
            AudioHub.I.Play(Sfx.Warning, 0.4f, 1.1f);
            yield return Wait(0.6f);
            int volleys = 3 + dead / 2;
            for (int v = 0; v < volleys; v++)
            {
                for (int i = 0; i < PodCount; i++)
                {
                    Pod pod = pods[i];
                    if (!pod.P.Alive || pod.OpenTarget < 1f || !PlayerReady) continue;
                    if ((i + v) % 2 == 0) G.Shots.FireEnemy(pod.Throat.position, G.Player.Angle + Random.Range(-0.12f, 0.12f), 14f + dead, 1f);
                }
                yield return Wait(0.45f);
            }
            yield return Wait(0.6f);
            for (int i = 0; i < PodCount; i++)
                if (pods[i].P.Alive && pods[i].OpenTarget >= 1f && pods[i].Extend <= 0f) { pods[i].OpenTarget = 0f; pods[i].Busy = false; }
        }
    }
}
