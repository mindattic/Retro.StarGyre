using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A power-up capsule (RSG-T68): it rides out of the vanishing point along its angle like a rock, spinning and
    /// pulsing, and you shoot it to collect it. Each one moves the gun one step up the ladder - single laser, twin
    /// laser, plasma - and wears the colour of what it will give: green for the twin laser, blue for plasma. At
    /// plasma already it strengthens the shield, in gold (RSG-T192), and once that is as strong as it gets it's worth points. It
    /// fills shield and energy too. It never hurts the ship.
    /// </summary>
    public sealed class PowerUp : Hazard
    {
        static readonly Color TwinColor = new Color(0.35f, 1f, 0.45f);
        static readonly Color PlasmaColor = new Color(0.45f, 0.75f, 1f);
        static readonly Color ShieldColor = new Color(1f, 0.78f, 0.3f);
        const float Radius = 0.75f;

        float angle, z, speed, clock;
        Transform model;
        MeshRenderer shellR, coreR, barAR, barBR;
        Color shown = Color.clear;
        float shownFade = -1f;

        public static PowerUp Create(Transform parent, float angle, float speed)
        {
            var go = new GameObject("Power-up");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PowerUp>();
            p.angle = angle;
            p.z = SpawnZ;
            p.speed = speed;
            p.model = new GameObject("Model").transform;
            p.model.SetParent(go.transform, false);
            // A faceted capsule with a bright core and a cross-shaped mark, so it reads as a pickup, not a rock.
            p.shellR = MeshKit.Child(p.model, "Shell", MeshKit.Prism(6, 0.55f, 1.1f), Look.Glow(Color.white, 1.4f), Vector3.zero, new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>();
            p.coreR = MeshKit.Child(p.model, "Core", MeshKit.Octa(0.3f, 0.3f, 0.3f), Look.Glow(Color.white, 3f), new Vector3(0f, 0f, -0.35f), Vector3.zero).GetComponent<MeshRenderer>();
            p.barAR = MeshKit.Child(p.model, "Mark A", MeshKit.Box(new Vector3(0.7f, 0.16f, 0.1f)), Look.Glow(Color.white, 3f), new Vector3(0f, 0f, -0.6f), Vector3.zero).GetComponent<MeshRenderer>();
            p.barBR = MeshKit.Child(p.model, "Mark B", MeshKit.Box(new Vector3(0.16f, 0.7f, 0.1f)), Look.Glow(Color.white, 3f), new Vector3(0f, 0f, -0.6f), Vector3.zero).GetComponent<MeshRenderer>();
            go.transform.position = Tunnel.Point(angle, Mathf.Min(p.z, Tunnel.FarZ));
            return p;
        }

        /// <summary>What shooting it now would give, from the ship's current gun.</summary>
        static Color Gives(Game game) => game.Player.Power <= 1 ? TwinColor : game.Player.Power == 2 ? PlasmaColor : ShieldColor;

        public override void Tick(float dt, Game game)
        {
            clock += dt;
            z -= speed * dt;
            angle = Tunnel.Wrap(angle + Mathf.Sin(clock * 1.3f) * 0.12f * dt);
            transform.position = Tunnel.Point(angle, Mathf.Max(0f, z));
            if (z < 0f) transform.position = Tunnel.Point(angle, 0f) + new Vector3(0f, 0f, z);
            model.localRotation = Quaternion.Euler(0f, 0f, clock * 160f) * Quaternion.Euler(Mathf.Sin(clock * 2f) * 25f, 0f, 0f);
            float pulse = 1f + Mathf.Sin(clock * 9f) * 0.12f;
            model.localScale = Vector3.one * 1.5f * pulse;

            // Colour by what it gives, faded in from black like every hazard; re-tinted only when that changes.
            Color c = Gives(game);
            float f = FadeAt(z);
            if (c != shown || Mathf.Abs(f - shownFade) > 0.01f)
            {
                shown = c;
                shownFade = f;
                Look.Fade(shellR, c * 1.4f, Color.black, f);
                Look.Fade(coreR, Color.Lerp(c, Color.white, 0.6f) * 3f, Color.black, f);
                Look.Fade(barAR, Color.white * 3f, Color.black, f);
                Look.Fade(barBR, Color.white * 3f, Color.black, f);
            }
            if (z < -6f) Remove();
        }

        public override bool ShotHits(float a, float prevZ, float zz, Vector3 p0, Vector3 p1, int damage, Game game)
        {
            if (z > Tunnel.FarZ) return false;
            if (Tunnel.SegmentDistance(p0, p1, transform.position) > Radius + 0.2f) return false;
            Collect(game);
            return true;
        }

        void Collect(Game game)
        {
            PlayerShip ship = game.Player;
            Color c = Gives(game);
            bool gun = ship.Power < 3, most = !gun && ship.ShieldFull;
            ship.PowerUp();
            if (most) game.AddScore(2000, transform.position);
            game.ShowBanner("", gun ? ship.WeaponName : most ? "SHIELD FULL - BONUS" : "SHIELD " + (ship.ShieldLevel + 1), 1.4f);
            Effects.I.Burst(transform.position, c, 2f, 20);
            AudioHub.I.Play(Sfx.PowerUp, 0.9f, ship.Power >= 3 ? 1.15f : 1f);
            Juice.I.Flash(c, 0.22f);
            Remove();
        }
    }
}
