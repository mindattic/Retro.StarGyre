using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// One stretch of a biome (RSG-T252): its own landforms, light, weather and landmark. A stage flies through three or four of
    /// them, so the place changes as you go. The way from one to the next is a place too, its <see cref="Gate"/>: it comes in
    /// under the far haze with everything of the next district behind it and nothing of the last beyond it.
    /// </summary>
    public sealed class District
    {
        public string Name;
        /// <summary>How far through the stage's steps it begins to come in, 0 to 1. The last one stays for the boss: keep it under 0.75.</summary>
        public float From;
        /// <summary>Its light and haze: changes a copy of the stage's theme (Rock, Accent, Fog, Background, FogStart, FogEnd).</summary>
        public Action<Theme> Look;
        /// <summary>Its banks of fog or dust. The land in it is not used: a district's ground is its own.</summary>
        public Surrounds.Place Air;
        /// <summary>Its landforms: whatever is streamed, lofted, laid or strewn in here belongs to it.</summary>
        public Action Build;
        /// <summary>
        /// Its landmark, a node with its shapes in Distant colours. It is never shown: only what the ship can reach is drawn, and a
        /// thing pinned to the horizon never comes any nearer (the owner's rule, RSG-T285). Reached is for what the stage really ends at.
        /// </summary>
        public Func<Transform> Mark;
        /// <summary>The ship is on its way into this landmark and gets there: show it.</summary>
        public bool Reached;
        /// <summary>How much higher than the rail the landmark stands.</summary>
        public float Up;
        /// <summary>The landmark closes the view, so nothing of the place may show beyond it, not even as a dark shape.</summary>
        public bool Closed;
        /// <summary>The way in, built with Scenic.Portal. The first district has none.</summary>
        public Action Gate;

        internal Theme Seen;
        internal Transform Far;
        internal readonly List<KeyValuePair<Transform, float>> Door = new List<KeyValuePair<Transform, float>>();

        /// <summary>The district the place viewer asks for, or -1.</summary>
        internal static int Asked = -1;
    }

    // The part of a scenery that goes from one district to the next. With none declared nothing in here runs.
    public abstract partial class Scenic
    {
        // The next district's edge starts beyond the farthest dark shape (FarShapes) and rides in with the rail.
        const float Begins = 360f, HandOver = 112f, Never = 1e6f;

        District[] run;
        District here, coming, making;
        float edge = Never;
        bool said;

        /// <summary>The district whose landmark stands on the horizon.</summary>
        /// <summary>The district the ship is in, or nearly in.</summary>
        protected District Nearest => coming != null && edge < HandOver ? coming : here;
        protected District Marked { get { District d = coming != null && edge < HandOver ? coming : here; return d != null && d.Reached ? d : null; } }
        /// <summary>0 to 1: how much may be seen of what lies past the landmark.</summary>
        internal float Past => Reaching;     // no landmark closes the view any more: see Far; a crossing takes it down (RSG-T295)

        internal IReadOnlyList<District> Stretches => run;
        internal District Here => here;
        internal bool AtGate => coming != null;
        /// <summary>Whose the things being made just now are.</summary>
        protected District Making => making;

        /// <summary>Build every district now, so that none has to be built in flight. Keep what comes back for Take.</summary>
        protected District[] Settle(params District[] all)
        {
            if (Slices.Cutting) { foreach (District d in all) Later(d); return all; }       // a crossing builds them bit by bit (RSG-T295)
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (District d in all)
            {
                making = d;
                d.Build?.Invoke();
                if (d.Mark != null) { d.Far = d.Mark(); SkyDome.Landmark(d.Far); }
                d.Gate?.Invoke();
            }
            making = null;
            Debug.Log($"[StarGyre] {name}: {all.Length} districts built in {watch.ElapsedMilliseconds} ms");
            return all;
        }

        /// <summary>The districts of the stage about to be shown, or null. Call it in Dress, before base.Dress.</summary>
        protected void Take(District[] districts, Theme t)
        {
            run = districts;
            if (run == null) return;
            foreach (District d in run) { d.Seen = t.Copy(); d.Look?.Invoke(d.Seen); }
        }

        /// <summary>A piece of a district's gate: z is how far beyond the edge it stands. It rides in square to the rail.</summary>
        protected Transform Portal(Transform t, float z = 0f)
        {
            t.SetParent(transform, false);
            making.Door.Add(new KeyValuePair<Transform, float>(t, z));
            return t;
        }

        /// <summary>0 to 1: how much of the air about the ship is this district's. For its weather.</summary>
        protected float Share(District d) => run == null || d == null ? 1f : d == here ? 1f - Through : d == coming ? Through : 0f;
        /// <summary>0 to 1: how clearly this district's landmark shows. For the lights on it.</summary>
        protected float Sight(District d) => run == null || d == null ? 1f : !d.Reached ? 0f : d == here ? (coming == null ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(118f, 205f, edge)))
                                             : d == coming ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(96f, 30f, edge)) : 0f;
        float Through => coming == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(64f, -6f, edge));

        /// <summary>Whether a thing of this district is to be seen at depth z.</summary>
        internal bool Shows(District d, float z) => z < WorldEnds && z > WorldBegins && (d == null || (z < edge ? d == here : d == coming));

        /// <summary>The stretch of the rail a district lies along just now; false when it is nowhere.</summary>
        protected bool Reaches(District d, out float from, out float to)
        {
            from = WorldBegins; to = WorldEnds;
            if (run == null || d == null) return from < to;
            if (d == here) { to = Mathf.Min(to, edge); return from < to; }
            from = Mathf.Max(from, edge);
            return d == coming && from < to;
        }

        int Wanted()
        {
            if (District.Asked >= 0) return Mathf.Min(District.Asked, run.Length - 1);
            Game g = Game.I;
            if (g == null || g.State != Game.Mode.Playing || g.Level == null || g.Level.Theme != Rail.CurrentTheme) return 0;
            float p = g.Boss != null ? 1f : g.Progress01;
            int at = 0;
            for (int i = 1; i < run.Length; i++) if (run[i].From <= p + 1e-4f) at = i;
            return at;
        }

        /// <summary>Stand in the district the stage is at, with no way in to it.</summary>
        void StandIn()
        {
            here = coming = null;
            edge = Never;
            foreach (Item it in Items) if (it.Away) { bool on = Shows(null, it.Pos.z); it.Away = !on; it.T.gameObject.SetActive(on); }
            if (haze != null) haze.gameObject.SetActive(false);
            if (run == null) return;
            here = run[Wanted()];
            foreach (District d in run)
            {
                if (d.Far != null) d.Far.gameObject.SetActive(d == here && d.Reached);
                foreach (var kv in d.Door) kv.Key.gameObject.SetActive(false);
            }
            foreach (Item it in Items) if (it.Home != null) it.T.gameObject.SetActive(Shows(it.Home, it.Pos.z));
            Rail.Air(here.Air, true);
        }

        void Travel(float dt, float speed)
        {
            if (coming == null)
            {
                int want = Wanted();
                if (want > System.Array.IndexOf(run, here))
                {
                    // Skipped to, in a test: there is nothing to fly through yet.
                    if ((District.Asked < 0 && Clock < 5f) || (SelfTest.Active && Game.I.Boss != null)) StandIn();
                    else { coming = run[want]; edge = Begins; said = false; }
                }
            }
            else
            {
                float was = edge;
                edge = Mathf.Min(edge - speed * dt, Begins);
                if (was > HandOver && edge <= HandOver) Rail.Air(coming.Air, false);
                if (edge < 0f && !said) { said = true; Debug.Log($"[StarGyre] district: {coming.Name}"); }
                if (edge < Back - 40f)
                {
                    foreach (var kv in coming.Door) kv.Key.gameObject.SetActive(false);
                    here = coming;
                    coming = null;
                    edge = Never;
                }
            }
            if (coming != null)
                foreach (var kv in coming.Door)
                {
                    float z = edge + kv.Value;
                    bool on = z > Back - 10f;
                    if (kv.Key.gameObject.activeSelf != on) kv.Key.gameObject.SetActive(on);
                    if (!on) continue;
                    kv.Key.localPosition = new Vector3(0f, 0f, z) + Rail.Bend(Mathf.Min(z, 200f));
                    kv.Key.localRotation = z > 194f ? Quaternion.identity : Quaternion.LookRotation(Rail.Bend(z + 3f) - Rail.Bend(z - 3f) + new Vector3(0f, 0f, 6f));
                }
            // The landmarks change places behind the haze that hangs before the gate.
            District seen = Marked;
            foreach (District d in run)
            {
                if (d.Far == null || !d.Reached) continue;
                if (d.Far.gameObject.activeSelf != (d == seen)) d.Far.gameObject.SetActive(d == seen);
                if (d == seen) d.Far.localPosition = new Vector3(0f, 0f, LandmarkZ) + Rail.Bend(LandmarkZ) * 0.8f + Vector3.up * d.Up;
            }
            Gather();
        }

        /// <summary>The sky's and the fog's colours, and how far one sees: this district's, then as the gate goes by the next one's.</summary>
        Theme Air(Theme t)
        {
            if (here == null) return t;
            if (coming == null) return here.Seen;
            float k = Through;
            Theme a = here.Seen, b = coming.Seen;
            mixed.Fog = Color.Lerp(a.Fog, b.Fog, k);
            mixed.Background = Color.Lerp(a.Background, b.Background, k);
            mixed.FogStart = Mathf.Lerp(a.FogStart, b.FogStart, k);
            mixed.FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, k);
            return mixed;
        }
        readonly Theme mixed = new Theme();

        // ---------------------------------------------------------------- the haze before a gate

        const int Clouds = 14;
        Transform haze;
        readonly MeshRenderer[] cloud = new MeshRenderer[Clouds];

        /// <summary>Haze gathers over the horizon as a gate comes in, and is gone again before anything has to be read through it.</summary>
        void Gather()
        {
            float how = coming == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(225f, 140f, edge)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(58f, 98f, edge));
            if (haze == null)
            {
                if (how <= 0f) return;
                haze = Node("Haze", Vector3.zero);
                Material m = Look.Cloud(Color.white, false);
                for (int i = 0; i < Clouds; i++)
                    cloud[i] = Part(haze, "Haze", Look.CloudCard(i), m, Vector3.zero, new Vector3(0f, 0f, i * 77f), Vector3.one).GetComponent<MeshRenderer>();
            }
            if (haze.gameObject.activeSelf != how > 0f) haze.gameObject.SetActive(how > 0f);
            if (how <= 0f) return;
            Color c = Color.Lerp(RenderSettings.fogColor, coming.Seen.Fog, 0.35f) * 1.35f;
            c.a = 0.92f * how;
            for (int i = 0; i < Clouds; i++)
            {
                // Two courses of them with one more in the middle, turning over slowly; the same size to the eye all the way in.
                float z = Mathf.Min(edge - 3f, 104f) - (i * 5 % Clouds) * 0.5f, size = (z - Tunnel.CameraZ) / (104f - Tunnel.CameraZ);
                float x = i < 12 ? (i % 6 - 2.5f) * 27f + 9f * (i / 6) : (i - 12.5f) * 30f, y = i < 12 ? -2f + 42f * (i / 6) : 18f;
                Transform t = cloud[i].transform;
                t.localPosition = new Vector3((x + 3f * Mathf.Sin(Clock * 0.21f + i)) * size, y * size, z) + Rail.Bend(z);
                t.localScale = new Vector3(37f, 31f, 1f) * size;
                Look.Fade(cloud[i], c, Color.black, 0.999f);
            }
        }
    }
}
