using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The ship graveyard's attackers (RSG-T63): what is still running in the wreckage of the Glass Front battle.
    /// A Turret is an automated point-defence mount torn off a hulk, still tracking and firing (flies like a
    /// Gunner); Scrap is a tumbling drone stitched together from both empires' parts - half a crimson wedge,
    /// half an azure dart, sparking where they're welded (a Weaver).
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color WreckSteel = new Color(0.36f, 0.34f, 0.38f);
        static readonly Color WreckCrimson = new Color(0.55f, 0.22f, 0.2f);
        static readonly Color WreckAzure = new Color(0.25f, 0.4f, 0.58f);
        static readonly Color WreckSpark = new Color(1f, 0.7f, 0.3f);

        partial void BuildWreck(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Turret:
                {
                    color = new Color(0.75f, 0.35f, 0.3f);
                    // The torn mounting plate, the turret dome on it and twin barrels pointing at the ring.
                    MeshKit.Child(model, "Mount", MeshKit.Prism(6, 0.5f, 0.16f, 0.26f), Look.Lit(WreckSteel), new Vector3(0f, 0.18f, 0.08f), Vector3.zero);
                    MeshKit.Child(model, "Dome", MeshKit.Ico(0.34f, 0, 0.12f, 2), Look.Lit(WreckCrimson, 0.35f), new Vector3(0f, 0.05f, -0.05f), Vector3.zero);
                    for (int side = -1; side <= 1; side += 2)
                        MeshKit.Child(model, "Barrel", MeshKit.Box(new Vector3(0.09f, 0.55f, 0.09f)), Look.Lit(WreckSteel), new Vector3(side * 0.11f, -0.32f, -0.12f), Vector3.zero);
                    MeshKit.Child(model, "Muzzle", MeshKit.Box(new Vector3(0.32f, 0.1f, 0.12f)), Look.Glow(Look.EnemyShot, 3f), new Vector3(0f, -0.6f, -0.12f), Vector3.zero);
                    // Ripped cables hanging off the back, and its tracking eye.
                    MeshKit.Child(model, "Cable", MeshKit.Box(new Vector3(0.05f, 0.4f, 0.05f)), Look.Lit(new Color(0.15f, 0.15f, 0.17f)), new Vector3(0.3f, 0.45f, 0.1f), new Vector3(0f, 0f, 35f));
                    MeshKit.Child(model, "Cable", MeshKit.Box(new Vector3(0.05f, 0.32f, 0.05f)), Look.Lit(new Color(0.15f, 0.15f, 0.17f)), new Vector3(-0.28f, 0.48f, 0.1f), new Vector3(0f, 0f, -25f));
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.11f, 0.11f, 0.08f), Look.Glow(Look.Danger, 3.2f), new Vector3(0f, 0.08f, -0.36f), Vector3.zero);
                    Hp = 3; Radius = 0.62f; Points = 250; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
                case EnemyKind.Scrap:
                {
                    color = new Color(0.7f, 0.55f, 0.85f);
                    // Half a crimson wedge welded to half an azure dart, with the seam still sparking.
                    MeshKit.Child(model, "Wedge", MeshKit.Pyramid(3, 0.42f, 0.7f), Look.Lit(WreckCrimson, 0.3f), new Vector3(-0.2f, 0f, 0f), new Vector3(0f, 0f, 90f));
                    MeshKit.Child(model, "Dart", MeshKit.Octa(0.2f, 0.5f, 0.2f), Look.Lit(WreckAzure, 0.3f), new Vector3(0.22f, 0f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Vane", MeshKit.Box(new Vector3(0.5f, 0.06f, 0.2f)), Look.Lit(WreckAzure), new Vector3(0.3f, -0.3f, 0f), new Vector3(0f, 0f, 25f));
                    MeshKit.Child(model, "Plate", MeshKit.Box(new Vector3(0.12f, 0.6f, 0.3f)), Look.Lit(WreckSteel), new Vector3(0f, 0f, 0.04f), Vector3.zero);
                    MeshKit.Child(model, "Seam", MeshKit.Box(new Vector3(0.08f, 0.5f, 0.08f)), Look.Glow(WreckSpark, 3f), new Vector3(0f, 0f, -0.14f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.1f, 0.1f, 0.07f), Look.Glow(new Color(0.4f, 0.9f, 1f), 3f), new Vector3(0.2f, 0.1f, -0.22f), Vector3.zero);
                    Hp = 2; Radius = 0.62f; Points = 200; role = EnemyKind.Weaver;
                    done = true;
                    break;
                }
            }
        }
    }
}
