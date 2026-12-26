using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StarGyre
{
    /// <summary>
    /// The ship in the water under it, in polished floors, and broken up over the facets of ice and glass (RSG-T322). No rays: once a
    /// frame the ship is drawn into a small picture, and only where something that would show it is in sight. ShipMirror.hlsl looks it up,
    /// turned over for what is level and pushed aside by the lean of what is not. Nothing at all is done at <see cref="Water.Quality"/> 0.
    /// </summary>
    public sealed class ShipMirror : MonoBehaviour
    {
        // How much of the ship the ice or glass of a place shows, by the place's class.
        static readonly Dictionary<string, float> places = new Dictionary<string, float>
        {
            { "ShardDrift", 0.6f }, { "OuterRelay", 0.35f }, { "RingPlane", 0.45f }, { "LastBeacon", 0.3f }, { "GlassFront", 0.65f }, { "Geode", 0.6f },
            { "FallenLine", 0.45f }, { "DeepHollow", 0.4f }, { "Frostfall", 0.5f }, { "Crevasse", 0.55f }, { "AvalancheStretches", 0.4f }, { "GlassStretches", 0.55f },
            { "Basalt", 0.35f }, { "StormSea", 0.45f }, { "ColdStore", 0.4f }, { "MirrorRooms", 0.8f }, { "BlackLab", 0.6f }, { "EyeStretches", 0.6f }, { "AssemblyHall", 0.45f },
            { "BearingRace", 0f }, { "LightBridge", 0f }, { "TransmitterNave", 0f },      // their shaders show it by themselves
        };

        static readonly int Ship = Shader.PropertyToID("_Ship"), Picture = Shader.PropertyToID("_ShipPicture"), At = Shader.PropertyToID("_ShipAt"), Show = Shader.PropertyToID("_ShipLook"),
            View = Shader.PropertyToID("_PictureView"), Colour = Shader.PropertyToID("_PictureColour"), Own = Shader.PropertyToID("_PictureOwn"),
            BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>A place's new material: if it is ice or glass, and the place is one whose ice is clear, it shows the ship.</summary>
        internal static Material In(object place, Surface? surface, Material m)
        {
            if (surface == Surface.Ice && m.HasProperty(Ship) && places.TryGetValue(place.GetType().Name, out float much)) m.SetFloat(Ship, much);
            return m;
        }

        /// <summary>How much of the ship a skin of this colour shows by itself: only ice, and of that only the blue and violet kinds, not salt or bone.</summary>
        internal static float Clear(Surface s, Color c) => s == Surface.Ice && c.maxColorComponent > 0.01f ? 0.5f * Mathf.Clamp01((c.b - c.r) / c.maxColorComponent * 2f) : 0f;

        /// <summary>A plain polished material turned into one that shows the ship. Same colours; still solid.</summary>
        internal static Material Sheen(Material m, float much)
        {
            Shader s = Resources.Load<Shader>("Shaders/Skin");
            if (s == null || !s.isSupported || !m.HasProperty("_Smoothness")) return m;
            float gloss = m.GetFloat("_Smoothness");
            if (gloss < 0f) gloss = m.GetFloat("_Gloss");
            m.shader = s;
            m.SetFloat("_Gloss", gloss);
            m.SetFloat(Ship, much);
            return m;
        }

        /// <summary>Something polished that comes and goes, such as a boss: the picture is taken for as long as it is there.</summary>
        internal static void For(Component c) => guest = c;
        static Component guest;

        // ---------------------------------------------------------------- the picture

        const float Width = 6.4f;       // of the world, at the ship
        const float Nose = 6f;
        const int Bolts = 4;

        ShipModel ship;
        PlayerShip player;
        Material paint;
        CommandBuffer cmd;
        MaterialPropertyBlock look;
        RenderTexture picture;
        Mesh card;
        MeshRenderer[] parts;
        Mesh[] meshes;
        Transform[] stands;
        Color[] colours, own;
        readonly Vector3[] bolts = new Vector3[Bolts];
        float strength;

        public static void Create(PlayerShip player, ShipModel ship)
        {
            Shader s = Resources.Load<Shader>("Shaders/ShipPicture");
            if (s == null || !s.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return;
            var m = player.gameObject.AddComponent<ShipMirror>();
            m.player = player;
            m.ship = ship;
            m.paint = new Material(s) { name = "ship picture" };
            m.Build();
        }

        void Build()
        {
            cmd = new CommandBuffer { name = "Ship Picture" };
            look = new MaterialPropertyBlock();
            card = new Mesh { name = "light", vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            parts = ship.GetComponentsInChildren<MeshRenderer>(true);
            meshes = new Mesh[parts.Length]; stands = new Transform[parts.Length]; colours = new Color[parts.Length]; own = new Color[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Material m = parts[i].sharedMaterial;
                Color c = m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.grey;
                bool glows = m.shader.name.EndsWith("Unlit");
                meshes[i] = parts[i].GetComponent<MeshFilter>().sharedMesh;
                stands[i] = parts[i].transform;
                colours[i] = glows ? Color.black : c;
                own[i] = glows ? c : m.HasProperty(EmissionColor) ? m.GetColor(EmissionColor) : Color.black;
            }
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Take;
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Take; strength = 0f; Shader.SetGlobalVector(Show, Vector4.zero); }
        void OnDestroy()
        {
            Drop();
            cmd?.Release();
            if (paint != null) Destroy(paint);
            if (card != null) Destroy(card);
        }
        void Drop() { if (picture == null) return; picture.Release(); Destroy(picture); picture = null; }

        /// <summary>Whether anything that would show it is about.</summary>
        static bool Wanted()
        {
            if (Water.Quality == 0) return false;
            if (Water.Mirrors || (guest != null && guest.gameObject.activeInHierarchy)) return true;
            Railscape rail = Railscape.I;
            return rail != null && rail.View != null && places.ContainsKey(Name(rail.View));
        }
        static Scenic named;
        static string name_;
        static string Name(Scenic s) { if (s != named) { named = s; name_ = s.GetType().Name; } return name_; }

        /// <summary>Just before the camera draws, when everything stands where it will be seen.</summary>
        void Take(ScriptableRenderContext context, Camera cam)
        {
            if (Juice.I == null || cam != Juice.I.Cam || cmd == null) return;
            bool on = Wanted();
            strength = Mathf.MoveTowards(strength, on ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (strength <= 0f) { Shader.SetGlobalVector(Show, Vector4.zero); if (!on && Water.Quality == 0) Drop(); return; }

            int size = Water.Quality > 1 ? 512 : 256;
            if (picture == null || picture.width != size)
            {
                Drop();
                picture = new RenderTexture(size, size, 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                    { name = "ship picture", useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            }
            // The camera's own eye, looking straight ahead through a window round the ship.
            Vector3 eye = cam.transform.position, at = player.Position;
            float d = Mathf.Max(2f, at.z - eye.z), close = Mathf.Max(0.5f, d - Nose), k = close / d, half = Width * 0.5f;
            Matrix4x4 window = Matrix4x4.Frustum((at.x - eye.x - half) * k, (at.x - eye.x + half) * k, (at.y - eye.y - half) * k, (at.y - eye.y + half) * k, close, d + 40f);
            Matrix4x4 from = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.Translate(-eye);

            cmd.Clear();
            cmd.SetRenderTarget(picture);
            cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.SetGlobalMatrix(View, GL.GetGPUProjectionMatrix(window, true) * from);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null || !parts[i].enabled || !parts[i].gameObject.activeInHierarchy) continue;
                look.SetColor(Colour, colours[i]);
                look.SetColor(Own, own[i]);
                cmd.DrawMesh(meshes[i], stands[i].localToWorldMatrix, paint, 0, 0, look);
            }
            if (ship.gameObject.activeInHierarchy)
            {
                // Its fire, as two soft lights drawn out behind; and the roll's charge, a blue one round all of it.
                Vector3 back = -ship.transform.up;
                for (int e = 0; e < 2; e++) Light(ship.Nozzle(e) + back * 0.45f, back, 0.34f, 0.95f, Look.ShipEngine * 1.6f);
                if (player.RollReady01 >= 1f && !player.Rolling) Light(at, back, 1.5f, 1.7f, new Color(0.05f, 0.14f, 0.32f));
                Game g = Game.I;
                int n = g != null && g.Shots != null ? g.Shots.Near(bolts) : 0;
                for (int i = 0; i < n; i++) Light(bolts[i], Vector3.up, 0.16f, 0.16f, Look.PlayerShot * 2f);
            }
            cmd.GenerateMips(picture);
            context.ExecuteCommandBuffer(cmd);

            Shader.SetGlobalTexture(Picture, picture);
            Shader.SetGlobalVector(At, new Vector4(at.x, at.y, at.z, 1f / Width));
            // How many of its points one screen pixel covers, for each unit it is away.
            float pixel = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);
            Shader.SetGlobalVector(Show, new Vector4(strength, size / Width * pixel, 0f, 0f));
        }

        /// <summary>A soft round light facing the camera, drawn out along a direction.</summary>
        void Light(Vector3 at, Vector3 along, float wide, float tall, Color c)
        {
            var flat = new Vector2(along.x, along.y);
            float seen = flat.magnitude;                              // foreshortened, as it points mostly at the camera
            Quaternion turn = seen > 0.01f ? Quaternion.Euler(0f, 0f, Mathf.Atan2(flat.y, flat.x) * Mathf.Rad2Deg - 90f) : Quaternion.identity;
            look.SetColor(Own, c);
            cmd.DrawMesh(card, Matrix4x4.TRS(at, turn, new Vector3(wide, Mathf.Lerp(wide, tall, seen), 1f)), paint, 0, 1, look);
        }
    }
}
