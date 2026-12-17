using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The research facility's security (RSG-T73). A Sentry is a hovering security drone: a white shell round a
    /// single red lens, with stubby stabiliser fins, firing from the lens (flies like a Gunner). A Mech is a
    /// heavy bipedal walker in hazard orange with a cockpit visor and two arm guns (a Bruiser). Clean lab white,
    /// steel and hazard orange, with red lenses.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color LabWhite = new Color(0.88f, 0.9f, 0.94f);
        static readonly Color LabSteel = new Color(0.4f, 0.44f, 0.5f);
        static readonly Color LabOrange = new Color(1f, 0.5f, 0.1f);
        static readonly Color LabLens = new Color(1f, 0.15f, 0.12f);
        static readonly Color LabVisor = new Color(0.35f, 0.85f, 1f);

        partial void BuildFacility(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Sentry:
                {
                    color = LabWhite;
                    MeshKit.Child(model, "Shell", MeshKit.Ico(0.42f, 1), Look.Lit(color, 0.08f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Band", MeshKit.Prism(10, 0.46f, 0.12f), Look.Lit(LabSteel), Vector3.zero, new Vector3(90f, 0f, 0f));
                    // The single red lens it watches - and fires - through, facing the player.
                    MeshKit.Child(model, "Housing", MeshKit.Prism(8, 0.2f, 0.12f), Look.Lit(LabSteel), new Vector3(0f, 0f, -0.38f), Vector3.zero);
                    MeshKit.Child(model, "Lens", MeshKit.Prism(8, 0.13f, 0.06f), Look.Glow(LabLens, 3.4f), new Vector3(0f, 0f, -0.46f), Vector3.zero);
                    for (int f = 0; f < 3; f++)
                    {
                        float a = f * 120f + 90f;
                        Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.right;
                        MeshKit.Child(model, "Fin", MeshKit.Box(new Vector3(0.3f, 0.05f, 0.3f)), Look.Lit(LabOrange, 0.2f), dir * 0.46f, new Vector3(0f, 0f, a));
                    }
                    MeshKit.Child(model, "Antenna", MeshKit.Box(new Vector3(0.03f, 0.3f, 0.03f)), Look.Lit(LabSteel), new Vector3(0.12f, 0.5f, 0f), new Vector3(0f, 0f, -12f));
                    MeshKit.Child(model, "Tip", MeshKit.Box(new Vector3(0.06f, 0.06f, 0.06f)), Look.Glow(LabLens, 3f), new Vector3(0.16f, 0.66f, 0f), Vector3.zero);
                    Hp = 2; Radius = 0.58f; Points = 200; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
                case EnemyKind.Mech:
                {
                    color = LabOrange;
                    // Torso and cockpit.
                    MeshKit.Child(model, "Torso", MeshKit.Box(new Vector3(0.8f, 0.55f, 0.6f)), Look.Lit(color, 0.18f), new Vector3(0f, 0.25f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Visor", MeshKit.Box(new Vector3(0.5f, 0.14f, 0.05f)), Look.Glow(LabVisor, 2.6f), new Vector3(0f, 0.34f, -0.31f), Vector3.zero);
                    MeshKit.Child(model, "Stripe", MeshKit.Box(new Vector3(0.82f, 0.08f, 0.62f)), Look.Lit(new Color(0.08f, 0.08f, 0.09f)), new Vector3(0f, 0.08f, 0f), Vector3.zero);
                    // Two legs with reverse knees and broad feet.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MeshKit.Child(model, "Thigh", MeshKit.Box(new Vector3(0.16f, 0.42f, 0.18f)), Look.Lit(LabSteel), new Vector3(side * 0.28f, -0.18f, 0.06f), new Vector3(-25f, 0f, 0f));
                        MeshKit.Child(model, "Shin", MeshKit.Box(new Vector3(0.14f, 0.42f, 0.16f)), Look.Lit(LabSteel), new Vector3(side * 0.28f, -0.52f, 0.02f), new Vector3(25f, 0f, 0f));
                        MeshKit.Child(model, "Foot", MeshKit.Box(new Vector3(0.26f, 0.08f, 0.36f)), Look.Lit(color, 0.1f), new Vector3(side * 0.28f, -0.74f, -0.06f), Vector3.zero);
                        // Arm guns either side of the torso, muzzles glowing.
                        MeshKit.Child(model, "Gun", MeshKit.Box(new Vector3(0.16f, 0.16f, 0.55f)), Look.Lit(LabSteel), new Vector3(side * 0.52f, 0.2f, -0.12f), Vector3.zero);
                        MeshKit.Child(model, "Muzzle", MeshKit.Box(new Vector3(0.1f, 0.1f, 0.06f)), Look.Glow(Look.EnemyShot, 3f), new Vector3(side * 0.52f, 0.2f, -0.42f), Vector3.zero);
                    }
                    MeshKit.Child(model, "Beacon", MeshKit.Box(new Vector3(0.12f, 0.1f, 0.12f)), Look.Glow(LabLens, 3.2f), new Vector3(0f, 0.58f, 0.1f), Vector3.zero);
                    Hp = 4; Radius = 0.82f; Points = 400; role = EnemyKind.Bruiser;
                    done = true;
                    break;
                }
            }
        }
    }
}
