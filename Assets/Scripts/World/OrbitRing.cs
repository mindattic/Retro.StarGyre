using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The orbit, drawn by flying it (RSG-T93). There is no ring on the screen: the ship's engines scorch the circle
    /// they pass over, and the burn cools from white through orange to an ember and is gone in a couple of seconds, so
    /// the ring is only ever suggested by where you have just been. A new ship comes in with one lap of fire that dies
    /// away, which shows the circle once. Tuning's orbitRing puts the old full line (RSG-T76) back.
    /// </summary>
    public sealed class OrbitRing : MonoBehaviour
    {
        const float R = Tunnel.RingRadius;
        const int Segments = 180;
        const float CoolTime = 1.7f;
        const float Width = 0.17f;

        MeshRenderer line;
        readonly Transform[] seg = new Transform[Segments];
        readonly MeshRenderer[] segR = new MeshRenderer[Segments];
        readonly float[] heat = new float[Segments];
        Color accent = new Color(0.3f, 1f, 0.9f);
        float lastAngle;
        bool wasFlying, wasAlive;

        static readonly Color White = new Color(1f, 0.93f, 0.8f), Flame = new Color(1f, 0.5f, 0.12f), Ember = new Color(0.75f, 0.12f, 0.05f);

        public void Init()
        {
            line = MeshKit.Child(transform, "Line", MeshKit.Arc(R - 0.035f, R + 0.035f, 0f, Tunnel.TwoPi, 160, 0.02f), Look.Glow(accent, 1.3f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();
            Mesh box = MeshKit.Box(Vector3.one);
            Material mat = Look.Glow(Flame, 2f);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Tunnel.TwoPi / Segments;
                GameObject go = MeshKit.Child(transform, "Burn", box, mat, Tunnel.Ring(a), new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                seg[i] = go.transform;
                segR[i] = go.GetComponent<MeshRenderer>();
                segR[i].enabled = false;
            }
        }

        public void SetTheme(Theme t)
        {
            accent = t.Accent;
            line.sharedMaterial = Look.Glow(accent, 1.3f);
        }

        public void Tick(float dt, float speedBoost)
        {
            line.enabled = Tuning.D.orbitRing;
            Game g = Game.I;
            PlayerShip p = g != null ? g.Player : null;
            bool alive = g != null && g.State == Game.Mode.Playing && p != null && p.Alive;
            bool flying = alive && !p.Rolling;

            if (alive && !wasAlive) for (int i = 0; i < Segments; i++) heat[i] = Mathf.Max(heat[i], 0.7f);
            if (flying)
            {
                // Scorch every segment passed since the last frame; after a roll, start again where it landed.
                float from = wasFlying ? lastAngle : p.Angle, d = Tunnel.Delta(from, p.Angle);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(d) * Segments / Tunnel.TwoPi * 2f));
                for (int s = 0; s <= steps; s++) Burn(from + d * s / steps);
                lastAngle = p.Angle;
            }
            wasFlying = flying;
            wasAlive = alive;

            float t = Time.time, length = Tunnel.TwoPi * R / Segments * 1.06f;
            for (int i = 0; i < Segments; i++)
            {
                if (heat[i] <= 0f) { if (segR[i].enabled) segR[i].enabled = false; continue; }
                heat[i] = Mathf.Max(0f, heat[i] - dt / CoolTime);
                float h = heat[i];
                segR[i].enabled = h > 0.01f;
                // It narrows as it cools, and licks a little, like something still burning.
                float lick = 0.75f + 0.5f * Mathf.PerlinNoise(i * 0.45f, t * 5f);
                seg[i].localScale = new Vector3(Width * h * h * lick + 0.02f * h, length, 0.02f);
                Color c = h > 0.82f ? Color.Lerp(Flame, White, (h - 0.82f) / 0.18f) : Color.Lerp(Ember, Flame, h / 0.82f);
                Look.Fade(segR[i], c * (0.7f + 1.3f * h), Color.black, 0.999f);
            }
        }

        void Burn(float angle)
        {
            int i = Mathf.RoundToInt(Mathf.Repeat(angle, Tunnel.TwoPi) / Tunnel.TwoPi * Segments) % Segments;
            heat[i] = 1f;
        }
    }
}
