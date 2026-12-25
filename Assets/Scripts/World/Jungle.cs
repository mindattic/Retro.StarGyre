using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The jungle planet (RSG-T72): flying low under the canopy of a rainforest of giants, sector 13. A mossy floor
    /// far below, colossal trees with buttress roots, shelf fungus glowing on their bark and vines hanging from their
    /// crowns stand either side; a broken roof of leaves passes overhead with lianas strung across it and vines
    /// dangling; shafts of sunlight slant down through gaps; giant glowing blooms and ferns crowd the floor; fireflies
    /// drift and blink in the green murk; and long-winged fliers flap across high up. Everything keeps out of the play
    /// field - trunks stand at |x| >= 16, the roof's lowest vine stays above y = 14 and the floor is at y = -15 -
    /// and is built once and recycled at whichever end it leaves, so the rail can run backwards for a moment too.
    /// </summary>
    public sealed class Jungle : MonoBehaviour
    {
        const int TileCount = 7;
        const float TileDepth = 30f;
        const float FloorY = -15f;
        const int TreeCount = 16;          // 12 renderers each
        const int RoofCount = 9;           // 5 renderers each
        const int FloraCount = 14;         // 5 renderers each
        const int ShaftCount = 6;
        const int FlyCount = 40;           // fireflies
        const int FlierCount = 5;          // 3 renderers each
        const float NearZ = Tunnel.CameraZ - 4f;
        const float SpawnMin = 145f, SpawnMax = 185f;
        const float TreeInner = 16f;       // no trunk comes nearer the rail than this

        static readonly Color Moss = new Color(0.1f, 0.22f, 0.09f);
        static readonly Color Bark = new Color(0.27f, 0.2f, 0.13f);
        static readonly Color BarkDark = new Color(0.17f, 0.13f, 0.09f);
        static readonly Color Leaf = new Color(0.13f, 0.36f, 0.12f);
        static readonly Color LeafDeep = new Color(0.07f, 0.24f, 0.1f);
        static readonly Color LeafBright = new Color(0.32f, 0.55f, 0.14f);
        static readonly Color Vine = new Color(0.16f, 0.3f, 0.1f);
        static readonly Color Fungus = new Color(0.35f, 1f, 0.75f);
        static readonly Color Bloom = new Color(1f, 0.3f, 0.6f);
        static readonly Color BloomGold = new Color(1f, 0.7f, 0.15f);
        static readonly Color Firefly = new Color(0.8f, 1f, 0.35f);
        static readonly Color Sun = new Color(1f, 0.92f, 0.6f);
        static readonly Color FogGreen = new Color(0.07f, 0.17f, 0.1f);
        static readonly Color SkyGreen = new Color(0.03f, 0.09f, 0.06f);

        sealed class Thing
        {
            public Transform T;
            public Vector3 Pos;
            public float Depth, Phase, Speed, Scale;
            public Transform Anim;              // a part that sways or flaps
            public Transform AnimB;
        }

        Railscape rail;
        Transform[] tiles;
        float[] tileZ;
        Thing[] trees, roofs, flora, shafts, fliers;
        Transform[] flies;
        MeshRenderer[] flyR;
        Vector3[] flyPos;
        float[] flyPhase;
        float clock;

        // ---------------------------------------------------------------- build

        public void Init(Railscape rail)
        {
            this.rail = rail;

            tiles = new Transform[TileCount];
            tileZ = new float[TileCount];
            Mesh tileMesh = MeshKit.Box(new Vector3(220f, 1f, TileDepth + 4f));
            for (int i = 0; i < TileCount; i++)
                tiles[i] = MeshKit.Child(transform, "Floor" + i, tileMesh, Skins.Of(Surface.Rock, Moss * 0.95f, 12f, 0.05f), Vector3.zero, Vector3.zero).transform;

            trees = new Thing[TreeCount];
            for (int i = 0; i < TreeCount; i++) trees[i] = BuildTree(i);
            roofs = new Thing[RoofCount];
            for (int i = 0; i < RoofCount; i++) roofs[i] = BuildRoof(i);
            flora = new Thing[FloraCount];
            for (int i = 0; i < FloraCount; i++) flora[i] = BuildFlora(i);
            shafts = new Thing[ShaftCount];
            for (int i = 0; i < ShaftCount; i++)
            {
                var s = new Thing { T = MeshKit.Child(transform, "Sunbeam" + i, MeshKit.Box(new Vector3(1.6f, 60f, 1.6f)), Look.Glow(Sun, 0.32f), Vector3.zero, Vector3.zero).transform, Depth = 12f };
                shafts[i] = s;
            }
            fliers = new Thing[FlierCount];
            for (int i = 0; i < FlierCount; i++) fliers[i] = BuildFlier(i);

            flies = new Transform[FlyCount];
            flyR = new MeshRenderer[FlyCount];
            flyPos = new Vector3[FlyCount];
            flyPhase = new float[FlyCount];
            Mesh fly = MeshKit.Octa(0.13f, 0.13f, 0.13f);
            Material flyMat = Look.Glow(Firefly, 3.2f);
            for (int i = 0; i < FlyCount; i++)
            {
                flies[i] = MeshKit.Child(transform, "Firefly", fly, flyMat, Vector3.zero, Vector3.zero).transform;
                flyR[i] = flies[i].GetComponent<MeshRenderer>();
            }
            Show(false);
        }

        Thing BuildTree(int i)
        {
            var t = new Thing { Depth = 14f };
            Transform root = new GameObject("Tree" + i).transform;
            root.SetParent(transform, false);
            t.T = root;
            Material bark = Skins.Of(Surface.Hide, i % 3 == 0 ? BarkDark : Bark, 6f, 0.05f);
            // Built with the floor at local y = 0. The trunk rises 40, slightly tapering in two pieces.
            MeshKit.Child(root, "Trunk", MeshKit.Prism(7, 1.6f, 22f), bark, new Vector3(0f, 11f, 0f), new Vector3(90f, 0f, 0f));
            MeshKit.Child(root, "Trunk Top", MeshKit.Prism(7, 1.25f, 20f, 0.3f), bark, new Vector3(0f, 30f, 0f), new Vector3(90f, 0f, 0f));
            // Buttress roots flaring out round the base.
            for (int r = 0; r < 3; r++)
            {
                float a = r * 120f + i * 17f;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.right;
                MeshKit.Child(root, "Root", MeshKit.Pyramid(3, 1.4f, 7f), Look.Lit(BarkDark), dir * 2.2f, new Vector3(0f, a, 25f));
            }
            // Shelf fungus glowing on the bark.
            MeshKit.Child(root, "Fungus", MeshKit.Prism(6, 0.9f, 0.25f), Look.Glow(Fungus, 1.6f), new Vector3(1.4f, 7f, 0f), new Vector3(90f, 0f, 0f));
            MeshKit.Child(root, "Fungus", MeshKit.Prism(6, 0.6f, 0.2f), Look.Glow(Fungus, 1.6f), new Vector3(-1.2f, 13f, 0.6f), new Vector3(90f, 0f, 0f));
            // The crown: three flattened blobs of leaves.
            Transform crown = new GameObject("Crown").transform;
            crown.SetParent(root, false);
            crown.localPosition = new Vector3(0f, 40f, 0f);
            crown.localScale = new Vector3(1f, 0.5f, 1f);
            MeshKit.Child(crown, "Leaves", MeshKit.Ico(7f, 1, 0.3f, i % 6), Look.Lit(Leaf), Vector3.zero, Vector3.zero);
            MeshKit.Child(crown, "Leaves", MeshKit.Ico(5f, 1, 0.3f, (i + 2) % 6), Look.Lit(LeafDeep), new Vector3(5f, -2f, 3f), Vector3.zero);
            MeshKit.Child(crown, "Leaves", MeshKit.Ico(4.5f, 1, 0.3f, (i + 4) % 6), Look.Lit(LeafBright), new Vector3(-4f, 1f, -3f), Vector3.zero);
            // Vines hanging from the crown, swaying.
            t.Anim = new GameObject("Vines").transform;
            t.Anim.SetParent(root, false);
            t.Anim.localPosition = new Vector3(0f, 37f, 0f);
            MeshKit.Child(t.Anim, "Vine", MeshKit.Box(new Vector3(0.22f, 16f, 0.22f)), Look.Lit(Vine), new Vector3(3.5f, -8f, -2f), Vector3.zero);
            MeshKit.Child(t.Anim, "Vine", MeshKit.Box(new Vector3(0.18f, 11f, 0.18f)), Look.Lit(Vine), new Vector3(-3f, -5.5f, 2.5f), Vector3.zero);
            MeshKit.Child(t.Anim, "Vine", MeshKit.Box(new Vector3(0.2f, 13f, 0.2f)), Look.Lit(Vine), new Vector3(0.8f, -6.5f, 4.2f), Vector3.zero);
            root.gameObject.SetActive(false);
            return t;
        }

        Thing BuildRoof(int i)
        {
            // A patch of the roof of leaves crossing over the rail, a liana strung under it and two vines dangling.
            var t = new Thing { Depth = 14f };
            Transform root = new GameObject("Roof" + i).transform;
            root.SetParent(transform, false);
            t.T = root;
            Transform leaves = new GameObject("Leaves").transform;
            leaves.SetParent(root, false);
            leaves.localScale = new Vector3(1.6f, 0.35f, 1f);
            MeshKit.Child(leaves, "Leaves", MeshKit.Ico(9f, 1, 0.35f, i % 6), Look.Lit(i % 2 == 0 ? LeafDeep : Leaf), Vector3.zero, Vector3.zero);
            MeshKit.Child(leaves, "Leaves", MeshKit.Ico(6f, 1, 0.35f, (i + 3) % 6), Look.Lit(LeafBright), new Vector3(7f, -2f, 4f), Vector3.zero);
            MeshKit.Child(root, "Liana", MeshKit.Box(new Vector3(46f, 0.3f, 0.3f)), Look.Lit(Vine), new Vector3(0f, -5f, -2f), new Vector3(0f, 0f, i % 2 == 0 ? 6f : -6f));
            t.Anim = new GameObject("Dangle").transform;
            t.Anim.SetParent(root, false);
            t.Anim.localPosition = new Vector3(0f, -3f, 1f);
            MeshKit.Child(t.Anim, "Vine", MeshKit.Box(new Vector3(0.2f, 6f, 0.2f)), Look.Lit(Vine), new Vector3(-9f, -3f, 0f), Vector3.zero);
            MeshKit.Child(t.Anim, "Vine", MeshKit.Box(new Vector3(0.2f, 4.5f, 0.2f)), Look.Lit(Vine), new Vector3(6f, -2.25f, 1.5f), Vector3.zero);
            root.gameObject.SetActive(false);
            return t;
        }

        /// <summary>Leaves or petals round a centre, facing -z: each thick, creased down the middle, rising by lift and falling back by droop.</summary>
        static Mesh Rosette(int count, float length, float width, float lift, float droop) => MeshKit.Keep($"rosette{count}{length}{width}{lift}{droop}", () =>
        {
            const int Steps = 4;
            var s = new Sculpt();
            for (int n = 0; n < count; n++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, n * 360f / count + (n % 2) * 9f);
                float reach = length * (n % 2 == 0 ? 1f : 0.86f);
                // 0 and 1 are the two edges, 2 the crease on the face, 3 the midrib behind.
                Vector3 At(int step, int side)
                {
                    float t = step / (float)Steps, w = width * Mathf.Sin(Mathf.PI * (0.12f + 0.88f * t));
                    float x = 0.15f + reach * t, z = -(lift * t - droop * t * t);
                    float thick = 0.13f * (1f - t);
                    return turn * (side < 2 ? new Vector3(x, side == 0 ? -w : w, z - w * 0.3f) : new Vector3(x, 0f, side == 2 ? z - thick * 0.4f : z + thick));
                }
                for (int k = 0; k < Steps; k++)
                    for (int e = 0; e < 2; e++)
                    {
                        s.Face(At(k, e), At(k + 1, e), At(k + 1, 2), At(k, 2), Vector3.back);
                        s.Face(At(k, e), At(k + 1, e), At(k + 1, 3), At(k, 3), Vector3.forward);
                    }
            }
            return s.Done("rosette");
        });

        static Mesh Stem() => MeshKit.Keep("bloom-stem", () => new Sculpt().Tube(
            new[] { new Vector3(0f, 0f, 0f), new Vector3(0.35f, 2.2f, 0.1f), new Vector3(0.3f, 4.4f, -0.1f), new Vector3(0f, 6.1f, 0f) },
            new[] { 0.34f, 0.24f, 0.19f, 0.14f }, 6).Done("stem"));

        Thing BuildFlora(int i)
        {
            // A clump on the floor: two ferns, a tall stalk and a big glowing bloom that slowly breathes.
            var t = new Thing { Depth = 6f };
            Transform root = new GameObject("Flora" + i).transform;
            root.SetParent(transform, false);
            t.T = root;
            Material fern = Skins.Of(Surface.Hide, i % 2 == 0 ? LeafBright : Leaf, 2.2f, 0.06f);
            MeshKit.Child(root, "Fern", Rosette(9, 3.4f, 0.42f, 1.5f, 1.7f), fern, new Vector3(-1.5f, 0.6f, 0f), new Vector3(80f, 0f, 0f));
            MeshKit.Child(root, "Fern", Rosette(7, 2.8f, 0.4f, 1.2f, 1.3f), fern, new Vector3(2f, 0.5f, 1.5f), new Vector3(70f, 30f, 0f));
            MeshKit.Child(root, "Stalk", Stem(), Skins.Of(Surface.Hide, Vine, 1.6f, 0.06f), Vector3.zero, Vector3.zero);
            t.Anim = new GameObject("Bloom").transform;
            t.Anim.SetParent(root, false);
            t.Anim.localPosition = new Vector3(0f, 6.2f, 0f);
            t.Anim.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            Color petal = i % 3 == 0 ? new Color(0.74f, 0.5f, 0.16f) : new Color(0.62f, 0.16f, 0.36f);
            MeshKit.Child(t.Anim, "Petals", Rosette(6, 2f, 0.62f, 1.1f, 0.25f), Skins.Of(Surface.Hide, petal, 1.3f, 0.3f), Vector3.zero, Vector3.zero);
            MeshKit.Child(t.Anim, "Inner Petals", Rosette(5, 1.25f, 0.4f, 1.05f, 0f), Skins.Of(Surface.Hide, petal * 1.35f, 1f, 0.45f), new Vector3(0f, 0f, -0.14f), new Vector3(0f, 0f, 31f));
            MeshKit.Child(t.Anim, "Heart", MeshKit.Ico(0.3f, 1, 0.2f), Look.Glow(BloomGold, 1.6f), new Vector3(0f, 0f, -0.35f), Vector3.zero);
            root.gameObject.SetActive(false);
            return t;
        }

        Thing BuildFlier(int i)
        {
            // A long-winged glider of the high canopy: a body and two wings that flap.
            var t = new Thing { Depth = 6f };
            Transform root = new GameObject("Flier" + i).transform;
            root.SetParent(transform, false);
            t.T = root;
            Material skin = Look.Lit(new Color(0.3f, 0.22f, 0.25f));
            MeshKit.Child(root, "Body", MeshKit.Octa(0.35f, 0.3f, 1.4f), skin, Vector3.zero, Vector3.zero);
            t.Anim = new GameObject("Wing L").transform;
            t.Anim.SetParent(root, false);
            MeshKit.Child(t.Anim, "Membrane", MeshKit.Box(new Vector3(3.2f, 0.06f, 1.1f)), skin, new Vector3(-1.6f, 0f, 0f), Vector3.zero);
            t.AnimB = new GameObject("Wing R").transform;
            t.AnimB.SetParent(root, false);
            MeshKit.Child(t.AnimB, "Membrane", MeshKit.Box(new Vector3(3.2f, 0.06f, 1.1f)), skin, new Vector3(1.6f, 0f, 0f), Vector3.zero);
            root.gameObject.SetActive(false);
            return t;
        }

        // ---------------------------------------------------------------- placing

        void PlaceTree(Thing t, float z)
        {
            float s = Random.Range(0.9f, 1.4f);
            float side = Random.value < 0.5f ? -1f : 1f;
            float reach = 1.6f * s + 4f;
            float x = TreeInner + reach + (Random.value < 0.3f ? Random.Range(0f, 4f) : Random.Range(4f, 60f));
            t.Pos = new Vector3(side * x, FloorY, z);
            t.Scale = s;
            t.T.localScale = Vector3.one * s;
            t.T.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            t.Phase = Random.value * 10f;
            t.Speed = 1f;
        }

        void PlaceRoof(Thing t, float z)
        {
            t.Pos = new Vector3(Random.Range(-26f, 26f), Random.Range(23.5f, 30f), z);
            t.T.localRotation = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
            t.Phase = Random.value * 10f;
            t.Speed = 1f;
        }

        void PlaceFlora(Thing t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.Pos = new Vector3(side * Random.Range(14f, 45f), FloorY + 0.5f, z);
            float s = Random.Range(0.8f, 1.6f);
            t.Scale = s;
            t.T.localScale = Vector3.one * s;
            t.T.localRotation = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f);
            t.Phase = Random.value * 10f;
            t.Speed = 1f;
        }

        void PlaceShaft(Thing t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.Pos = new Vector3(side * Random.Range(24f, 55f), 8f, z);
            t.T.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), 0f, side * Random.Range(12f, 22f));
            t.Speed = 1f;
        }

        void PlaceFlier(Thing t, float z)
        {
            t.Pos = new Vector3(Random.Range(-60f, 60f), Random.Range(30f, 42f), z);
            t.Speed = Random.Range(5f, 9f) * (Random.value < 0.5f ? -1f : 1f);    // sideways glide
            t.T.localRotation = Quaternion.Euler(0f, t.Speed > 0f ? 90f : -90f, 0f);
            t.Phase = Random.value * 10f;
            t.Scale = Random.Range(1f, 1.6f);
            t.T.localScale = Vector3.one * t.Scale;
        }

        void PlaceFly(int i, float z)
        {
            flyPos[i] = new Vector3(Random.Range(-30f, 30f), Random.Range(-12f, 18f), z);
            flyPhase[i] = Random.value * 10f;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            for (int i = 0; i < TileCount; i++) tileZ[i] = NearZ - 10f + i * TileDepth;
            for (int i = 0; i < TreeCount; i++) { PlaceTree(trees[i], Random.Range(NearZ, SpawnMax)); trees[i].T.gameObject.SetActive(true); }
            for (int i = 0; i < RoofCount; i++) { PlaceRoof(roofs[i], Mathf.Lerp(NearZ, SpawnMax, (i + Random.value * 0.6f) / RoofCount)); roofs[i].T.gameObject.SetActive(true); }
            for (int i = 0; i < FloraCount; i++) { PlaceFlora(flora[i], Random.Range(NearZ, SpawnMax)); flora[i].T.gameObject.SetActive(true); }
            for (int i = 0; i < ShaftCount; i++) PlaceShaft(shafts[i], Random.Range(10f, SpawnMax));
            for (int i = 0; i < FlierCount; i++) { PlaceFlier(fliers[i], Random.Range(50f, SpawnMax)); fliers[i].T.gameObject.SetActive(true); }
            for (int i = 0; i < FlyCount; i++) PlaceFly(i, Random.Range(NearZ, SpawnMax));
        }

        /// <summary>Move z with the rail; true (and a fresh z) when it left at either end.</summary>
        static bool Recycle(ref float z, float speed, float dt, float depth, out float fresh)
        {
            z -= speed * dt;
            fresh = z;
            if (z < NearZ - depth) { fresh = Random.Range(SpawnMin, SpawnMax); return true; }
            // RSG-T75: back in just inside the "left behind" line, not past it (it flipped ends every frame); half the
            // depth since the re-placed thing may come out smaller (a new scale is at least half the old).
            if (z > SpawnMax + depth + 10f) { fresh = NearZ - depth * 0.5f + Random.Range(0f, 2f); return true; }
            return false;
        }

        Vector3 Drawn(Vector3 p) => p + rail.Bend(Mathf.Min(p.z, 200f));

        // ---------------------------------------------------------------- per frame

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;

            // Green murk under the canopy, the light breathing as the leaves overhead shift.
            float dapple = 0.9f + 0.1f * Mathf.Sin(clock * 0.6f) + 0.05f * Mathf.Sin(clock * 1.7f);
            Color fog = FogGreen * dapple; fog.a = 1f;
            Color sky = SkyGreen * dapple; sky.a = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 115f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = sky;

            // Floor tiles wrap round as a belt.
            float belt = TileCount * TileDepth;
            for (int i = 0; i < TileCount; i++)
            {
                float z = tileZ[i] - railSpeed * dt;
                if (z < NearZ - 20f) z += belt;
                else if (z > NearZ - 20f + belt) z -= belt;
                tileZ[i] = z;
                tiles[i].localPosition = Drawn(new Vector3(0f, FloorY - 0.5f, z));
            }

            for (int i = 0; i < TreeCount; i++)
            {
                Thing t = trees[i];
                if (Recycle(ref t.Pos.z, railSpeed, dt, t.Depth * t.Scale, out float fresh)) PlaceTree(t, fresh);
                t.T.localPosition = Drawn(t.Pos);
                t.Anim.localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.8f + t.Phase) * 4f, 0f, Mathf.Sin(clock * 0.6f + t.Phase * 1.3f) * 5f);
            }
            for (int i = 0; i < RoofCount; i++)
            {
                Thing t = roofs[i];
                if (Recycle(ref t.Pos.z, railSpeed, dt, t.Depth, out float fresh)) PlaceRoof(t, fresh);
                t.T.localPosition = Drawn(t.Pos);
                t.Anim.localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.9f + t.Phase) * 6f, 0f, Mathf.Sin(clock * 0.7f + t.Phase) * 6f);
            }
            for (int i = 0; i < FloraCount; i++)
            {
                Thing t = flora[i];
                if (Recycle(ref t.Pos.z, railSpeed, dt, t.Depth * t.Scale, out float fresh)) PlaceFlora(t, fresh);
                t.T.localPosition = Drawn(t.Pos);
                float breathe = 1f + 0.12f * Mathf.Sin(clock * 1.3f + t.Phase);
                t.Anim.localScale = new Vector3(breathe, breathe, 1f);
            }
            for (int i = 0; i < ShaftCount; i++)
            {
                Thing t = shafts[i];
                if (Recycle(ref t.Pos.z, railSpeed, dt, t.Depth, out float fresh)) PlaceShaft(t, fresh);
                t.T.localPosition = Drawn(t.Pos);
            }
            for (int i = 0; i < FlierCount; i++)
            {
                Thing t = fliers[i];
                t.Pos.x += t.Speed * dt;
                bool gone = Mathf.Abs(t.Pos.x) > 75f;
                if (Recycle(ref t.Pos.z, railSpeed, dt, t.Depth, out float fresh) || gone)
                {
                    PlaceFlier(t, gone ? Random.Range(60f, SpawnMax) : fresh);
                    t.Pos.x = t.Speed > 0f ? -70f : 70f;
                }
                t.T.localPosition = Drawn(t.Pos + new Vector3(0f, Mathf.Sin(clock * 0.9f + t.Phase) * 1.2f, 0f));
                float flap = Mathf.Sin(clock * 5f + t.Phase) * 35f;
                t.Anim.localRotation = Quaternion.Euler(0f, 0f, -flap);
                t.AnimB.localRotation = Quaternion.Euler(0f, 0f, flap);
            }

            // Fireflies drift a little slower than the rail, wandering and blinking.
            for (int i = 0; i < FlyCount; i++)
            {
                Vector3 p = flyPos[i];
                p.z -= railSpeed * 0.9f * dt;
                if (p.z < NearZ) { PlaceFly(i, Random.Range(SpawnMin, SpawnMax)); p = flyPos[i]; }
                else if (p.z > SpawnMax + 10f) { PlaceFly(i, NearZ + Random.Range(0f, 8f)); p = flyPos[i]; }
                flyPos[i] = p;
                float ph = flyPhase[i];
                Vector3 wander = new Vector3(Mathf.Sin(clock * 0.7f + ph) * 1.5f, Mathf.Sin(clock * 1.1f + ph * 2f) * 1f, 0f);
                flies[i].localPosition = Drawn(p + wander);
                flyR[i].enabled = Mathf.Repeat(clock * 0.45f + ph, 1f) < 0.6f;
            }
        }
    }
}
