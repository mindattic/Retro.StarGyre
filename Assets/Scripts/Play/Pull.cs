using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A drag round the ring (RSG-T91): the black hole's pull, or a storm wind. It swells, holds, and lets go, turning
    /// the ship steadily one way; chevrons race round the ring the way it pulls. It never kills by itself - it is what
    /// it drags you into that does.
    /// </summary>
    public sealed class Pull : Hazard
    {
        const int Marks = 18;
        float rate, seconds, t, run;
        readonly Transform[] marks = new Transform[Marks];
        readonly MeshRenderer[] markR = new MeshRenderer[Marks];
        Color color;

        /// <summary>rate: radians a second at full strength, either way (the ship turns at 4.6).</summary>
        public static Pull Create(Transform parent, float rate, float seconds, Color color)
        {
            var go = new GameObject("Pull");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Pull>();
            p.rate = rate;
            p.seconds = seconds;
            p.color = color;
            for (int i = 0; i < Marks; i++)
            {
                p.marks[i] = MeshKit.Make("Chevron", MeshKit.Prism(3, 0.3f, 0.06f), Look.Glow(color, 1.8f), go.transform).transform;
                p.markR[i] = p.marks[i].GetComponent<MeshRenderer>();
            }
            p.Lay(0f);
            AudioHub.I.Play(Sfx.WallPass, 0.6f, 0.5f);
            return p;
        }

        void Lay(float strength)
        {
            for (int i = 0; i < Marks; i++)
            {
                float a = run + i * Tunnel.TwoPi / Marks;
                marks[i].localPosition = Tunnel.Ring(a) * 1.13f;
                marks[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + (rate > 0f ? 90f : -90f));
                Look.Fade(markR[i], color * 1.8f, Color.black, strength * (0.35f + 0.6f * Mathf.Repeat(i / 6f - t * 1.5f * Mathf.Sign(rate), 1f)));
            }
        }

        public override void Tick(float dt, Game game)
        {
            t += dt;
            float strength = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((seconds - t) / 0.8f);
            run += rate * strength * dt * 1.3f;
            Lay(strength);
            game.Player.Drift(rate * strength, dt);
            if (t >= seconds) Remove();
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game) => false;
    }
}
