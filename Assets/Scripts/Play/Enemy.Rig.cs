using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The oil-rig field's attackers (RSG-T61): construction machines gone hostile. A Pincer is a crab-like
    /// drone with two pincers (flies like a Weaver), a Claw a heavy grabber with one big hydraulic claw (a
    /// Bruiser), a Crane a flying mini-crane with a boom and a hook it fires from (a Gunner). Safety yellow,
    /// orange and grey steel, with warning lights.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color RigYellow = new Color(1f, 0.78f, 0.1f);
        static readonly Color RigOrange = new Color(1f, 0.45f, 0.08f);
        static readonly Color RigSteel = new Color(0.42f, 0.44f, 0.48f);
        static readonly Color RigStripe = new Color(0.08f, 0.08f, 0.09f);
        static readonly Color RigWarning = new Color(1f, 0.35f, 0.1f);

        partial void BuildRig(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Pincer:
                {
                    color = RigOrange;
                    MeshKit.Child(model, "Shell", MeshKit.Octa(0.5f, 0.32f, 0.3f), Look.Lit(color, 0.4f), Vector3.zero, Vector3.zero);
                    // Two pincers held up and out, each a pair of jaws.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 arm = new Vector3(side * 0.5f, 0.22f, -0.05f);
                        MeshKit.Child(model, "Arm", MeshKit.Box(new Vector3(0.32f, 0.1f, 0.1f)), Look.Lit(RigSteel), arm, new Vector3(0f, 0f, side * 30f));
                        MeshKit.Child(model, "Jaw", MeshKit.Pyramid(3, 0.11f, 0.42f), Look.Lit(RigYellow, 0.3f), arm + new Vector3(side * 0.16f, 0.12f, 0f), new Vector3(0f, 0f, -side * 20f));
                        MeshKit.Child(model, "Jaw", MeshKit.Pyramid(3, 0.09f, 0.32f), Look.Lit(RigYellow, 0.3f), arm + new Vector3(side * 0.24f, 0.02f, 0f), new Vector3(0f, 0f, -side * 70f));
                    }
                    MeshKit.Child(model, "Eye", MeshKit.Octa(0.13f, 0.08f, 0.08f), Look.Glow(RigWarning, 3f), new Vector3(0f, 0.05f, -0.3f), Vector3.zero);
                    Hp = 2; Radius = 0.65f; Points = 150; role = EnemyKind.Weaver;
                    done = true;
                    break;
                }
                case EnemyKind.Claw:
                {
                    color = RigYellow;
                    MeshKit.Child(model, "Body", MeshKit.Box(new Vector3(0.9f, 0.55f, 0.5f)), Look.Lit(color, 0.35f), new Vector3(0f, 0.2f, 0f), Vector3.zero);
                    MeshKit.Child(model, "RigStripe", MeshKit.Box(new Vector3(0.92f, 0.12f, 0.52f)), Look.Lit(RigStripe), new Vector3(0f, 0.2f, 0f), Vector3.zero);
                    // The hydraulic ram and the claw hanging under it: three fingers closing on a point.
                    MeshKit.Child(model, "Ram", MeshKit.Box(new Vector3(0.18f, 0.5f, 0.18f)), Look.Lit(RigSteel), new Vector3(0f, -0.25f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Hub", MeshKit.Prism(6, 0.22f, 0.2f), Look.Lit(RigSteel), new Vector3(0f, -0.52f, 0f), new Vector3(90f, 0f, 0f));
                    for (int f = 0; f < 3; f++)
                    {
                        float a = f * 120f;
                        Vector3 dir = Quaternion.Euler(0f, a, 0f) * new Vector3(0.2f, 0f, 0f);
                        MeshKit.Child(model, "Finger", MeshKit.Pyramid(3, 0.09f, 0.5f), Look.Lit(RigOrange, 0.25f), new Vector3(dir.x, -0.62f, dir.z), new Vector3(180f + (dir.z) * 60f, 0f, dir.x * 90f));
                    }
                    MeshKit.Child(model, "Beacon", MeshKit.Box(new Vector3(0.16f, 0.12f, 0.16f)), Look.Glow(RigWarning, 3.2f), new Vector3(0f, 0.55f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Eye", MeshKit.Box(new Vector3(0.5f, 0.1f, 0.06f)), Look.Glow(Look.Danger, 3f), new Vector3(0f, 0.28f, -0.27f), Vector3.zero);
                    Hp = 4; Radius = 0.8f; Points = 400; role = EnemyKind.Bruiser;
                    done = true;
                    break;
                }
                case EnemyKind.Crane:
                {
                    color = RigYellow;
                    MeshKit.Child(model, "Cab", MeshKit.Box(new Vector3(0.45f, 0.4f, 0.4f)), Look.Lit(color, 0.35f), new Vector3(-0.25f, -0.1f, 0f), Vector3.zero);
                    // A boom angled up and out, banded yellow and black.
                    Vector3 boomMid = new Vector3(0.15f, 0.22f, 0f);
                    MeshKit.Child(model, "Boom", MeshKit.Box(new Vector3(0.95f, 0.14f, 0.14f)), Look.Lit(color, 0.3f), boomMid, new Vector3(0f, 0f, 28f));
                    for (int b = -1; b <= 1; b++)
                        MeshKit.Child(model, "Band", MeshKit.Box(new Vector3(0.1f, 0.16f, 0.16f)), Look.Lit(RigStripe), boomMid + new Vector3(b * 0.27f, b * 0.145f, 0f), new Vector3(0f, 0f, 28f));
                    Vector3 tip = new Vector3(0.57f, 0.44f, 0f);
                    MeshKit.Child(model, "Cable", MeshKit.Box(new Vector3(0.03f, 0.5f, 0.03f)), Look.Lit(RigSteel), tip + new Vector3(0f, -0.25f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Hook", MeshKit.Pyramid(4, 0.1f, 0.18f), Look.Lit(RigSteel), tip + new Vector3(0f, -0.52f, 0f), new Vector3(180f, 0f, 0f));
                    // It fires from the hook: the glow marks the muzzle, as on a Gunner.
                    MeshKit.Child(model, "Muzzle", MeshKit.Box(new Vector3(0.14f, 0.1f, 0.14f)), Look.Glow(Look.EnemyShot, 3f), tip + new Vector3(0f, -0.66f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Rotor", MeshKit.Box(new Vector3(0.9f, 0.03f, 0.1f)), Look.Lit(RigSteel), new Vector3(-0.25f, 0.16f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Light", MeshKit.Box(new Vector3(0.08f, 0.08f, 0.08f)), Look.Glow(RigWarning, 3.2f), tip + new Vector3(0.04f, 0.06f, 0f), Vector3.zero);
                    Hp = 2; Radius = 0.62f; Points = 200; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
            }
        }
    }
}
