using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The barrel roll's charge, told by the ship itself (RSG-T304): the wings are its battery. Three cells on each fill from the
    /// hull outward as it recharges; full, they flash once and burn a steady blue until the roll is used. Asked for too soon, they
    /// flush red. Nothing is hung on the ship or trails from it, so its shape stays clear.
    /// </summary>
    public sealed class RollGlow : MonoBehaviour
    {
        static readonly int Fill = Shader.PropertyToID("_Fill"), Lit = Shader.PropertyToID("_Lit"), Flash = Shader.PropertyToID("_Flash"), Denied = Shader.PropertyToID("_Denied");

        ShipModel ship;
        Material cells;
        float lit;

        public static RollGlow Create(Transform model, ShipModel ship)
        {
            var go = new GameObject("Roll Battery");
            go.transform.SetParent(model, false);
            var r = go.AddComponent<RollGlow>();
            r.ship = ship;
            Shader s = Resources.Load<Shader>("Shaders/ShipCharge");
            if (s == null || !s.isSupported) return r;
            r.cells = new Material(s) { name = "ship charge", renderQueue = 3000 };
            foreach (Transform part in ship.transform)
                if (part.name == "Hull") MeshKit.Make("Cells", part.GetComponent<MeshFilter>().sharedMesh, r.cells, go.transform);
            return r;
        }

        /// <summary>charge 0 to 1.</summary>
        public void Tick(float dt, float charge, bool rolling, float flash, float denied)
        {
            bool ready = charge >= 1f && !rolling;
            lit = Mathf.MoveTowards(lit, ready ? 1f : 0f, dt * 9f);
            transform.localPosition = ship.transform.localPosition;
            transform.localScale = ship.transform.localScale;
            if (cells == null) return;
            cells.SetFloat(Fill, rolling ? 0f : charge);
            cells.SetFloat(Lit, lit);
            cells.SetFloat(Flash, flash);
            cells.SetFloat(Denied, denied);
        }

        /// <summary>The ship is gone, and its light with it.</summary>
        public void Out() => lit = 0f;

        void OnDestroy() { if (cells != null) Destroy(cells); }
    }
}
