using System;
using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// One limb, blade or body of a boss that is about to be on the ring (RSG-T313). The boss draws the thing itself and lays it where this
    /// says; this marks the stretch it will take, judges what it touches and tells the autopilot, all from one course. Sizes are the world's.
    /// </summary>
    public sealed class LimbFall : Standing
    {
        Func<float, float> course;
        float inner, outer, side;
        MeshRenderer mark;
        bool off;

        /// <summary>course gives its angle so many seconds after it lands (0 and before: where it comes down). It lies from inner to outer out
        /// from the middle and side either way of its line. The mark covers every angle it will take.</summary>
        public static LimbFall Create(Transform parent, float warn, float hold, float inner, float outer, float side, Func<float, float> course)
        {
            LimbFall h = New<LimbFall>(parent, "Limb Fall", Mathf.Max(warn, 0.95f), hold, true);
            h.course = course; h.inner = inner; h.outer = outer; h.side = side;
            float first = course(0f), low = 0f, high = 0f, was = first, turned = 0f;
            for (int i = 1; i <= 24; i++)
            {
                float a = course(hold * i / 24f);
                turned += Tunnel.Delta(was, a);
                was = a;
                low = Mathf.Min(low, turned); high = Mathf.Max(high, turned);
            }
            float wide = Mathf.Min(Mathf.PI, (high - low) * 0.5f + Mathf.Asin(Mathf.Min(0.97f, side / Tunnel.RingRadius)) + 0.05f);
            h.mark = Mark(h.transform, first + (low + high) * 0.5f, wide);
            return h;
        }

        /// <summary>Where the thing should be now, a little ahead for the time it takes to follow.</summary>
        public float At(float ahead = 0f) => course(Mathf.Max(0f, Age + ahead - WarnTime));
        /// <summary>Seconds until it lands; negative once it has.</summary>
        public float Until => WarnTime - Age;
        public bool Over => Dead || off || Age >= LiveTo;
        public void LetGo() { off = true; }
        /// <summary>0 when it is first marked, 1 as it lands; and 0 while it stands, 1 when it has gone again.</summary>
        public float Coming01 => Warned01;
        public float Gone01 => Left01;

        protected override bool Covers(Vector2 p, float hull, float at)
        {
            if (off) return false;
            p *= Tunnel.RingRadius; hull *= Tunnel.RingRadius;
            float a = course(Mathf.Max(0f, at - WarnTime)), c = Mathf.Cos(a), n = Mathf.Sin(a), x = p.x * c + p.y * n, y = p.y * c - p.x * n;
            return x > inner - hull && x < outer + hull && Mathf.Abs(y) < side + hull;
        }

        protected override void Draw(float dt) => mark.enabled = !off && Age < WarnTime && Blink;
        protected override void OnStrike() { if (off) return; AudioHub.I.Play(Sfx.BigBoom, 0.55f, 0.8f); Juice.I.Shake(0.3f); }
    }

    /// <summary>
    /// A chain or a cable paid out from one place to another (RSG-T313): the links beyond what is needed are still on the drum. Laid afresh every
    /// frame between its two ends, with whatever sag it is given.
    /// </summary>
    sealed class PaidLine
    {
        readonly Transform[] links;
        readonly float pitch;
        public PaidLine(Transform[] links, float pitch) { this.links = links; this.pitch = pitch; }
        public float Most => links.Length * pitch;

        /// <summary>Each link lies along its node's +z, its middle at the node.</summary>
        public void Lay(Vector3 from, Vector3 to, Vector3 sag, bool turned = true)
        {
            float far = (to - from).magnitude + sag.magnitude * 1.2f;
            int n = Mathf.Clamp(Mathf.CeilToInt(far / pitch), 1, links.Length);
            for (int i = 0; i < links.Length; i++)
            {
                Transform t = links[i];
                if (t.gameObject.activeSelf != i < n) t.gameObject.SetActive(i < n);
                if (i >= n) continue;
                Vector3 a = At(from, to, sag, i / (float)n), b = At(from, to, sag, (i + 1f) / n), d = b - a;
                t.position = (a + b) * 0.5f;
                if (d.sqrMagnitude > 1e-5f) t.rotation = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.z) > 0.95f ? Vector3.up : Vector3.back) * Quaternion.Euler(0f, 0f, turned && i % 2 == 1 ? 90f : 0f);
                t.localScale = new Vector3(1f, 1f, d.magnitude / pitch);
            }
        }

        static Vector3 At(Vector3 a, Vector3 b, Vector3 sag, float u) => Vector3.Lerp(a, b, u) + sag * (4f * u * (1f - u));
        public void Hide() { foreach (Transform t in links) t.gameObject.SetActive(false); }
        public Transform this[int i] => links[i];
        public int Count => links.Length;
    }

    /// <summary>The timing the changes of form are written in (RSG-T313).</summary>
    static class Become
    {
        /// <summary>Calls pose with 0 to 1 over so many seconds, ending on exactly 1.</summary>
        public static IEnumerator Over(float seconds, Action<float> pose)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { pose(t / seconds); yield return null; }
            pose(1f);
        }

        /// <summary>The share of a stretch of the whole, eased: so many things can share one clock and overlap.</summary>
        public static float Part(float t, float from, float to) => Tunnel.EaseInOut((t - from) / Mathf.Max(0.001f, to - from));

        /// <summary>As Part, but it runs a little past the end and settles, as something heavy does against its stop.</summary>
        public static float Heavy(float t, float from, float to)
        {
            float u = Mathf.Clamp01((t - from) / Mathf.Max(0.001f, to - from));
            return u >= 1f ? 1f : 1f - Mathf.Exp(-5.5f * u) * Mathf.Cos(7.5f * u) * (1f - u);
        }

        /// <summary>What it had on the ring goes when it falls: nothing may hurt you while it changes.</summary>
        public static void Clear(Game g)
        {
            foreach (Hazard h in g.HazardsView)
            {
                if (h == null || h.Dead || h is LifeRing) continue;
                // Water can't just go: it runs out, and does no harm meanwhile.
                if (h is Flood water) { water.Drain(); water.Harmless = true; }
                else h.Remove();
            }
        }

        /// <summary>Something breaks free: fire, sparks and a crack.</summary>
        public static void Give(Vector3 at, Color c, float size = 1f)
        {
            Vfx.I.Fireball(at, size, c);
            Effects.I.Sparks(at, Color.Lerp(c, Color.white, 0.5f), 7);
            AudioHub.I.Play(Sfx.Boom, 0.55f, UnityEngine.Random.Range(0.65f, 0.95f));
            Juice.I.Shake(0.14f * size);
        }
    }
}
