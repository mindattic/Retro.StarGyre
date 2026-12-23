using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The oil-rig field (RSG-T61): what stands on the sea in sector 7. The sea itself is Ocean's Skim phase
    /// (water at y = -11, it owns fog and background); this adds the platforms - legs into the water, decks,
    /// a derrick, a flare stack with its flame, a helipad, pipes, blinking lights and a construction crane
    /// swinging - passing at the sides and far ahead, the field getting denser the further in you fly. A few
    /// big ones loom close. Nothing collides, and nothing comes inside the play field: every platform's inner
    /// edge stays at |x| >= 16. Platforms are built once and recycled at whichever end they leave, so the rail
    /// can run backwards for a moment too.
    /// </summary>
    public sealed class Rig : MonoBehaviour
    {
        const int PlatformCount = 12;        // 16 renderers each: under 200 live
        const int StartActive = 6;
        const float RampTime = 60f;          // seconds for the field to fill to PlatformCount
        const float WaterY = -11f;
        const float NearZ = Tunnel.CameraZ - 4f;
        const float SpawnMin = 145f, SpawnMax = 185f;
        const float HalfWidth = 12f;         // a platform's reach from its centre at scale 1, any heading (the crane's swing)
        const float InnerEdge = 16f;

        static readonly Color SteelGrey = new Color(0.36f, 0.38f, 0.42f);
        static readonly Color DeckGrey = new Color(0.28f, 0.29f, 0.32f);
        static readonly Color Yellow = new Color(1f, 0.76f, 0.12f);
        static readonly Color Orange = new Color(1f, 0.45f, 0.1f);
        static readonly Color Rust = new Color(0.45f, 0.26f, 0.16f);
        static readonly Color BlinkRed = new Color(1f, 0.15f, 0.12f);
        static readonly Color Flame = new Color(1f, 0.55f, 0.15f);

        sealed class Platform
        {
            public Transform T;
            public Transform CranePivot, FlameT;
            public MeshRenderer[] Blinks;
            public Vector3 Pos;
            public float Scale, CranePhase, CraneSpeed, BlinkPhase, FlamePhase;
            public bool Live;
        }

        Railscape rail;
        Platform[] platforms;
        float clock;
        int active;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            platforms = new Platform[PlatformCount];
            for (int i = 0; i < PlatformCount; i++) platforms[i] = Build(i);
            Show(false);
        }

        Platform Build(int i)
        {
            var p = new Platform();
            var root = new GameObject("Platform" + i).transform;
            root.SetParent(transform, false);
            p.T = root;
            Material steel = Skins.Of(Surface.Plate, SteelGrey, 5f, 0.05f, new Color(1.8f, 1.3f, 0.6f)), deck = Skins.Of(Surface.Plate, DeckGrey, 7f, 0.05f, new Color(1.8f, 1.3f, 0.6f));
            Material yellow = Skins.Of(Surface.Hazard, Yellow, 3f, 0.15f), rust = Skins.Of(Surface.Plate, Rust, 4f);

            // Four legs from under the water up to the deck (built with the waterline at local y = 0).
            for (int k = 0; k < 4; k++)
            {
                float x = (k % 2 == 0 ? -1f : 1f) * 4f, z = (k < 2 ? -1f : 1f) * 4f;
                MeshKit.Child(root, "Leg", MeshKit.Box(new Vector3(0.9f, 14f, 0.9f)), k % 2 == 0 ? steel : rust, new Vector3(x, -3f, z), Vector3.zero);
            }
            MeshKit.Child(root, "Deck", MeshKit.Box(new Vector3(12f, 1.2f, 12f)), deck, new Vector3(0f, 4.6f, 0f), Vector3.zero);
            MeshKit.Child(root, "Upper Deck", MeshKit.Box(new Vector3(8f, 1f, 7f)), steel, new Vector3(1f, 6.9f, 1.5f), Vector3.zero);
            MeshKit.Child(root, "Pipes", MeshKit.Box(new Vector3(0.45f, 0.45f, 12.5f)), yellow, new Vector3(-5.6f, 5.5f, 0f), Vector3.zero);
            // The derrick: a tall tapering tower over the well.
            MeshKit.Child(root, "Derrick", MeshKit.Pyramid(4, 2.2f, 12f), Look.Lit(Color.Lerp(SteelGrey, Yellow, 0.35f)), new Vector3(2f, 7.4f, 2f), new Vector3(0f, 45f, 0f));
            // A helipad on the far corner.
            MeshKit.Child(root, "Helipad", MeshKit.Prism(8, 2.6f, 0.3f), Look.Lit(new Color(0.22f, 0.3f, 0.24f)), new Vector3(-3f, 7.6f, 3f), new Vector3(90f, 0f, 0f));
            // The flare stack leaning out on its arm, burning.
            MeshKit.Child(root, "Flare Stack", MeshKit.Box(new Vector3(0.5f, 8f, 0.5f)), steel, new Vector3(-6.5f, 9f, -2f), new Vector3(0f, 0f, 18f));
            p.FlameT = MeshKit.Child(root, "Flame", MeshKit.Octa(0.9f, 1.6f, 0.9f), Look.Glow(Flame, 3.4f), new Vector3(-7.9f, 13.6f, -2f), Vector3.zero).transform;

            // A construction crane on the deck, swinging its boom.
            p.CranePivot = new GameObject("Crane").transform;
            p.CranePivot.SetParent(root, false);
            p.CranePivot.localPosition = new Vector3(4f, 7.4f, -4f);
            MeshKit.Child(p.CranePivot, "Tower", MeshKit.Box(new Vector3(1f, 5f, 1f)), yellow, new Vector3(0f, 2.5f, 0f), Vector3.zero);
            MeshKit.Child(p.CranePivot, "Boom", MeshKit.Box(new Vector3(0.6f, 0.6f, 6.5f)), yellow, new Vector3(0f, 5.2f, 2.6f), Vector3.zero);
            MeshKit.Child(p.CranePivot, "Hook Line", MeshKit.Box(new Vector3(0.15f, 3.2f, 0.15f)), steel, new Vector3(0f, 3.5f, 5.6f), Vector3.zero);

            // Warning lights: the derrick's top and the crane's tip.
            p.Blinks = new MeshRenderer[2];
            p.Blinks[0] = MeshKit.Child(root, "Light", MeshKit.Box(new Vector3(0.5f, 0.5f, 0.5f)), Look.Glow(BlinkRed, 3.5f), new Vector3(2f, 19.6f, 2f), Vector3.zero).GetComponent<MeshRenderer>();
            p.Blinks[1] = MeshKit.Child(p.CranePivot, "Light", MeshKit.Box(new Vector3(0.4f, 0.4f, 0.4f)), Look.Glow(Orange, 3.5f), new Vector3(0f, 5.7f, 5.9f), Vector3.zero).GetComponent<MeshRenderer>();
            root.gameObject.SetActive(false);
            return p;
        }

        /// <summary>Place a platform at depth z: either side, its inner edge never closer than InnerEdge.</summary>
        void Place(Platform p, float z)
        {
            bool big = Random.value < 0.18f;
            p.Scale = big ? Random.Range(1.6f, 2.1f) : Random.Range(0.8f, 1.2f);
            float side = Random.value < 0.5f ? -1f : 1f;
            float reach = HalfWidth * p.Scale;
            float x = big ? InnerEdge + reach + Random.Range(0f, 6f) : InnerEdge + reach + Random.Range(2f, 70f);
            p.Pos = new Vector3(side * x, WaterY, z);
            p.T.localScale = Vector3.one * p.Scale;
            p.T.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            p.CranePhase = Random.value * Tunnel.TwoPi;
            p.CraneSpeed = Random.Range(0.25f, 0.6f);
            p.BlinkPhase = Random.value;
            p.FlamePhase = Random.value * 10f;
        }

        /// <summary>
        /// Re-enter behind the camera with the rail running back (RSG-T75): placed first so the depth is the new
        /// scale's, then set just inside the "left behind" line; further back, it was recycled to the far end next frame.
        /// </summary>
        void EnterBehind(Platform p)
        {
            Place(p, NearZ);
            p.Pos.z = NearZ - 12f * p.Scale + Random.Range(0.1f, 3f);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            active = StartActive;
            for (int i = 0; i < PlatformCount; i++)
            {
                Platform p = platforms[i];
                p.Live = i < active;
                p.T.gameObject.SetActive(p.Live);
                if (p.Live) Place(p, Random.Range(20f, SpawnMax));
            }
        }

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            // The field thickens the further in you go.
            int want = Mathf.Min(PlatformCount, StartActive + Mathf.FloorToInt((PlatformCount - StartActive) * Mathf.Clamp01(clock / RampTime)));
            while (active < want)
            {
                Platform n = platforms[active++];
                n.Live = true;
                n.T.gameObject.SetActive(true);
                if (railSpeed >= 0f) Place(n, Random.Range(SpawnMin, SpawnMax));
                else EnterBehind(n);
            }

            for (int i = 0; i < active; i++)
            {
                Platform p = platforms[i];
                p.Pos.z -= railSpeed * dt;
                float depth = 12f * p.Scale;
                // Recycle at whichever end it left: behind the camera going forward, past the far spawn going back.
                if (p.Pos.z < NearZ - depth) Place(p, Random.Range(SpawnMin, SpawnMax));
                else if (p.Pos.z > SpawnMax + 15f) EnterBehind(p);

                float z = p.Pos.z;
                p.T.localPosition = p.Pos + rail.Bend(Mathf.Min(z, 200f));
                p.CranePivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(clock * p.CraneSpeed + p.CranePhase) * 70f, 0f);
                float flick = 0.85f + Mathf.PerlinNoise(clock * 6f + p.FlamePhase, 0.3f) * 0.45f;
                p.FlameT.localScale = new Vector3(flick, flick * (1f + 0.15f * Mathf.Sin(clock * 23f + p.FlamePhase)), flick);
                bool blinkOn = Mathf.Repeat(clock * 0.9f + p.BlinkPhase, 1f) < 0.35f;
                p.Blinks[0].enabled = blinkOn;
                p.Blinks[1].enabled = !blinkOn;
            }
        }
    }
}
