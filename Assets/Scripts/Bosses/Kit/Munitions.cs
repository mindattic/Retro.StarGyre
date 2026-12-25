using UnityEngine;
using static StarGyre.Shipwright;

namespace StarGyre
{
    /// <summary>
    /// The hardware the kit's attacks throw (RSG-T218): a missile, a gun drone, a hunter, a mine and an arc emitter. Each is made once in each
    /// colour and copied from then on, so all of a kind share meshes and materials: whoever puts one in play must not release them. What a
    /// roll goes through is drawn in ghost materials, so that its own reach, not its skin, decides what it hits.
    /// </summary>
    static class Munitions
    {
        static readonly Color Steel = new Color(0.36f, 0.38f, 0.42f), Dark = new Color(0.13f, 0.135f, 0.15f);

        /// <summary>The boss's colour as paint: its hue, never brighter than a painted plate.</summary>
        static Color Paint(Color c, float bright) { c *= bright / Mathf.Max(0.01f, c.maxColorComponent); c.a = 1f; return c; }

        static void Ghosts(Transform root) { foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = Signals.Ghost(r.sharedMaterial); }

        /// <summary>A metre and a half long, nose at +z, four fins; the exhaust is put on by whoever flies it.</summary>
        public static Transform Missile(Transform on, Color c) => Foes.Copy("kit missile " + c, on, root =>
        {
            Kitbash.Of("SpaceExcalibur_Missile").Fit(1.5f).Paint(Livery.Grey, Color.Lerp(new Color(0.7f, 0.7f, 0.74f), Paint(c, 0.8f), 0.3f), 0f).Put(root);
            Material paint = Skins.Of(Surface.Plate, Paint(c, 0.5f), 0.5f, 0.15f);
            for (int i = 0; i < 4; i++) Of("NightAye_WingMini", paint).Fit(0.42f).Pivot(0f, -1f, 0f).Put(root, P(0f, 0f, -0.5f), P(0f, 0f, 45f + i * 90f));
            Ghosts(root);
            Kitbash.Join(root);
        });

        /// <summary>A gun drone, its gun at -z: an armoured pod with a sensor collar, two stub wings and a barrel under its chin.</summary>
        public static Transform Drone(Transform on, Color c) => Foes.Copy("kit drone " + c, on, root =>
        {
            Material armour = Skins.Of(Surface.Plate, Paint(c, 0.42f), 0.7f, 0.12f), steel = Skins.Of(Surface.Plate, Steel, 0.6f), dark = Skins.Of(Surface.Plate, Dark, 0.5f);
            Bit(root, "Pod", Turned("kit drone pod", 12, -0.44f, 0f, -0.44f, 0.15f, -0.36f, 0.25f, -0.14f, 0.34f, 0.12f, 0.34f, 0.36f, 0.24f, 0.44f, 0.18f, 0.44f, 0f), armour);
            Bit(root, "Collar", Turned("kit drone collar", 12, -0.12f, 0.33f, -0.1f, 0.39f, 0.04f, 0.39f, 0.07f, 0.33f), dark);
            // What was never solid stays so: shots pass its wings and barrel, and stop at the pod.
            var trim = new GameObject("Trim").transform;
            trim.SetParent(root, false);
            Of("MeteorMantis_Weapon", steel).Fill(0.2f, 0.24f, 1f).Put(trim, P(0f, -0.1f, -0.42f), P(0f, 180f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Of("NightAye_WingMini", armour).Fit(0.8f).Pivot(0f, -1f, 0f).Put(trim, P(s * 0.3f, 0.02f, 0.06f), P(0f, 0f, s * -97f));
                Bit(trim, "Thruster", Turned("kit drone thruster", 10, -0.16f, 0.05f, -0.1f, 0.1f, 0.12f, 0.1f, 0.22f, 0.075f, 0.14f, 0.05f), dark, P(s * 0.52f, -0.04f, 0.16f));
            }
            Ghosts(trim);
            Kitbash.Join(root);
        });

        /// <summary>A hunter, running along +x: an armoured dart with a blunt ram of a nose, raked fins above and below, and one wide engine.</summary>
        public static Transform Hunter(Transform on, Color c) => Foes.Copy("kit hunter " + c, on, root =>
        {
            Material armour = Skins.Of(Surface.Plate, Paint(c, 0.42f), 0.9f, 0.14f), steel = Skins.Of(Surface.Plate, Steel, 0.7f), dark = Skins.Of(Surface.Plate, Dark, 0.6f);
            Vector3 along = P(0f, 90f, 0f);
            // The ram is the one part that is solid, where the head has always been.
            Bit(root, "Ram", Turned("kit hunter ram", 10, 0f, 0.3f, 0.5f, 0.3f, 0.78f, 0.24f, 1f, 0.1f, 1.04f, 0f), steel, P(0f, 0f, -0.08f), along);
            var trim = new GameObject("Trim").transform;
            trim.SetParent(root, false);
            Bit(trim, "Body", Turned("kit hunter body", 12, -1.08f, 0.2f, -1.02f, 0.3f, -0.8f, 0.3f, -0.72f, 0.36f, -0.2f, 0.39f, 0.12f, 0.31f), armour, default, along);
            Bit(trim, "Nozzle", Turned("kit hunter nozzle", 12, -1f, 0.17f, -1.2f, 0.24f, -1.2f, 0.29f, -0.98f, 0.24f), dark, default, along);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++) Of("NightAye_WingMini", armour).Fit(0.7f - 0.2f * k).Pivot(0f, -1f, 0f).Put(trim, P(-0.62f + 0.75f * k, s * 0.28f, 0f), P(s > 0 ? 0f : 180f, 90f, 0f));
            Ghosts(trim);
            Kitbash.Join(root);
        });

        /// <summary>A mine that grips the outside of the ring (which lies at -x) with two hooked claws, its lamp in a well facing -z. Gives back
        /// the lamp's lens, to be lit.</summary>
        public static MeshRenderer Mine(Transform on, Color c) => Foes.Copy("kit mine " + c, on, root =>
        {
            Material armour = Skins.Of(Surface.Plate, new Color(0.25f, 0.26f, 0.3f), 0.8f, 0.08f), paint = Skins.Of(Surface.Plate, Paint(c, 0.5f), 0.5f, 0.2f), dark = Skins.Of(Surface.Plate, Dark, 0.5f);
            Bit(root, "Case", Turned("kit mine case", 14, -0.14f, 0f, -0.14f, 0.18f, -0.32f, 0.22f, -0.33f, 0.31f, -0.2f, 0.5f, 0.08f, 0.55f, 0.23f, 0.42f, 0.23f, 0f), armour);
            Bit(root, "Band", Turned("kit mine band", 14, -0.29f, 0.35f, -0.31f, 0.38f, -0.25f, 0.46f, -0.21f, 0.45f), paint);
            for (int i = 0; i < 6; i++) Bit(root, "Lug", Turned("kit mine lug", 6, -0.07f, 0f, -0.07f, 0.04f, 0.05f, 0.05f), dark, Quaternion.Euler(0f, 0f, 30f + 60f * i) * P(0.5f, 0f, -0.17f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bit(root, "Shoulder", Turned("kit mine shoulder", 10, -0.15f, 0f, -0.15f, 0.09f, -0.11f, 0.12f, 0.11f, 0.12f, 0.15f, 0.09f, 0.15f, 0f), dark, P(-0.24f, s * 0.42f, 0f));
                Bit(root, "Claw", Foundry.Rod("kit mine claw " + s, 7, 0.095f, 0.022f, P(-0.24f, s * 0.42f, 0f), P(-0.46f, s * 0.54f, 0f), P(-0.68f, s * 0.5f, 0f), P(-0.83f, s * 0.34f, 0f)), paint);
            }
            var lens = Bit(root, "Lens", Turned("kit mine lens", 12, -0.24f, 0f, -0.22f, 0.09f, -0.13f, 0.16f), Look.Glow(c, 1f));
            Kitbash.Join(root, lens);
        }).Find("Lens").GetComponent<MeshRenderer>();

        /// <summary>An arc emitter, its electrode at +z: a can, a stack of insulators, and three prongs round the tip.</summary>
        public static Transform Emitter(Transform on, Color c) => Foes.Copy("kit emitter " + c, on, root =>
        {
            Material can = Skins.Of(Surface.Plate, new Color(0.3f, 0.31f, 0.35f), 0.7f, 0.1f), glaze = Skins.Of(Surface.Plate, Paint(c, 0.32f), 1.4f, 0.2f), copper = Skins.Of(Surface.Plate, new Color(0.62f, 0.36f, 0.2f), 0.5f, 0.1f);
            Bit(root, "Can", Turned("kit emitter can", 14, -0.95f, 0f, -0.95f, 0.26f, -0.88f, 0.36f, -0.4f, 0.36f, -0.34f, 0.42f, -0.24f, 0.42f, -0.18f, 0.28f, -0.18f, 0f), can);
            Bit(root, "Insulators", Turned("kit emitter stack", 14, -0.2f, 0.16f, -0.14f, 0.29f, -0.09f, 0.3f, -0.04f, 0.15f, 0f, 0.25f, 0.05f, 0.26f, 0.1f, 0.13f, 0.14f, 0.21f, 0.19f, 0.22f, 0.24f, 0.1f), glaze);
            Bit(root, "Electrode", Turned("kit emitter tip", 10, 0.22f, 0.1f, 0.34f, 0.08f, 0.4f, 0.13f, 0.5f, 0.12f, 0.58f, 0.05f, 0.6f, 0f), copper);
            for (int i = 0; i < 3; i++) Bit(root, "Prong", Foundry.Rod("kit emitter prong", 6, 0.055f, 0.018f, P(0.36f, 0f, -0.32f), P(0.46f, 0f, 0.05f), P(0.4f, 0f, 0.4f), P(0.24f, 0f, 0.62f)), copper, default, P(0f, 0f, 90f + i * 120f));
            Ghosts(root);
            Kitbash.Join(root);
        });
    }
}
