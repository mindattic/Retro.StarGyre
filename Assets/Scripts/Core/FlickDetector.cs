using UnityEngine;
using UnityEngine.InputSystem;

namespace StarGyre
{
    /// <summary>
    /// Turns a quick flick of the phone into a barrel roll (RSG-T10). It keeps a slow estimate of gravity,
    /// subtracts it from each accelerometer reading, and fires once when what is left (the sudden part)
    /// crosses the threshold; it re-arms after the reading settles and the cooldown passes. All the numbers
    /// come from <see cref="Tuning"/> so they can be dialled in on a real phone.
    /// </summary>
    public sealed class FlickDetector
    {
        public const int HistoryLength = 150;

        public bool Available { get; private set; }
        public float Magnitude { get; private set; }
        public float Peak { get; private set; }
        public int Count { get; private set; }
        public Vector3 Raw { get; private set; }
        public readonly float[] History = new float[HistoryLength];
        public int HistoryHead { get; private set; }

        Vector3 gravity;
        bool primed;
        bool armed = true;
        float cooldown;

        /// <summary>Reads the sensor; true on the frame a flick is detected.</summary>
        public bool Tick(float dt)
        {
            Accelerometer acc = Accelerometer.current;
            if (acc == null) { Available = false; return false; }
            if (!acc.enabled) InputSystem.EnableDevice(acc);
            Available = true;

            Vector3 a = acc.acceleration.ReadValue();
            Raw = a;
            TuningData t = Tuning.D;
            if (!primed) { gravity = a; primed = true; }
            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, t.flickGravityTime));
            gravity = Vector3.Lerp(gravity, a, k);
            Vector3 hp = a - gravity;
            switch (t.flickAxis)
            {
                case 1: hp.z = 0f; break;              // screen plane only
                case 2: hp.x = 0f; hp.y = 0f; break;   // toward / away from the player only
            }
            Magnitude = hp.magnitude;
            Peak = Mathf.Max(Peak * Mathf.Exp(-dt * 1.5f), Magnitude);
            History[HistoryHead] = Magnitude;
            HistoryHead = (HistoryHead + 1) % HistoryLength;

            cooldown -= dt;
            if (!armed && Magnitude < t.flickThreshold * 0.45f && cooldown <= 0f) armed = true;
            if (t.flickEnabled && armed && cooldown <= 0f && Magnitude >= t.flickThreshold)
            {
                armed = false;
                cooldown = t.flickCooldown;
                Count++;
                return true;
            }
            return false;
        }
    }
}
