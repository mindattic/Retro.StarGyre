using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A security laser gate in the research facility (RSG-T73): a few emitter pylons round the ring, each throwing a
    /// radial laser across the orbit. The lasers blink on and off in a steady rhythm - dim and thin while off, so you
    /// can always see where they will be - and the whole gate may turn slowly. It kills a ship whose angle is under
    /// a lit laser as the gate passes Z = 0; an unlit one is safe. Shots go straight through. It arrives out of the
    /// dark like every hazard.
    /// </summary>
    public sealed class LaserGate : Hazard
    {
        const float Inner = 0.3f, Outer = 1.35f;   // in units of the cone's radius, like ArcWall's slab
        static readonly Color BeamColor = new Color(1f, 0.15f, 0.2f);
        static readonly Color PylonColor = new Color(0.5f, 0.55f, 0.62f);
        static readonly Color LampColor = new Color(1f, 0.5f, 0.1f);

        float z, speed, spin, turn, period, duty, phase, halfWidth;
        float[] angles;
        Transform pivot;
        Transform[] beams;
        MeshRenderer[] beamR, pylonR, lampR;
        float shownFade = -1f;

        /// <summary>
        /// count: lasers (1-6), spread evenly from start (radians); speed: how fast it comes; turn: how fast the gate
        /// turns (radians/s); period: seconds per on/off cycle; duty: fraction of it the lasers are lit;
        /// halfWidthDeg: how far either side of a laser kills.
        /// </summary>
        public static LaserGate Create(Transform parent, float start, int count, float speed, float turn = 0f, float period = 1.6f, float duty = 0.5f, float halfWidthDeg = 9f)
        {
            var go = new GameObject("Laser Gate");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<LaserGate>();
            count = Mathf.Clamp(count, 1, 6);
            g.spin = start;
            g.speed = speed;
            g.turn = turn;
            g.period = Mathf.Max(0.4f, period);
            g.duty = Mathf.Clamp(duty, 0.15f, 0.85f);
            g.phase = Random.value * g.period;
            g.halfWidth = halfWidthDeg * Mathf.Deg2Rad;
            g.z = SpawnZ;
            g.angles = new float[count];
            for (int i = 0; i < count; i++) g.angles[i] = i * Tunnel.TwoPi / count;
            g.pivot = new GameObject("Pivot").transform;
            g.pivot.SetParent(go.transform, false);
            g.Build();
            go.transform.position = new Vector3(0f, 0f, g.z);
            g.Apply(0f);
            return g;
        }

        void Build()
        {
            int n = angles.Length;
            beams = new Transform[n];
            beamR = new MeshRenderer[n];
            pylonR = new MeshRenderer[n];
            lampR = new MeshRenderer[n];
            float mid = (Inner + Outer) * 0.5f, len = Outer - Inner;
            for (int i = 0; i < n; i++)
            {
                float a = angles[i];
                Quaternion along = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);   // local Y points outward
                GameObject pylon = MeshKit.Make("Pylon", MeshKit.Box(new Vector3(0.16f, 0.22f, 0.3f)), Look.Lit(PylonColor), pivot);
                pylon.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Outer + 0.08f);
                pylon.transform.localRotation = along;
                pylonR[i] = pylon.GetComponent<MeshRenderer>();
                GameObject lamp = MeshKit.Make("Lamp", MeshKit.Box(new Vector3(0.08f, 0.06f, 0.08f)), Look.Glow(LampColor, 3f), pivot);
                lamp.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Outer - 0.04f) + new Vector3(0f, 0f, -0.16f);
                lampR[i] = lamp.GetComponent<MeshRenderer>();
                GameObject beam = MeshKit.Make("Laser", MeshKit.Box(Vector3.one), Look.Glow(BeamColor, 3.5f), pivot);
                beam.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * mid;
                beam.transform.localRotation = along;
                beam.transform.localScale = new Vector3(0.05f, len, 0.05f);
                beams[i] = beam.transform;
                beamR[i] = beam.GetComponent<MeshRenderer>();
            }
        }

        /// <summary>Lit now? Each cycle starts lit, then rests.</summary>
        public bool Lit => Mathf.Repeat(Time.time + phase, period) < period * duty;

        /// <summary>Is a lit laser over this angle right now?</summary>
        public bool Covers(float angle)
        {
            return Lit && CoversAny(angle);
        }

        bool CoversAny(float angle)
        {
            for (int i = 0; i < angles.Length; i++)
                if (Mathf.Abs(Tunnel.Delta(Tunnel.Wrap(angles[i] + spin), angle)) < halfWidth) return true;
            return false;
        }

        void Apply(float dt)
        {
            float f = FadeAt(z);
            bool lit = Lit;
            // About to light: the lamps flicker as a warning in the last fifth of the rest.
            float t = Mathf.Repeat(Time.time + phase, period);
            bool warn = !lit && t > period - period * (1f - duty) * 0.35f;
            for (int i = 0; i < beams.Length; i++)
            {
                float w = lit ? 0.16f : 0.035f;
                Vector3 s = beams[i].localScale;
                beams[i].localScale = new Vector3(w, s.y, w);
                float glow = lit ? 1f : 0.22f;
                Look.Fade(beamR[i], BeamColor * 3.5f, Color.black, Mathf.Min(0.999f, f * glow));
                float lamp = warn ? (Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1f : 0.15f) : (lit ? 1f : 0.3f);
                Look.Fade(lampR[i], LampColor * 3f, Color.black, Mathf.Min(0.999f, f * lamp));
            }
            if (Mathf.Abs(f - shownFade) > 0.01f || (f >= 1f && shownFade < 1f))
            {
                shownFade = f;
                for (int i = 0; i < pylonR.Length; i++) Look.Fade(pylonR[i], PylonColor, Color.black, f);
            }
        }

        public override void Tick(float dt, Game game)
        {
            z -= speed * dt;
            spin = Tunnel.Wrap(spin + turn * dt);
            float scale = Mathf.Max(0.05f, Tunnel.ConeRadius(Mathf.Max(0f, z)));
            transform.position = new Vector3(0f, 0f, z);
            transform.localScale = new Vector3(scale, scale, scale);
            pivot.localRotation = Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg);
            Apply(dt);

            if (Cross(game, z, 0.7f) == Pass.Cleared)
            {
                AudioHub.I.Play(Sfx.WallPass, 0.6f, 1.2f);
                game.AddScore(200, game.Player.Position);
            }
            if (z < -12f) Remove();
        }

        protected override float SolidInner => Inner;
        protected override float SolidOuter => Outer;
        protected override bool Solid(float angle) => Covers(angle);
        public override bool Threatens(float angle, float within)
            => z > -1.5f && z < speed * within && CoversAny(angle - turn * Mathf.Max(0f, z) / speed);   // lit or not: it may light

        // Light passes through light: shots fly on.
        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game) => false;
    }
}
