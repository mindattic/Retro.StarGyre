using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Loose a power-up capsule (RSG-T68) a little to one side of the ship, so collecting it takes a move and a
    /// shot, then carry on after a moment (the capsule keeps coming while the next step runs).
    /// </summary>
    public sealed class PowerUpStep : Step
    {
        readonly float speed, wait;
        public PowerUpStep(float speed = 22f, float wait = 0.5f) { this.speed = speed; this.wait = wait; }

        public override IEnumerator Run(Game g)
        {
            float a = g.Player.Alive
                ? g.Player.Angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.4f, 1.2f)
                : Random.value * Tunnel.TwoPi;
            g.AddHazard(PowerUp.Create(g.HazardRoot, a, speed));
            g.ShowBanner("", "Shoot the capsule to power up", 1.6f);
            yield return g.Wait(wait);
        }
    }
}
