using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The orbit ring (RSG-T76): the one circle that is always there, in every sector. A thin bright line on the
    /// player's orbit, a slow crown of ticks turning round it, a bright arc under the ship and a bracket on the far
    /// side where a barrel roll lands: dim while the roll recharges, pulsing when it is ready, flaring when it fires.
    /// A ghost of the ship sits in the bracket (RSG-T82), facing the way the ship will land.
    /// It never scrolls or repeats into the distance: one circle, not a tunnel of rings.
    /// </summary>
    public sealed class OrbitRing : MonoBehaviour
    {
        const float R = Tunnel.RingRadius;
        const int TickCount = 36;

        MeshRenderer core;
        Transform crown;
        MeshRenderer[] ticks;
        Transform under;
        MeshRenderer[] underR;
        Transform target;
        MeshRenderer[] targetR;
        Transform ghost;
        MeshRenderer ghostR;
        Color accent = new Color(0.3f, 1f, 0.9f);
        float spin, flare, wasReady = 1f;
        bool wasRolling;

        public void Init()
        {
            core = MeshKit.Child(transform, "Core", MeshKit.Arc(R - 0.035f, R + 0.035f, 0f, Tunnel.TwoPi, 160, 0.02f), Look.Glow(accent, 1.3f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>();

            crown = new GameObject("Crown").transform;
            crown.SetParent(transform, false);
            ticks = new MeshRenderer[TickCount];
            Mesh tick = MeshKit.Arc(R + 0.2f, R + 0.36f, -0.012f, 0.024f, 1, 0.02f);
            Mesh longTick = MeshKit.Arc(R + 0.2f, R + 0.52f, -0.014f, 0.028f, 1, 0.02f);
            for (int i = 0; i < TickCount; i++)
                ticks[i] = MeshKit.Child(crown, "Tick", i % 6 == 0 ? longTick : tick, Look.Glow(accent, 1f), Vector3.zero, new Vector3(0f, 0f, i * 360f / TickCount)).GetComponent<MeshRenderer>();

            under = new GameObject("Under Ship").transform;
            under.SetParent(transform, false);
            underR = new[]
            {
                MeshKit.Child(under, "Glow", MeshKit.Arc(R - 0.09f, R + 0.09f, -0.2f, 0.4f, 14, 0.03f), Look.Glow(accent, 2.6f), new Vector3(0f, 0f, -0.01f), Vector3.zero).GetComponent<MeshRenderer>(),
                MeshKit.Child(under, "Hot", MeshKit.Arc(R - 0.05f, R + 0.05f, -0.07f, 0.14f, 6, 0.03f), Look.Glow(Color.white, 3.2f), new Vector3(0f, 0f, -0.02f), Vector3.zero).GetComponent<MeshRenderer>(),
            };

            // The landing bracket: an arc outside and one inside the orbit, with a short bar at each end.
            target = new GameObject("Roll Target").transform;
            target.SetParent(transform, false);
            targetR = new[]
            {
                MeshKit.Child(target, "Outer", MeshKit.Arc(R + 0.34f, R + 0.46f, -0.13f, 0.26f, 8, 0.03f), Look.Glow(accent, 2.4f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(),
                MeshKit.Child(target, "Inner", MeshKit.Arc(R - 0.46f, R - 0.34f, -0.13f, 0.26f, 8, 0.03f), Look.Glow(accent, 2.4f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(),
                MeshKit.Child(target, "End A", MeshKit.Arc(R - 0.46f, R + 0.46f, 0.12f, 0.018f, 1, 0.03f), Look.Glow(accent, 2.4f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(),
                MeshKit.Child(target, "End B", MeshKit.Arc(R - 0.46f, R + 0.46f, -0.138f, 0.018f, 1, 0.03f), Look.Glow(accent, 2.4f), Vector3.zero, Vector3.zero).GetComponent<MeshRenderer>(),
            };

            // The ghost ship at the landing spot, posed like PlayerShip's model: nose tipped 35 degrees into the tunnel.
            ghost = new GameObject("Roll Ghost").transform;
            ghost.SetParent(transform, false);
            ghostR = MeshKit.Child(ghost, "Hull", MeshKit.Ship(), Look.Glow(accent, 1.6f), Vector3.zero, new Vector3(35f, 0f, 0f), 0.9f).GetComponent<MeshRenderer>();
        }

        public void SetTheme(Theme t)
        {
            accent = t.Accent;
            core.sharedMaterial = Look.Glow(accent, 1.3f);
            foreach (MeshRenderer r in ticks) r.sharedMaterial = Look.Glow(accent, 1f);
            underR[0].sharedMaterial = Look.Glow(accent, 2.6f);
            foreach (MeshRenderer r in targetR) r.sharedMaterial = Look.Glow(accent, 2.4f);
            ghostR.sharedMaterial = Look.Glow(accent, 1.6f);
        }

        public void Tick(float dt, float speedBoost)
        {
            Game g = Game.I;
            PlayerShip p = g != null ? g.Player : null;
            bool playing = g != null && g.State == Game.Mode.Playing && p != null && p.Alive;

            // The crown turns slowly and quickens with the warp (a boost during warps and the bonus run).
            spin += dt * (0.12f + Mathf.Max(0f, speedBoost - 1f) * 0.35f);
            crown.localRotation = Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg);
            float t = Time.time;
            for (int i = 0; i < TickCount; i++)
            {
                // A soft wave of brightness runs round the crown.
                float w = 0.35f + 0.3f * Mathf.Sin(t * 2.2f - i * Tunnel.TwoPi / TickCount * 3f);
                Look.Fade(ticks[i], accent * 1f, Color.black, w);
            }

            under.gameObject.SetActive(playing);
            target.gameObject.SetActive(playing);
            ghost.gameObject.SetActive(playing && !p.Rolling);
            if (!playing) { wasRolling = false; return; }

            float a = p.Angle * Mathf.Rad2Deg;
            under.localRotation = Quaternion.Euler(0f, 0f, a);
            target.localRotation = Quaternion.Euler(0f, 0f, a + 180f);

            // The bracket: dim and narrow while the roll recharges, a heartbeat once it is ready, a flare as it fires.
            float ready = p.Rolling ? 0f : p.RollReady01;
            if (p.Rolling && !wasRolling) flare = 1f;
            if (ready >= 1f && wasReady < 1f) flare = Mathf.Max(flare, 0.7f);
            wasRolling = p.Rolling;
            wasReady = ready;
            flare = Mathf.Max(0f, flare - dt * 2.5f);
            float beat = ready >= 1f ? 0.75f + 0.25f * Mathf.Sin(t * 6f) : 0.12f + 0.25f * ready;
            float lum = Mathf.Clamp01(beat + flare);
            float s = 1f + flare * 0.25f;
            target.localScale = new Vector3(s, s, 1f);
            Color c = Color.Lerp(accent, Color.white, flare * 0.7f);
            foreach (MeshRenderer r in targetR) Look.Fade(r, c * 2.4f, Color.black, lum * 0.999f);

            // The ghost flickers like a hologram once the roll is ready and stays faint while it recharges.
            float landAngle = p.Angle + Mathf.PI;
            ghost.position = Tunnel.Ring(landAngle);
            ghost.rotation = Tunnel.FaceCentre(landAngle);
            float flicker = Mathf.Repeat(t * 9f, 1f) > 0.15f ? 1f : 0.55f;
            float ghostLum = ready >= 1f ? (0.4f + 0.15f * Mathf.Sin(t * 6f)) * flicker : 0.06f + 0.14f * ready;
            Look.Fade(ghostR, accent * 1.6f, Color.black, ghostLum);
        }
    }
}
