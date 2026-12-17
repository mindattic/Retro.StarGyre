using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The lava world's attackers (RSG-T71). An Ember is a fire sprite: a white-hot core in a crown of flame
    /// petals with flakes of cooled rock circling it, spitting fireballs (a Gunner). A Magmite is a squat golem
    /// of black basalt split by glowing lava seams, with two heavy fists and a furnace mouth, that soaks up shots
    /// and dives (a Bruiser). Black rock, orange and white heat.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color LavaBasalt = new Color(0.14f, 0.1f, 0.09f);
        static readonly Color LavaBasaltLight = new Color(0.26f, 0.18f, 0.15f);
        static readonly Color LavaGlow = new Color(1f, 0.42f, 0.08f);
        static readonly Color LavaHot = new Color(1f, 0.82f, 0.4f);
        static readonly Color LavaRed = new Color(0.95f, 0.18f, 0.06f);

        partial void BuildLava(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Ember:
                {
                    color = LavaGlow;
                    MeshKit.Child(model, "Core", MeshKit.Octa(0.26f, 0.3f, 0.26f), Look.Glow(LavaHot, 3f), Vector3.zero, Vector3.zero);
                    // A crown of flame petals round the core, licking outward.
                    MeshKit.Child(model, "Flame", MeshKit.Star(6, 0.62f, 0.22f, 0.16f), Look.Glow(LavaGlow, 2.4f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Flame Inner", MeshKit.Star(6, 0.42f, 0.18f, 0.2f), Look.Glow(LavaRed, 2.2f), new Vector3(0f, 0f, 0.05f), new Vector3(0f, 0f, 30f));
                    // A tail of fire behind it.
                    MeshKit.Child(model, "Tail", MeshKit.Pyramid(5, 0.22f, 0.7f), Look.Glow(LavaGlow, 2f), new Vector3(0f, 0f, 0.3f), new Vector3(90f, 0f, 0f));
                    // Flakes of cooled rock circling it.
                    for (int f = 0; f < 4; f++)
                    {
                        float a = f * Mathf.PI * 0.5f + 0.4f;
                        MeshKit.Child(model, "Flake", MeshKit.Ico(0.1f, 0, 0.3f, f), Look.Lit(LavaBasaltLight), new Vector3(Mathf.Cos(a) * 0.55f, Mathf.Sin(a) * 0.55f, -0.05f), new Vector3(f * 40f, f * 70f, 0f));
                    }
                    MeshKit.Child(model, "Muzzle", MeshKit.Box(new Vector3(0.14f, 0.14f, 0.14f)), Look.Glow(Look.EnemyShot, 3f), new Vector3(0f, -0.2f, -0.28f), Vector3.zero);
                    Hp = 2; Radius = 0.62f; Points = 200; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
                case EnemyKind.Magmite:
                {
                    color = LavaBasaltLight;
                    // The body: a chunky lump of basalt, the lava seams glowing through it.
                    MeshKit.Child(model, "Seams", MeshKit.Ico(0.6f, 1, 0f), Look.Glow(LavaGlow, 2.2f), new Vector3(0f, 0.05f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Body", MeshKit.Ico(0.68f, 1, 0.36f, 4), Look.Lit(LavaBasalt, 0.1f), new Vector3(0f, 0.05f, 0f), new Vector3(10f, 30f, 0f));
                    MeshKit.Child(model, "Brow", MeshKit.Box(new Vector3(0.75f, 0.16f, 0.3f)), Look.Lit(LavaBasaltLight), new Vector3(0f, 0.32f, -0.5f), new Vector3(-10f, 0f, 0f));
                    // Eyes under the brow and a furnace mouth.
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.1f, 0.07f, 0.06f), Look.Glow(LavaHot, 3.2f), new Vector3(-0.2f, 0.18f, -0.6f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.1f, 0.07f, 0.06f), Look.Glow(LavaHot, 3.2f), new Vector3(0.2f, 0.18f, -0.6f), Vector3.zero);
                    MeshKit.Child(model, "Mouth", MeshKit.Box(new Vector3(0.42f, 0.12f, 0.08f)), Look.Glow(LavaRed, 3f), new Vector3(0f, -0.12f, -0.62f), Vector3.zero);
                    // Two heavy fists on stubby arms.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MeshKit.Child(model, "Arm", MeshKit.Box(new Vector3(0.36f, 0.2f, 0.2f)), Look.Lit(LavaBasalt), new Vector3(side * 0.72f, -0.05f, -0.1f), new Vector3(0f, 0f, side * -25f));
                        MeshKit.Child(model, "Fist", MeshKit.Ico(0.24f, 0, 0.25f, side + 2), Look.Lit(LavaBasaltLight, 0.08f), new Vector3(side * 0.92f, -0.28f, -0.15f), Vector3.zero);
                        MeshKit.Child(model, "Knuckle", MeshKit.Octa(0.08f, 0.08f, 0.08f), Look.Glow(LavaGlow, 2.6f), new Vector3(side * 0.92f, -0.28f, -0.38f), Vector3.zero);
                    }
                    Hp = 5; Radius = 0.85f; Points = 450; role = EnemyKind.Bruiser;
                    done = true;
                    break;
                }
            }
        }
    }
}
