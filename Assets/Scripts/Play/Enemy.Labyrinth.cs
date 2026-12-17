using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Iron Citadel's defenders (RSG-T74). A Guard is an armoured security drone: a gunmetal hull with a
    /// visor slit and two shoulder cannons. It flies and fires like a Gunner. A Mine is a floating proximity mine:
    /// a spiked sphere with a blinking red light. It drifts in like a Drone and has to be shot before it reaches
    /// you. Both are gunmetal, with white trim and red lights.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color CitGunmetal = new Color(0.3f, 0.32f, 0.36f);
        static readonly Color CitDark = new Color(0.14f, 0.15f, 0.17f);
        static readonly Color CitTrim = new Color(0.85f, 0.9f, 1f);
        static readonly Color CitRed = new Color(1f, 0.12f, 0.1f);

        partial void BuildLabyrinth(ref bool done)
        {
            switch (Kind)
            {
                case EnemyKind.Guard:
                {
                    color = CitGunmetal;
                    MeshKit.Child(model, "Hull", MeshKit.Box(new Vector3(0.8f, 0.5f, 0.6f)), Look.Lit(color, 0.05f), Vector3.zero, Vector3.zero);
                    MeshKit.Child(model, "Brow", MeshKit.Box(new Vector3(0.86f, 0.14f, 0.66f)), Look.Lit(CitDark), new Vector3(0f, 0.2f, 0f), Vector3.zero);
                    MeshKit.Child(model, "Visor", MeshKit.Box(new Vector3(0.6f, 0.08f, 0.05f)), Look.Glow(CitRed, 3.2f), new Vector3(0f, 0.06f, -0.31f), Vector3.zero);
                    MeshKit.Child(model, "Trim", MeshKit.Box(new Vector3(0.82f, 0.04f, 0.62f)), Look.Glow(CitTrim, 1.4f), new Vector3(0f, -0.16f, 0f), Vector3.zero);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MeshKit.Child(model, "Shoulder", MeshKit.Box(new Vector3(0.24f, 0.3f, 0.4f)), Look.Lit(CitDark), new Vector3(side * 0.52f, 0.1f, 0f), Vector3.zero);
                        MeshKit.Child(model, "Cannon", MeshKit.Prism(6, 0.07f, 0.55f), Look.Lit(CitGunmetal), new Vector3(side * 0.52f, 0.1f, -0.38f), Vector3.zero);
                        MeshKit.Child(model, "Muzzle", MeshKit.Octa(0.06f, 0.06f, 0.06f), Look.Glow(CitRed, 2.6f), new Vector3(side * 0.52f, 0.1f, -0.66f), Vector3.zero);
                    }
                    Hp = 3; Radius = 0.7f; Points = 250; role = EnemyKind.Gunner;
                    done = true;
                    break;
                }
                case EnemyKind.Mine:
                {
                    color = CitDark;
                    MeshKit.Child(model, "Shell", MeshKit.Ico(0.34f, 1), Look.Lit(CitGunmetal, 0.05f), Vector3.zero, Vector3.zero);
                    // Spikes along the six axes and the eight diagonals.
                    Vector3[] dirs =
                    {
                        Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back,
                        new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(1, -1, 1), new Vector3(-1, -1, 1),
                        new Vector3(1, 1, -1), new Vector3(-1, 1, -1), new Vector3(1, -1, -1), new Vector3(-1, -1, -1),
                    };
                    foreach (Vector3 d in dirs)
                    {
                        Vector3 n = d.normalized;
                        GameObject spike = MeshKit.Child(model, "Spike", MeshKit.Pyramid(4, 0.07f, 0.26f), Look.Lit(CitDark), n * 0.34f, Vector3.zero);
                        spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, n);
                    }
                    MeshKit.Child(model, "Light", MeshKit.Octa(0.12f, 0.12f, 0.12f), Look.Glow(CitRed, 3.5f), new Vector3(0f, 0f, -0.33f), Vector3.zero);
                    MeshKit.Child(model, "Band", MeshKit.Box(new Vector3(0.72f, 0.05f, 0.05f)), Look.Glow(CitTrim, 1.2f), Vector3.zero, Vector3.zero);
                    Hp = 2; Radius = 0.55f; Points = 120; role = EnemyKind.Drone;
                    done = true;
                    break;
                }
            }
        }
    }
}
