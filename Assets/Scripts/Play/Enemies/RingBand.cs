using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A stretch of the ring marked in running stripes (Signals.Marking), where an enemy's attack is about to pass (RSG-T251). It hurts
    /// nothing itself. It can be moved, stretched and shrunk every frame, and goes with its owner.
    /// </summary>
    public sealed class RingBand : Hazard
    {
        const int Steps = 24;

        Enemy owner;
        Mesh mesh;
        MeshRenderer drawn;
        readonly Vector3[] v = new Vector3[(Steps + 1) * 2];
        float from, to, soon;

        public static RingBand Of(Game g, Enemy owner)
        {
            var m = new GameObject("Ring band").AddComponent<RingBand>();
            m.transform.SetParent(g.HazardRoot, false);
            m.owner = owner;
            m.mesh = new Mesh { name = "ring-band" };
            m.mesh.MarkDynamic();
            var t = new int[Steps * 12];
            for (int i = 0; i < Steps; i++)
            {
                int a = i * 2, n = i * 12;
                // Both sides: which way round it is laid is up to the attack.
                int[] quad = { a, a + 1, a + 2, a + 1, a + 3, a + 2, a, a + 2, a + 1, a + 1, a + 2, a + 3 };
                quad.CopyTo(t, n);
            }
            m.mesh.vertices = m.v;
            m.mesh.triangles = t;
            m.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * Tunnel.RingRadius * 2.4f);
            m.drawn = MeshKit.Child(m.transform, "Mark", m.mesh, Signals.Marking, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            m.Off();
            g.AddHazard(m);
            return m;
        }

        /// <summary>From one angle to another, and how soon, 0 to 1: it widens as it comes and blinks near the end.</summary>
        public void Show(float a, float b, float k)
        {
            from = Mathf.Min(a, b); to = Mathf.Max(a, b); soon = Mathf.Max(0.05f, k);
            float half = Mathf.Lerp(0.12f, 0.42f, soon) / Tunnel.RingRadius;
            for (int i = 0; i <= Steps; i++)
            {
                Vector3 at = Tunnel.Ring(Mathf.Lerp(from, to, i / (float)Steps));
                v[i * 2] = at * (1f - half);
                v[i * 2 + 1] = at * (1f + half);
            }
            mesh.vertices = v;
        }

        public void Off() { soon = 0f; drawn.enabled = false; }

        public override void Tick(float dt, Game game)
        {
            if (owner == null || owner.Dead || owner.State == Enemy.Phase.Leave) { Remove(); return; }
            drawn.enabled = soon > 0f && (soon < 0.65f || soon >= 1f || Mathf.Repeat(Time.time * 9f, 1f) > 0.3f);
        }

        void OnDestroy() => Destroy(mesh);

        public override bool Thrown => true;
        public override bool Threatens(float angle, float within)
            => soon > 0f && Mathf.Abs(Tunnel.Delta((from + to) * 0.5f, angle)) < (to - from) * 0.5f + 1.27f / Tunnel.RingRadius;
        public override bool ShotHits(float angle, float prevZ, float z, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
