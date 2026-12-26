using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The barrel roll's charge, told by the ship itself (RSG-T304). While it recharges, light runs round the hull like a clock's hand;
    /// when it is full a pilot light catches between the engines, and a blue glow plays over the hull and wisps away behind it until
    /// the roll is used. Asked for too soon, the hull flushes red.
    /// </summary>
    public sealed class RollGlow : MonoBehaviour
    {
        static readonly Color Pale = new Color(0.62f, 0.88f, 1f), Blue = new Color(0.16f, 0.46f, 1f), Deep = new Color(0.12f, 0.1f, 0.8f);
        static readonly int Fill = Shader.PropertyToID("_Fill"), Lit = Shader.PropertyToID("_Lit"), Flash = Shader.PropertyToID("_Flash"), Denied = Shader.PropertyToID("_Denied"), Middle = Shader.PropertyToID("_Middle");

        ShipModel ship;
        Material hull;
        Transform shell, pilot, heart;
        ParticleSystem wisps;
        readonly Vector3[] at = new Vector3[6];
        float lit, due;

        public static RollGlow Create(Transform model, ShipModel ship, Transform parent)
        {
            var go = new GameObject("Roll Glow");
            go.transform.SetParent(model, false);
            var r = go.AddComponent<RollGlow>();
            r.ship = ship;
            r.Build(parent);
            return r;
        }

        void Build(Transform parent)
        {
            shell = transform;
            Shader s = Resources.Load<Shader>("Shaders/ShipCharge");
            if (s != null && s.isSupported)
            {
                hull = new Material(s) { name = "ship charge", renderQueue = 3000 };
                foreach (Transform part in ship.transform)
                {
                    var f = part.GetComponent<MeshFilter>();
                    if (f == null || part.name == "Nozzle" || part.name == "Wing Light" || part.name == "Belly Vents") continue;
                    MeshKit.Make(part.name + " Charge", f.sharedMesh, hull, shell);
                }
            }
            pilot = MeshKit.Make("Pilot Light", Look.HaloCard, Look.Halo(Blue, 1.7f), parent).transform;
            heart = MeshKit.Child(pilot, "Heart", Look.HaloCard, Look.Halo(Pale, 2.4f), new Vector3(0f, 0f, -0.05f), Vector3.zero, 0.36f).transform;

            var go = new GameObject("Wisps");
            go.transform.SetParent(parent.parent, false);
            wisps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = wisps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;
            ParticleSystem.EmissionModule e = wisps.emission;
            e.enabled = false;
            ParticleSystem.ShapeModule shape = wisps.shape;
            shape.enabled = false;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Pale, 0f), new GradientColorKey(Blue, 0.3f), new GradientColorKey(Deep, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.2f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule col = wisps.colorOverLifetime;
            col.enabled = true;
            col.color = g;
            ParticleSystem.SizeOverLifetimeModule size = wisps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1f));
            // They curl as they go, like smoke off a flame that gives none.
            ParticleSystem.NoiseModule curl = wisps.noise;
            curl.enabled = true;
            curl.strength = 1.5f;
            curl.frequency = 0.7f;
            curl.scrollSpeed = 0.8f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Look.Particle(2.1f);
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.12f;
            r.lengthScale = 1.15f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            wisps.Play();
        }

        /// <summary>charge 0 to 1; back is the way its exhaust goes.</summary>
        public void Tick(float dt, float charge, bool rolling, float flash, float denied, Vector3 back, bool shown)
        {
            bool ready = charge >= 1f && !rolling;
            lit = Mathf.MoveTowards(lit, ready ? 1f : 0f, dt * (ready ? 3f : 9f));
            shell.localPosition = ship.transform.localPosition;
            shell.localScale = ship.transform.localScale;
            ship.Outline(at);
            if (hull != null)
            {
                hull.SetFloat(Fill, rolling ? 0f : charge);
                hull.SetFloat(Lit, lit);
                hull.SetFloat(Flash, flash);
                hull.SetFloat(Denied, denied);
                hull.SetVector(Middle, (at[0] + at[1] + at[2] + at[3]) * 0.25f);
            }

            bool on = lit > 0.01f && shown;
            if (pilot.gameObject.activeSelf != on) pilot.gameObject.SetActive(on);
            if (!on) return;
            // It sputters as it catches, then burns steady.
            float burn = lit * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 11f, 3f)) * (1f - 0.5f * flash * Mathf.PerlinNoise(Time.time * 34f, 8f)) + 1.3f * flash;
            pilot.position = Vector3.Lerp(ship.Nozzle(0), ship.Nozzle(1), 0.5f) + back * 0.1f;
            pilot.rotation = Quaternion.identity;
            pilot.localScale = Vector3.one * (0.8f * burn);

            due += dt * (46f + 170f * flash);
            while (due > 1f)
            {
                due -= 1f;
                Vector3 from = Vector3.Lerp(Vector3.Lerp(at[2], at[3], Random.value), Vector3.Lerp(at[1], at[0], Random.value * 0.7f), Random.value);
                wisps.Emit(new ParticleSystem.EmitParams
                {
                    position = from + Random.insideUnitSphere * 0.12f,
                    velocity = back * Random.Range(1.6f, 4f) + Random.insideUnitSphere * (0.5f + 2.5f * flash),
                    startLifetime = Random.Range(0.55f, 1.2f),
                    startSize = Random.Range(0.3f, 0.7f),
                    startColor = Color.white,
                }, 1);
            }
        }

        /// <summary>The ship is gone, and its light with it.</summary>
        public void Out() { lit = 0f; pilot.gameObject.SetActive(false); wisps.Clear(); }
    }
}
