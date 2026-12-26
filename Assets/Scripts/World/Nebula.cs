using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The psychedelic nebula the endless worm lives in (RSG-T65). Everything here is scenery: nothing collides
    /// or can be shot, and nothing sits over the middle of the view where the fight comes from.
    ///   - The fog and sky slowly cycle through magenta, violet, teal and gold.
    ///   - Soft cloud masses (glowing gas on flat cards) stream past at radius 22-80.
    ///   - Strange lights flash deep in the fog: a sudden glare, sometimes sheet lightning tinting the whole fog,
    ///     never long or close enough to show what made it.
    ///   - Ribbons of light drift in from the distance, come close round the ring as if to inspect you, circle a
    ///     while, then dart away into the fog - and come back later.
    ///   - Sparkling motes drift through it all.
    /// Colours are set per renderer with a property block (Look.Fade) over one soft light material (Signals.Soft), so the hue
    /// can cycle every frame without making a material per colour. Positions are kept straight and drawn through
    /// the rail's bend, like the rest of the Railscape; railSpeed may be negative, so things recycle at whichever
    /// end they leave by.
    /// </summary>
    public sealed class Nebula : MonoBehaviour
    {
        const int CloudCount = 40;
        const int LightCount = 10;
        const int RibbonCount = 4;
        const int RibbonPoints = 30;
        const int MoteCount = 160;
        const float BackLimit = -22f, FrontLimit = 175f;

        static readonly Color[] Hues =
        {
            new Color(1f, 0.22f, 0.8f),     // magenta
            new Color(0.55f, 0.25f, 1f),    // violet
            new Color(0.12f, 0.9f, 0.85f),  // teal
            new Color(1f, 0.75f, 0.22f),    // gold
        };

        sealed class Cloud
        {
            public Transform T;
            public MeshRenderer R;
            public Vector3 Pos, Spin;
            public float SpeedMul, Phase, Glow;
        }

        sealed class Light
        {
            public Transform T;
            public MeshRenderer R;
            public Vector3 Pos;
            public float Left, Length, Peak, Phase;
        }

        enum RibbonState { Waiting, Approach, Inspect, Flee }

        sealed class Ribbon
        {
            public MeshRenderer R;
            public Mesh Mesh;
            public Vector3[] Trail;     // straight (unbent) positions, head first
            public Vector3[] Verts;
            public Vector3 Head, From, To;
            public RibbonState State;
            public float T, Dur, Wait, Angle, Radius, Z, Orbit, Phase, Width, Bright;
        }

        Railscape rail;
        Cloud[] clouds;
        Light[] lights;
        Ribbon[] ribbons;
        Vector3[] motePos, moteVerts;
        float[] moteMul, moteSize, moteTwinkle;
        Mesh moteMesh;
        MeshRenderer moteRenderer;
        float clock, sheetFlash, nextLight;
        Color sheetColor;
        Vector3 camPos = new Vector3(0f, 0f, Tunnel.CameraZ);

        public void Init(Railscape rail)
        {
            this.rail = rail;

            clouds = new Cloud[CloudCount];
            Material gas = Look.Roil(Color.white, true, 0.7f, 0.6f, 1.2f);
            for (int i = 0; i < CloudCount; i++)
            {
                GameObject go = MeshKit.Make("Cloud", Look.CloudCard(i), gas, transform);
                var c = new Cloud { T = go.transform, R = go.GetComponent<MeshRenderer>() };
                clouds[i] = c;
                PlaceCloud(c, Random.Range(BackLimit + 10f, FrontLimit));
            }

            lights = new Light[LightCount];
            for (int i = 0; i < LightCount; i++)
            {
                GameObject go = MeshKit.Make("Strange Light", Look.HaloCard, Signals.Soft, transform);
                var l = new Light { T = go.transform, R = go.GetComponent<MeshRenderer>(), Phase = Random.value };
                l.R.enabled = false;
                lights[i] = l;
            }

            ribbons = new Ribbon[RibbonCount];
            for (int i = 0; i < RibbonCount; i++) ribbons[i] = MakeRibbon(i);

            MakeMotes();
            Show(false);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            sheetFlash = 0f;
            nextLight = 1.5f;
            for (int i = 0; i < RibbonCount; i++)
            {
                Ribbon r = ribbons[i];
                r.State = RibbonState.Waiting;
                r.Wait = 2f + i * 3.5f + Random.Range(0f, 2f);   // they arrive one by one
                ParkFar(r);
            }
        }

        // ---------------------------------------------------------------- building

        Ribbon MakeRibbon(int i)
        {
            var mesh = new Mesh { name = "ribbon" };
            mesh.MarkDynamic();
            // A veil of light with a bright thread down its middle: four points across at each place, soft at every edge.
            var verts = new Vector3[RibbonPoints * 4];
            var uv = new Vector2[verts.Length];
            var tint = new Color[verts.Length];
            var idx = new int[(RibbonPoints - 1) * 12];
            for (int k = 0; k < RibbonPoints; k++)
            {
                float f = k / (RibbonPoints - 1f), a = Mathf.Clamp01(f * 6f) * Mathf.Pow(1f - f, 1.2f);
                for (int c = 0; c < 4; c++) { uv[k * 4 + c] = new Vector2(c % 2, 0.5f); tint[k * 4 + c] = new Color(1f, 1f, 1f, a * (c < 2 ? 0.3f : 0.8f)); }
                if (k == RibbonPoints - 1) break;
                for (int c = 0; c < 2; c++)
                {
                    int v = k * 4 + c * 2, t = (c * (RibbonPoints - 1) + k) * 6;
                    idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 4;
                    idx[t + 3] = v + 1; idx[t + 4] = v + 5; idx[t + 5] = v + 4;
                }
            }
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.colors = tint;
            mesh.triangles = idx;
            mesh.bounds = new Bounds(new Vector3(0, 0, 70), new Vector3(300, 300, 300));
            GameObject go = MeshKit.Make("Light Ribbon", mesh, Signals.Soft, transform);
            return new Ribbon
            {
                R = go.GetComponent<MeshRenderer>(), Mesh = mesh, Verts = verts,
                Trail = new Vector3[RibbonPoints], Phase = i * 0.25f + Random.value * 0.1f,
                Width = Random.Range(0.35f, 0.6f)
            };
        }

        void MakeMotes()
        {
            motePos = new Vector3[MoteCount];
            moteMul = new float[MoteCount];
            moteSize = new float[MoteCount];
            moteTwinkle = new float[MoteCount];
            for (int i = 0; i < MoteCount; i++) SpawnMote(i, Random.Range(BackLimit + 4f, FrontLimit));
            moteVerts = new Vector3[MoteCount * 4];
            var idx = new int[MoteCount * 6];
            for (int i = 0; i < MoteCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            moteMesh = new Mesh { name = "nebula motes" };
            moteMesh.MarkDynamic();
            var uv = new Vector2[moteVerts.Length];
            var tint = new Color[moteVerts.Length];
            for (int i = 0; i < uv.Length; i++) { uv[i] = new Vector2(i % 4 == 1 || i % 4 == 2 ? 1f : 0f, i % 4 >= 2 ? 1f : 0f); tint[i] = Color.white; }
            moteMesh.vertices = moteVerts;
            moteMesh.uv = uv;
            moteMesh.colors = tint;
            moteMesh.triangles = idx;
            moteMesh.bounds = new Bounds(new Vector3(0, 0, 70), new Vector3(300, 300, 300));
            moteRenderer = MeshKit.Make("Motes", moteMesh, Signals.Soft, transform).GetComponent<MeshRenderer>();
        }

        void SpawnMote(int i, float z)
        {
            float a = Random.value * Tunnel.TwoPi;
            float r = Random.Range(3f, 34f);
            motePos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            moteMul[i] = Random.Range(0.6f, 1.2f);
            moteSize[i] = Random.Range(0.04f, 0.12f);
            moteTwinkle[i] = Random.value * 10f;
        }

        void PlaceCloud(Cloud c, float z)
        {
            // Its nearest edge stays out past radius ~20, so even the big ones never cover the middle.
            float a = Random.value * Tunnel.TwoPi;
            float s = Random.Range(8f, 25f);
            float r = Random.Range(22f, 80f) + s * 0.9f;
            c.Pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            c.T.localScale = new Vector3(s * Random.Range(1.3f, 2.1f), s * Random.Range(1f, 1.5f), 1f);
            c.T.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            c.Spin = new Vector3(0f, 0f, Random.Range(-3f, 3f));
            c.SpeedMul = Random.Range(0.4f, 0.8f);
            c.Phase = Random.value;
            c.Glow = Random.Range(0.18f, 0.4f);
        }

        void ParkFar(Ribbon r)
        {
            float a = Random.value * Tunnel.TwoPi;
            r.Head = new Vector3(Mathf.Cos(a) * 55f, Mathf.Sin(a) * 40f, 170f);
            for (int k = 0; k < RibbonPoints; k++) r.Trail[k] = r.Head;
            r.R.enabled = false;
            r.Bright = 0f;
        }

        // ---------------------------------------------------------------- colour

        /// <summary>The nebula's hue at a phase (0..1 wraps through magenta, violet, teal, gold).</summary>
        static Color Hue(float phase)
        {
            phase = Mathf.Repeat(phase, 1f) * Hues.Length;
            int i = (int)phase;
            float t = phase - i;
            t = t * t * (3f - 2f * t);
            return Color.Lerp(Hues[i % Hues.Length], Hues[(i + 1) % Hues.Length], t);
        }

        Vector3 Drawn(Vector3 p) => p + rail.Bend(Mathf.Min(p.z, 200f));

        bool Recycle(ref float z, float speed, out float fresh)
        {
            fresh = z;
            if (z < BackLimit && speed >= 0f) { fresh = Random.Range(140f, FrontLimit); return true; }
            if (z > FrontLimit && speed < 0f) { fresh = Random.Range(BackLimit, BackLimit + 15f); return true; }
            return false;
        }

        // ---------------------------------------------------------------- frame

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            float cycle = clock * 0.035f;
            Color hue = Hue(cycle);

            // Sky and fog: deep, saturated, slowly turning; sheet lightning floods it for a moment.
            sheetFlash = Mathf.Max(0f, sheetFlash - dt * 2.8f);
            Color fog = hue * 0.2f + sheetColor * (sheetFlash * 0.35f);
            fog.a = 1f;
            Color sky = hue * 0.07f + sheetColor * (sheetFlash * 0.12f);
            sky.a = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 125f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = sky;

            TickClouds(dt, railSpeed, cycle);
            TickLights(dt, railSpeed, cycle);
            for (int i = 0; i < RibbonCount; i++) TickRibbon(ribbons[i], dt, railSpeed, cycle);
            TickMotes(dt, railSpeed, cycle);
        }

        void TickClouds(float dt, float speed, float cycle)
        {
            for (int i = 0; i < CloudCount; i++)
            {
                Cloud c = clouds[i];
                c.Pos.z -= speed * c.SpeedMul * dt;
                if (Recycle(ref c.Pos.z, speed, out float fresh)) PlaceCloud(c, fresh);
                c.T.localPosition = Drawn(c.Pos);
                c.T.Rotate(c.Spin * dt, Space.Self);
                Color col = Hue(cycle + c.Phase) * (c.Glow * (0.85f + 0.15f * Mathf.Sin(clock * 0.7f + c.Phase * 9f)));
                // Out of nothing in the distance, and gone again before the card reaches the camera.
                float seen = Mathf.Clamp01((FrontLimit - c.Pos.z) / 40f) * Mathf.Clamp01((c.Pos.z - camPos.z - 2f) / 16f);
                col *= 1.5f;
                col.a = 0.55f * seen;
                Look.Fade(c.R, col, Color.black, 0.999f);
            }
        }

        void TickLights(float dt, float speed, float cycle)
        {
            nextLight -= dt;
            if (nextLight <= 0f)
            {
                nextLight = Random.Range(0.4f, 1.6f);
                for (int i = 0; i < LightCount; i++)
                {
                    Light l = lights[i];
                    if (l.Left > 0f) continue;
                    // Somewhere deep and off to the side: never close enough to make out a shape.
                    float a = Random.value * Tunnel.TwoPi;
                    float r = Random.Range(16f, 60f);
                    l.Pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(70f, 150f));
                    l.Length = l.Left = Random.Range(0.12f, 0.45f);
                    l.Peak = Random.Range(3f, 7f);
                    l.Phase = Random.value;
                    float s = Random.Range(2f, 6f);
                    l.T.localScale = new Vector3(s * 3f, s * Random.Range(1.8f, 6f), 1f);      // a soft glare in the fog, never a shape
                    l.T.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
                    l.R.enabled = true;
                    if (Random.value < 0.3f)
                    {
                        // Sheet lightning: the whole fog lights up from something unseen.
                        sheetFlash = 1f;
                        sheetColor = Hue(cycle + 0.5f + Random.Range(-0.1f, 0.1f));
                    }
                    break;
                }
            }
            for (int i = 0; i < LightCount; i++)
            {
                Light l = lights[i];
                if (l.Left <= 0f) continue;
                l.Left -= dt;
                l.Pos.z -= speed * 0.4f * dt;
                if (l.Left <= 0f) { l.R.enabled = false; continue; }
                float u = l.Left / l.Length;            // 1 at the flash, fading to 0
                float flicker = 0.7f + 0.3f * Mathf.Sin(clock * 60f + l.Phase * 20f);
                l.T.localPosition = Drawn(l.Pos);
                Look.Fade(l.R, Color.Lerp(Color.white, Hue(cycle + l.Phase), 0.5f) * (l.Peak * 0.35f * u * u * flicker), Color.black, 0.999f);
            }
        }

        void TickRibbon(Ribbon r, float dt, float speed, float cycle)
        {
            r.T += dt;
            switch (r.State)
            {
                case RibbonState.Waiting:
                    r.Wait -= dt;
                    if (r.Wait > 0f) return;
                    // Drift in from the distance toward a spot beside the ring.
                    r.State = RibbonState.Approach;
                    r.T = 0f;
                    r.Dur = Random.Range(3.5f, 5f);
                    r.Angle = Random.value * Tunnel.TwoPi;
                    r.Radius = Random.Range(11.5f, 14f);
                    r.Z = Random.Range(5f, 14f);
                    r.From = r.Head;
                    r.R.enabled = true;
                    break;
                case RibbonState.Approach:
                {
                    float u = Tunnel.EaseInOut(r.T / r.Dur);
                    Vector3 target = Inspect(r);
                    // A lazy S-curve on the way in, not a straight line.
                    Vector3 sway = new Vector3(Mathf.Sin(r.T * 1.3f + r.Phase * 7f), Mathf.Cos(r.T * 1.1f + r.Phase * 5f), 0f) * (10f * (1f - u));
                    r.Head = Vector3.Lerp(r.From, target, u) + sway;
                    r.Bright = Mathf.Min(1f, r.Bright + dt * 0.6f);
                    if (r.T >= r.Dur) { r.State = RibbonState.Inspect; r.T = 0f; r.Dur = Random.Range(2.5f, 4.5f); r.Orbit = Random.value < 0.5f ? -0.55f : 0.55f; }
                    break;
                }
                case RibbonState.Inspect:
                    // Curious: circling slowly round the ring, bobbing, looking you over.
                    r.Angle += r.Orbit * dt;
                    r.Head = Inspect(r) + new Vector3(0f, 0f, Mathf.Sin(r.T * 2.2f) * 2f);
                    r.Bright = 1f;
                    if (r.T >= r.Dur)
                    {
                        // Startled: off into the fog, fast.
                        r.State = RibbonState.Flee;
                        r.T = 0f;
                        r.Dur = Random.Range(1f, 1.5f);
                        r.From = r.Head;
                        float a = r.Angle + Random.Range(-0.8f, 0.8f);
                        r.To = new Vector3(Mathf.Cos(a) * Random.Range(45f, 70f), Mathf.Sin(a) * Random.Range(35f, 55f), Random.Range(150f, 175f));
                    }
                    break;
                case RibbonState.Flee:
                {
                    float u = r.T / r.Dur;
                    r.Head = Vector3.Lerp(r.From, r.To, u * u);
                    r.Bright = Mathf.Max(0f, 1f - u);
                    if (r.T >= r.Dur)
                    {
                        r.State = RibbonState.Waiting;
                        r.Wait = Random.Range(4f, 9f);
                        ParkFar(r);
                        return;
                    }
                    break;
                }
            }

            // Never over the ship: near the ring plane it keeps outside radius 10.
            if (r.Head.z < 8f)
            {
                Vector2 radial = new Vector2(r.Head.x, r.Head.y);
                if (radial.magnitude < 11f) { radial = (radial.sqrMagnitude > 1e-4f ? radial.normalized : Vector2.right) * 11f; r.Head.x = radial.x; r.Head.y = radial.y; }
            }

            // The trail streams back with the rail and follows the head, like a ribbon in a current.
            float flow = speed * 0.35f * dt;
            for (int k = RibbonPoints - 1; k > 0; k--)
            {
                Vector3 p = r.Trail[k];
                p.z -= flow;
                r.Trail[k] = Vector3.Lerp(p, r.Trail[k - 1], Mathf.Min(1f, dt * 14f));
            }
            r.Trail[0] = r.Head;

            // Build the strip, widest behind the head and running out to a point at both ends (RSG-T145), twisting gently, facing the camera.
            for (int k = 0; k < RibbonPoints; k++)
            {
                Vector3 p = Drawn(r.Trail[k]);
                Vector3 next = Drawn(r.Trail[Mathf.Min(k + 1, RibbonPoints - 1)]);
                Vector3 prev = Drawn(r.Trail[Mathf.Max(k - 1, 0)]);
                Vector3 along = prev - next;
                if (along.sqrMagnitude < 1e-6f) along = Vector3.forward;
                Vector3 side = Vector3.Cross(along, p - camPos);
                side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.up;
                float f = (float)k / (RibbonPoints - 1);
                float w = r.Width * (1f - f) * Tunnel.EaseInOut(Mathf.Clamp01(f * 5f)) * (0.75f + 0.25f * Mathf.Sin(clock * 3f + k * 0.5f + r.Phase * 6f));
                r.Verts[k * 4] = p - side * (w * 3.4f);
                r.Verts[k * 4 + 1] = p + side * (w * 3.4f);
                r.Verts[k * 4 + 2] = p - side * (w * 0.7f);
                r.Verts[k * 4 + 3] = p + side * (w * 0.7f);
            }
            r.Mesh.vertices = r.Verts;
            Color col = Color.Lerp(Hue(cycle + r.Phase + clock * 0.08f), Color.white, 0.25f) * (1.5f * r.Bright);
            Look.Fade(r.R, col, Color.black, 0.999f);
        }

        Vector3 Inspect(Ribbon r) => new Vector3(Mathf.Cos(r.Angle) * r.Radius, Mathf.Sin(r.Angle) * r.Radius, r.Z);

        void TickMotes(float dt, float speed, float cycle)
        {
            for (int i = 0; i < MoteCount; i++)
            {
                Vector3 p = motePos[i];
                p.z -= speed * moteMul[i] * dt;
                if (p.z < BackLimit && speed >= 0f) { SpawnMote(i, Random.Range(140f, FrontLimit)); p = motePos[i]; }
                else if (p.z > FrontLimit && speed < 0f) { SpawnMote(i, Random.Range(BackLimit, BackLimit + 15f)); p = motePos[i]; }
                motePos[i] = p;
                Vector3 at = Drawn(p);
                // Twinkle: each mote swells and shrinks on its own beat.
                float s = 2f * moteSize[i] * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(clock * 2.5f + moteTwinkle[i])));
                int v = i * 4;
                moteVerts[v] = at + new Vector3(-s, -s, 0f);
                moteVerts[v + 1] = at + new Vector3(s, -s, 0f);
                moteVerts[v + 2] = at + new Vector3(s, s, 0f);
                moteVerts[v + 3] = at + new Vector3(-s, s, 0f);
            }
            moteMesh.vertices = moteVerts;
            Look.Fade(moteRenderer, Color.Lerp(Hue(cycle + 0.35f), Color.white, 0.5f) * 1.8f, Color.black, 0.999f);
        }
    }
}
