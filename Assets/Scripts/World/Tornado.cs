using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A tornado (RSG-T326): a funnel of turning dust from the ground, 21 below its middle, to the cloud 22 above. Drawn whole by
    /// Shaders/Tornado; the shape here is the one drawn there, for whatever has to know if the ship is in it.
    /// </summary>
    public sealed class Tornado : MonoBehaviour
    {
        static readonly int Clock = Shader.PropertyToID("_Clock"), Shown = Shader.PropertyToID("_Shown"), Danger = Shader.PropertyToID("_Danger"), Sand = Shader.PropertyToID("_Sand"), Deep = Shader.PropertyToID("_Deep");
        Material m;
        MeshRenderer body;
        float clock;

        public static Tornado Create(Transform on, Color sand, Color deep, float from = 0f)
        {
            var go = new GameObject("Tornado");
            go.transform.SetParent(on, false);
            var t = go.AddComponent<Tornado>();
            t.clock = from;
            t.m = new Material(Resources.Load<Shader>("Shaders/Tornado")) { name = "tornado" };
            t.m.SetColor(Sand, sand);
            t.m.SetColor(Deep, deep);
            t.body = MeshKit.Child(go.transform, "Air", MeshKit.Box(Vector3.one), t.m, Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            t.body.transform.localScale = new Vector3(18f, 44f, 18f);
            t.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        /// <summary>How far from its middle the funnel reaches at this height.</summary>
        public static float Wide(float y) { float k = Mathf.Clamp01((y - 10f) / 12f); return Mathf.Lerp(0.75f, 2.1f, Mathf.Clamp01((y + 14f) / 26f)) + 5f * k * k; }

        /// <summary>How far aside its middle is at this height, now or in a while.</summary>
        public float Sway(float y, float later = 0f) => Mathf.Sin(y * 0.17f + (clock + later) * 1.1f) * 0.55f * Mathf.Clamp01((22f - y) / 12f);

        /// <summary>shown 0 to 1, as it gathers out of the haze; z is how far ahead of the ship it stands.</summary>
        public void Tick(float dt, float shown, float z)
        {
            clock += dt;
            m.SetFloat(Clock, clock);
            m.SetFloat(Shown, shown);
            m.SetFloat(Danger, Mathf.Clamp01(1.5f - Mathf.Abs(z) / 3f));
            body.enabled = shown > 0.01f;
        }

        void OnDestroy() => Destroy(m);
    }
}
