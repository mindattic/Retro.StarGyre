using System.Collections;
using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// ISOBEL, the tender that waits down the lane (RSG-T193): a working ship some ninety metres long, put together from the same yards'
    /// parts as the warships. Her side to the ring has an open bay with a cradle in it: two jointed arms off the roof, a saddle on a ram,
    /// a hoist on a rail, and a shutter of slats. Nose +z; her origin is in the mouth of the bay and she stands wholly on its +x side.
    /// </summary>
    public sealed class Tender : MonoBehaviour
    {
        const float Deep = 7.4f, Tall = 3.6f, Long = 8.6f;     // the bay: in from the mouth, up and down, fore and aft
        const float ArmX = 2.2f, Upper = 1.7f, Fore = 1.6f;
        const int Slats = 6;

        static readonly Color Paint = new Color(0.62f, 0.63f, 0.66f), Worn = new Color(0.44f, 0.42f, 0.4f), Amber = new Color(1f, 0.72f, 0.38f), Work = new Color(0.88f, 0.95f, 1f), Beacon = new Color(1f, 0.16f, 0.12f);

        /// <summary>Where the ship lies in the bay, from the origin.</summary>
        public static readonly Vector3 Cradle = new Vector3(ArmX, 0f, -0.4f);
        /// <summary>From the origin back to her stern and forward to her bow.</summary>
        public const float Astern = 24f, Ahead = 64f;

        public bool Whole { get; private set; }
        /// <summary>How far the arms have hold, 0 to 1, and how far the shutter is down.</summary>
        public float Grip { get; set; }
        public float Shut { get; set; }

        readonly Transform[] shoulder = new Transform[2], elbow = new Transform[2];
        readonly Transform[,] finger = new Transform[2, 2];
        readonly Transform[] slat = new Transform[Slats];
        readonly Transform[] beacon = new Transform[4];
        Transform saddle, hoist, hook, dish, lamp;
        Light bay, cabin, flash;
        float clock, busy, hoistZ = 5.5f;

        public static Tender Create(Transform parent)
        {
            var go = new GameObject("Tender");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Tender>();
        }

        // ---------------------------------------------------------------- building her, a piece of the ship a frame

        /// <summary>visits: how many times she has been met, chalked up on the wall of the bay.</summary>
        public IEnumerator Build(int visits)
        {
            Material plate = Skins.Of(Surface.Plate, new Color(0.3f, 0.31f, 0.34f), 1.6f, 0.05f), dark = Skins.Of(Surface.Plate, new Color(0.15f, 0.155f, 0.17f), 1.1f, 0.03f);
            Material hazard = Skins.Of(Surface.Hazard, new Color(0.62f, 0.5f, 0.16f), 0.9f, 0.08f), steel = Look.Lit(new Color(0.5f, 0.52f, 0.56f), 0.05f), ram = Look.Lit(new Color(0.75f, 0.77f, 0.8f), 0.08f);
            Material rooms = Skins.Of(Surface.Windows, new Color(0.2f, 0.19f, 0.18f), 2.2f, 0.2f, Amber * 1.6f);

            // The bay.
            Transform s = Joint(transform, "Bay", Vector3.zero);
            Kitbash.Of("Hangars_Floor").Fill(Deep, 0.8f, Long * 2f).Paint(Livery.Grey, Worn, 0.8f).Put(s, P(Deep * 0.5f, -Tall - 0.4f, 0f));
            Kitbash.Of("Hangars_Floor").Fill(Deep, 0.8f, Long * 2f).Paint(Livery.Grey, Worn, 0.8f).Put(s, P(Deep * 0.5f, Tall + 0.4f, 0f), P(180f, 0f, 0f));
            Block(s, plate, P(0.5f, Tall * 2f, Long * 2f), P(Deep, 0f, 0f));
            for (int e = -1; e <= 1; e += 2)
            {
                Block(s, plate, P(Deep, Tall * 2f, 0.4f), P(Deep * 0.5f, 0f, e * Long));
                Kitbash.Of("Hangars_Beam").Fill(1.1f, Tall * 2f + 1.6f, 1.2f).Paint(Livery.Grey, Paint, 0.6f).Put(s, P(0.45f, 0f, e * Long));
                Block(s, hazard, P(0.2f, 0.3f, Long * 2f - 1.2f), P(0f, e * (Tall + 0.32f), 0f));
            }
            for (int i = 0; i < 4; i++) Kitbash.Of("Hangars_BeamShort").Fill(0.5f, Tall * 2f, 0.5f).Paint(Livery.Grey, Worn, 0f).Put(s, P(Deep - 0.45f, 0f, -6f + i * 4f));
            Block(s, rooms, P(0.1f, 1.1f, 6.4f), P(Deep - 0.28f, 1.7f, 2f));
            Bit(s, "Strip", MeshKit.Box(P(0.12f, 0.12f, 12f)), Look.Glow(Work, 2.4f), P(5.2f, Tall - 0.12f, 0f));
            Bit(s, "Strip", MeshKit.Box(P(0.12f, 0.12f, 12f)), Look.Glow(Work, 2.4f), P(0.9f, Tall - 0.12f, 0f));
            Block(s, steel, P(0.25f, 0.22f, Long * 2f - 1.2f), P(3.6f, Tall - 0.2f, 0f));      // the hoist's rail
            Lived(s, visits, steel, dark, hazard);
            Kitbash.Join(s);
            yield return null;

            // The hull over and under it, and outboard.
            s = Joint(transform, "Hull", Vector3.zero);
            Kitbash.Of("VoidWhale_Main_Body").Fill(15f, 7.6f, 36f).Paint(Livery.Grey, Paint, 1.5f).Put(s, P(9.4f, 8.6f, 5f));
            yield return null;
            Kitbash.Of("GalacticLeopard_Main_Core").Fill(14f, 7f, 38f).Paint(Livery.Grey, Paint, 1.5f).Put(s, P(9.2f, -8.1f, 6f));
            yield return null;
            Kitbash.Of("VoidWhale_Main_Side").Fill(8f, 9.4f, 34f).Paint(Livery.Grey, Worn, 1.2f).Put(s, P(12.2f, 0f, 5f));
            Kitbash.Of("GalacticLeopard_Parts_ControlRoom").Fill(11f, 4.4f, 9f).Paint(Livery.Grey, Paint, 2.2f).Put(s, P(9.4f, 14f, 13f));
            Kitbash.Join(s);
            yield return null;

            // Forward: the hold, what is lashed to it, and the bow.
            s = Joint(transform, "Forward", Vector3.zero);
            Kitbash.Of("Storage_Passage").Fill(9f, 8.6f, 24f).Paint(Livery.Grey, Worn, 1.6f).Put(s, P(9.8f, 0f, 30f));
            Kitbash.Of("GalacticLeopard_Main_Forepart").Fill(12f, 8f, 26f).Paint(Livery.Grey, Paint, 1.6f).Put(s, P(9.8f, 0f, 50f));
            yield return null;
            for (int i = 0; i < 6; i++)
            {
                Livery l = i == 1 || i == 4 ? Livery.Red : Livery.Grey;
                Kitbash.Of("Storage_Tank").Fill(2.3f, 2.3f, 5f).Paint(l, l == Livery.Red ? new Color(0.8f, 0.7f, 0.64f) : Worn, 0.5f).Put(s, P(4.1f, 1.5f - i / 3 * 2.8f, 13.5f + i % 3 * 5.6f));
                Block(s, steel, P(0.14f, 2.7f, 0.22f), P(2.9f, 1.5f - i / 3 * 2.8f, 13.5f + i % 3 * 5.6f));
            }
            Kitbash.Of("Bridge_Truss").Deep(18f).Paint(Livery.Grey, Worn, 0f).Put(s, P(5f, 5.2f, 34f));
            Kitbash.Of("Bridge_Antenna").Tall(7f).Pivot(0f, -1f, 0f).Paint(Livery.Grey, Worn, 0f).Put(s, P(12f, 12f, 21f));
            // A plate off another ship, and her name on the bow in lamps' reach of the ring.
            Block(s, Skins.Of(Surface.Plate, new Color(0.42f, 0.24f, 0.18f), 1f, 0.05f), P(0.1f, 2.6f, 3.4f), P(3.72f, -1.2f, 45f), P(0f, 0f, 4f));
            Letters(s, "ISOBEL", P(3.6f, 1.6f, 41f), Look.Lit(new Color(0.85f, 0.86f, 0.88f), 0.3f));
            Kitbash.Join(s);
            yield return null;

            // Astern: two drives.
            s = Joint(transform, "Drives", Vector3.zero);
            for (int i = 0; i < 2; i++) Kitbash.Of("VoidWhale_Parts_Thruster").Fill(6f, 6f, 11f).Paint(Livery.Grey, Worn, 1f).Put(s, P(6.2f + i * 6.6f, 8.6f, -17f));
            Kitbash.Of("VoidWhale_Main_End").Fill(12f, 6f, 9f).Paint(Livery.Grey, Worn, 1f).Put(s, P(9.4f, -8.1f, -16f));
            Kitbash.Join(s);
            for (int i = 0; i < 2; i++) Exhaust.Make(transform, 1.7f, 8f, new Color(1f, 0.6f, 0.26f), P(6.2f + i * 6.6f, 8.6f, -22.4f), Quaternion.identity);
            yield return null;

            Moving(plate, dark, steel, ram, hazard);
            Lit();
            Pose();
            Whole = true;
        }

        static void Block(Transform on, Material m, Vector3 size, Vector3 at, Vector3 degrees = default) => Bit(on, "Plate", MeshKit.Box(size), m, at, degrees);

        /// <summary>What people leave about a place they work in.</summary>
        static void Lived(Transform s, int visits, Material steel, Material dark, Material hazard)
        {
            // Lockers with one door open, a bench and a stool pushed back from it, a coat on a hook, coils of hose.
            for (int i = 0; i < 4; i++) Block(s, i == 2 ? hazard : dark, P(0.6f, 1.9f, 0.8f), P(6.7f, -Tall + 0.95f, 4f + i * 0.86f));
            Block(s, dark, P(0.6f, 1.7f, 0.06f), P(6.2f, -Tall + 0.95f, 4.2f), P(0f, 24f, 0f));
            Block(s, steel, P(0.8f, 0.08f, 2.4f), P(6.5f, -Tall + 0.95f, -3f));
            for (int e = -1; e <= 1; e += 2) Block(s, steel, P(0.7f, 0.95f, 0.08f), P(6.5f, -Tall + 0.47f, -3f + e * 1.1f));
            Block(s, dark, P(0.4f, 0.08f, 0.4f), P(5.4f, -Tall + 0.6f, -2.6f), P(0f, 30f, 0f));
            Block(s, steel, P(0.08f, 0.6f, 0.08f), P(5.4f, -Tall + 0.3f, -2.6f));
            Block(s, Look.Lit(new Color(0.35f, 0.24f, 0.13f), 0.04f), P(0.12f, 1f, 0.5f), P(7f, 0.1f, 6.6f), P(0f, 0f, 5f));
            for (int i = 0; i < 3; i++)
                Bit(s, "Hose", Turned("tender hose", 14, -0.09f, 0.42f, -0.09f, 0.58f, 0.09f, 0.58f, 0.09f, 0.42f, -0.09f, 0.42f), Look.Lit(new Color(0.13f, 0.12f, 0.12f), 0.03f), P(7.05f - i * 0.04f, -0.9f, -5f - i * 0.3f), P(0f, 90f, 0f));
            // A stroke for every time this ship has come in, in fives, on the wall that faces it.
            Material chalk = Look.Lit(new Color(0.8f, 0.8f, 0.76f), 0.35f);
            for (int i = 0; i < Mathf.Min(visits, 25); i++)
            {
                int five = i / 5, k = i % 5;
                Vector3 at = P(4.2f + five * 0.75f + k * 0.12f, 0.5f, Long - 0.22f);
                if (k < 4) Block(s, chalk, P(0.03f, 0.42f, 0.02f), at, P(0f, 0f, (i * 37 % 9) - 4f));
                else Block(s, chalk, P(0.03f, 0.62f, 0.02f), P(4.2f + five * 0.75f + 0.18f, 0.5f, Long - 0.23f), P(0f, 0f, 58f));
            }
        }

        // Letters of upright and level strokes, three wide and five high, for a name painted on a hull. Read from the ring, so it runs forward.
        static void Letters(Transform s, string word, Vector3 at, Material paint)
        {
            for (int n = 0; n < word.Length; n++)
            {
                string rows = word[n] switch
                {
                    'I' => "###.#..#..#.###", 'S' => "####..###..####", 'O' => "####.##.##.####", 'B' => "##.#.####.#.###", 'E' => "####..##.#..###", 'L' => "#..#..#..#..###", _ => "..............."
                };
                for (int r = 0; r < 5; r++)
                    for (int c = 0; c < 3; c++)
                        if (rows[r * 3 + c] == '#') Block(s, paint, P(0.06f, 0.36f, 0.36f), at + P(0f, -r * 0.36f, (n * 4 + c) * 0.36f));
            }
        }

        /// <summary>All of her that moves.</summary>
        void Moving(Material plate, Material dark, Material steel, Material ram, Material hazard)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                shoulder[i] = Joint(transform, "Arm", P(ArmX, Tall - 0.15f, side * 0.55f));
                Knuckle(shoulder[i], 0.42f, 0.3f, steel);
                Kitbash.Of("MeteorMantis_Arm").Fill(0.5f, 0.46f, Upper).Pivot(0f, 0f, -1f).Paint(Livery.Grey, Paint, 0.4f).Put(shoulder[i], default, P(90f, 0f, 0f));
                elbow[i] = Joint(shoulder[i], "Fore", P(0f, -Upper, 0f));
                Knuckle(elbow[i], 0.34f, 0.24f, steel);
                Kitbash.Of("StriderOx_Arm").Fill(0.36f, 0.4f, Fore - 0.2f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, Worn, 0.4f).Put(elbow[i], default, P(90f, 0f, 0f));
                Transform wrist = Joint(elbow[i], "Wrist", P(0f, -Fore + 0.2f, 0f));
                Knuckle(wrist, 0.3f, 0.16f, dark);
                for (int f = 0; f < 2; f++)
                {
                    finger[i, f] = Joint(wrist, "Finger", P(f == 0 ? -0.16f : 0.16f, 0f, 0f));
                    Mesh claw = Foundry.Hull("tender finger", Rib(0f, 0.07f, 0.1f, 0.02f), Rib(0.28f, 0.08f, 0.09f, 0.02f), Rib(0.5f, 0.05f, 0.05f, 0.01f));
                    Bit(finger[i, f], "Claw", claw, ram, default, P(90f, 0f, 0f));
                    Kitbash.Join(finger[i, f]);
                }
                Kitbash.Join(wrist, finger[i, 0], finger[i, 1]);
                Kitbash.Join(elbow[i], wrist);
                Kitbash.Join(shoulder[i], elbow[i]);
            }

            saddle = Joint(transform, "Saddle", P(ArmX, -Tall, 0f));
            Bit(saddle, "Ram", Turned("tender ram", 10, 0f, 0f, 0f, 0.22f, 2.9f, 0.22f, 2.9f, 0f), ram, P(0f, -0.3f, 0f), P(-90f, 0f, 0f));
            Kitbash.Of("Storage_Clamp").Fill(1.1f, 0.4f, 2.2f).Paint(Livery.Grey, Worn, 0.4f).Put(saddle, P(0f, 2.7f, 0f));
            for (int e = -1; e <= 1; e += 2) Block(saddle, dark, P(0.16f, 0.3f, 1.8f), P(e * 0.42f, 2.98f, 0f), P(0f, 0f, e * -24f));
            Kitbash.Join(saddle);

            hoist = Joint(transform, "Hoist", P(3.6f, Tall - 0.5f, hoistZ));
            Kitbash.Of("Bridge_TurretRotator").Fill(0.9f, 0.5f, 1.1f).Paint(Livery.Grey, Paint, 0.4f).Put(hoist);
            hook = Joint(hoist, "Hook", P(0f, -1.2f, 0f));
            Block(hook, dark, P(0.04f, 1.2f, 0.04f), P(0f, 0.6f, 0f));
            Kitbash.Of("SpaceSphinx_MecHand1").Fit(0.8f).Paint(Livery.Grey, Worn, 0f).Put(hook, default, P(90f, 0f, 0f));
            Kitbash.Join(hook);
            Kitbash.Join(hoist, hook);

            // A work lamp left hanging on its lead.
            lamp = Joint(transform, "Lamp", P(5.4f, Tall - 0.1f, 6f));
            Block(lamp, dark, P(0.03f, 1.5f, 0.03f), P(0f, -0.75f, 0f));
            Block(lamp, hazard, P(0.22f, 0.12f, 0.22f), P(0f, -1.5f, 0f));
            Bit(lamp, "Bulb", MeshKit.Octa(0.11f, 0.13f, 0.11f), Look.Glow(Amber, 2.6f), P(0f, -1.64f, 0f));

            Mesh one = MeshKit.Box(P(0.12f, 1.26f, Long * 2f - 1.3f)), rib = MeshKit.Box(P(0.1f, 0.12f, Long * 2f - 1.3f));
            for (int i = 0; i < Slats; i++)
            {
                slat[i] = Joint(transform, "Slat", Vector3.zero);
                Bit(slat[i], "Slat", one, plate);
                Bit(slat[i], "Rib", rib, i == Slats - 1 ? hazard : dark, P(-0.08f, -0.5f, 0f));
            }

            dish = Joint(transform, "Dish", P(6.5f, 16.5f, 10f));
            Kitbash.Of("VoidWhale_Parts_Dish").Fit(3.6f).Pivot(0f, 0f, -1f).Paint(Livery.Grey, Paint, 0.4f).Put(dish, default, P(-20f, 0f, 0f));

            Vector3[] at = { P(0.2f, Tall + 0.9f, Long), P(0.2f, Tall + 0.9f, -Long), P(3.4f, 4.4f, 38f), P(3.8f, -4f, 60f) };
            for (int i = 0; i < at.Length; i++) beacon[i] = FoeArt.Lamp(transform, "Beacon", at[i], Beacon, 0.34f);
        }

        void Lit()
        {
            Light One(string name, Vector3 at, Color c, float range)
            {
                Light l = Joint(transform, name, at).gameObject.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.color = c;
                l.range = range;
                l.intensity = 0f;
                return l;
            }
            bay = One("Bay Light", P(1.6f, 2.6f, -2.4f), Work, 15f);
            cabin = One("Cabin Light", P(5.6f, 1f, 4f), Amber, 11f);
            flash = One("Beacon Light", P(-1.2f, 3.2f, 16f), Beacon, 16f);
        }

        // ---------------------------------------------------------------- at work

        /// <summary>Something is being fitted or taken off: the hoist comes over and there are sparks for a moment.</summary>
        public void Busy() => busy = 1.5f;

        void Update()
        {
            if (!Whole) return;
            float dt = Time.deltaTime;
            clock += dt;
            busy -= dt;
            hoistZ = Mathf.Lerp(hoistZ, busy > 0f ? 0.4f : 5.5f, 1f - Mathf.Exp(-dt * (busy > 0f ? 5f : 1.2f)));
            if (busy > 0.15f && busy < 1f && Random.value < dt * 16f)
                Effects.I.Sparks(transform.TransformPoint(Cradle + new Vector3(Random.Range(-0.9f, 0.9f), 0.25f, Random.Range(-1f, 0.6f))), new Color(1f, 0.85f, 0.6f), 3);
            Pose();
        }

        void Pose()
        {
            float g = Mathf.SmoothStep(0f, 1f, Grip);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                // Folded up under the roof, or down with a hand on each wing root. A little life in them either way.
                float sway = Mathf.Sin(clock * 0.7f + i * 2f) * 1.5f * (1f - g);
                shoulder[i].localRotation = Quaternion.Euler(-side * (Mathf.Lerp(74f, 26f, g) + sway), 0f, 0f);
                elbow[i].localRotation = Quaternion.Euler(side * Mathf.Lerp(150f, 44f, g), 0f, 0f);
                for (int f = 0; f < 2; f++) finger[i, f].localRotation = Quaternion.Euler(0f, 0f, (f == 0 ? -1f : 1f) * Mathf.Lerp(34f, 6f, Mathf.InverseLerp(0.6f, 1f, Grip)));
            }
            saddle.localPosition = new Vector3(ArmX, -Tall - Mathf.Lerp(1.5f, -0.3f, g), 0f);
            hoist.localPosition = new Vector3(3.6f, Tall - 0.5f, hoistZ);
            hook.localRotation = Quaternion.Euler(Mathf.Sin(clock * 1.3f) * 3f, clock * 7f, 0f);
            lamp.localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.9f) * 4f, 0f, Mathf.Cos(clock * 0.7f) * 3f);
            dish.localRotation = Quaternion.Euler(0f, clock * 16f, 0f);
            // The slats hang one behind another under the lintel and run down together, the lowest furthest.
            float s = Mathf.SmoothStep(0f, 1f, Shut);
            for (int i = 0; i < Slats; i++) slat[i].localPosition = new Vector3(0.12f + 0.13f * (Slats - 1 - i), Mathf.Lerp(Tall + 0.95f, Tall - 0.6f - i * 1.2f, s), 0f);
            for (int i = 0; i < beacon.Length; i++) beacon[i].localScale = Vector3.one * (0.25f + Pulse(i * 0.5f));
            bay.intensity = 26f;
            cabin.intensity = 12f + (busy > 0.15f && busy < 1f ? 14f * Mathf.PerlinNoise(clock * 30f, 0f) : 0f);
            flash.intensity = 14f * Pulse(1f);
        }

        // On and off slowly, with no edge to it.
        float Pulse(float late) { float p = 0.5f + 0.5f * Mathf.Sin(clock * 2.1f - late); return p * p; }

        void OnDestroy() => MeshKit.ReleaseOwned(gameObject);
    }
}
