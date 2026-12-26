using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Shows what would kill you (RSG-T302): the part of anything solid that is level with the ship, a ship's length either way, and
    /// near enough to the ring to be flown into, glows red hot; the shader finds it from the depth picture. The ship itself is drawn
    /// after it (<see cref="Front"/>), so it is never marked.
    /// </summary>
    public sealed class DangerSlice : MonoBehaviour
    {
        /// <summary>The ship's own materials draw here: after the veil, the landmarks and this, and out of the depth picture.</summary>
        public const int ShipQueue = 2960;
        const int Queue = 2955;
        static readonly int Span = Shader.PropertyToID("_Span"), Ring = Shader.PropertyToID("_Ring");

        static readonly System.Collections.Generic.Dictionary<Material, Material> front = new System.Collections.Generic.Dictionary<Material, Material>();

        /// <summary>The same material for a part of the ship.</summary>
        public static Material Front(Material m)
        {
            if (front.TryGetValue(m, out Material f) && f != null) return f;
            return front[m] = new Material(m) { name = m.name + " ship", renderQueue = ShipQueue };
        }

        Material mat;
        MeshRenderer screen;
        readonly Vector3[] hull = new Vector3[6];
        float strength, rolling;

        void Awake()
        {
            Shader s = Resources.Load<Shader>("Shaders/DangerSlice");
            if (s == null || !s.isSupported) { Debug.LogWarning("[StarGyre] nothing marks what is level with the ship on this device"); enabled = false; return; }
            mat = new Material(s) { name = "danger slice", renderQueue = Queue };
            var mesh = new Mesh
            {
                name = "screen",
                vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(Vector3.zero, Vector3.one * 2000f),
            };
            screen = MeshKit.Make("Danger Slice", mesh, mat, transform).GetComponent<MeshRenderer>();
            screen.enabled = false;
        }

        void LateUpdate()
        {
            Game g = Game.I;
            PlayerShip p = g != null ? g.Player : null;
            bool on = p != null && g.State == Game.Mode.Playing && !g.InBonus && p.Alive && !Rendezvous.I.Near;
            strength = Mathf.MoveTowards(strength, on ? 1f : 0f, Time.deltaTime * 5f);
            if (screen.enabled != strength > 0f) screen.enabled = strength > 0f;
            if (strength <= 0f || !on) { if (strength > 0f) { Vector4 v = mat.GetVector(Span); v.w = strength; mat.SetVector(Span, v); } return; }
            p.Fighter.Outline(hull);
            float from = 1e6f, to = -1e6f;
            foreach (Vector3 h in hull) { from = Mathf.Min(from, h.z); to = Mathf.Max(to, h.z); }
            float length = Vector3.Distance(hull[0], hull[1]);
            mat.SetVector(Span, new Vector4(from, to, length, strength));
            // A roll goes straight through the middle: then what stands there counts as much as what stands on the ring.
            rolling = Mathf.MoveTowards(rolling, p.Rolling ? 1f : 0f, Time.deltaTime * 6f);
            mat.SetVector(Ring, new Vector4(Tunnel.RingRadius, 2.2f, 2.4f, Mathf.Lerp(0.35f, 1f, rolling)));
        }
    }
}
