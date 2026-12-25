using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>The numbers of one kind that fights in its own way (RSG-T249). Its look and its attack are its <see cref="AttackStyle"/>.</summary>
    public sealed class Foe
    {
        public int Hp = 2, Points = 200;
        /// <summary>World units: what a shot has to come near, and what kills on a touch.</summary>
        public float Radius = 1f;
        /// <summary>How deep it waits, and the nearest it comes to the ring on its way in.</summary>
        public float HoldZ = 14f, Near = 7f;
        /// <summary>How many of them make one: 2 for a pair, 5 for a pack. They know each other as Mates.</summary>
        public int Count = 1;
        /// <summary>Goes up with a bigger bang.</summary>
        public bool Big;
        public Color Color = Color.white;

        public string Name { get; internal set; }
        internal Func<AttackStyle> Make;
    }

    /// <summary>
    /// The kinds of enemy that each live wholly in their own file (RSG-T249). Nothing here, in Enemy.cs or in EnemyKind is edited
    /// to add one. HOW TO ADD A KIND: make Play/Enemies/Name.cs with one class in it,
    /// <code>
    /// public sealed class Lancer : AttackStyle
    /// {
    ///     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    ///     static void Register() => Foes.Add&lt;Lancer&gt;("Lancer", new Foe { Hp = 3, Points = 300, Radius = 1f, HoldZ = 16f, Color = ... });
    ///
    ///     protected override void Build(Transform root) { ... }    // its look, nose at +z, made once and copied for each one
    ///     protected override void Rig() { barrel = Find("Barrel"); }   // the moving parts of this one's copy
    ///     protected override IEnumerator Attack() { ... }          // one turn of what it does, repeated while it lives
    ///     protected override void Pose() { ... }                   // every frame, on the way in and out too: turn the joints
    /// }
    /// </code>
    /// and put it in a wave by name, in the stage's own Act file: <code>new WaveSpec { Pattern = "GDGD", Also = "Lancer Lancer" }</code>
    /// A pair or pack is one name. A kind that is only ever thrown out by another (the Carrier's Skiff) registers the same way and is
    /// made with Foes.Launch. To watch one attack on its own: -foeView Lancer (Dev/FoeViewer.cs).
    ///
    /// The rules every kind keeps: the attack is announced (a warning line, a mark on the ring, a joint that opens) and leaves a way
    /// out; wait for <see cref="AttackStyle.Turn"/> before each attack, so that no two start at once; whatever can hurt the ship is a
    /// Hazard (a <see cref="LiveLine"/>, or one of its own like the Mine), which the autopilot and the respawn then steer clear of;
    /// set Busy while it is at or behind the ring, so that the wave's end can't pull it through the ship; and no licensed model is
    /// needed for it to look right (<see cref="FoeArt.Ship"/> and Kitbash both have stand-ins; -plainParts shows them).
    /// </summary>
    public static class Foes
    {
        static readonly Dictionary<string, Foe> kinds = new Dictionary<string, Foe>();
        static readonly Dictionary<string, GameObject> moulds = new Dictionary<string, GameObject>();
        static Transform shelf;

        public static IEnumerable<string> Names => kinds.Keys;

        public static void Add<T>(string name, Foe foe) where T : AttackStyle, new()
        {
            if (kinds.TryGetValue(name, out Foe was) && was.Make().GetType() != typeof(T))
                Debug.LogError($"[StarGyre] two enemies are called {name}: {was.Make().GetType().Name} and {typeof(T).Name}");
            foe.Name = name;
            foe.Make = () => new T();
            kinds[name] = foe;
        }

        public static Foe Of(string name)
        {
            if (kinds.TryGetValue(name, out Foe f)) return f;
            Debug.LogError("[StarGyre] no enemy is called " + name);
            return null;
        }

        /// <summary>A model made the first time it is asked for and copied from then on, so all of a kind share their meshes and materials.</summary>
        public static Transform Copy(string key, Transform parent, Action<Transform> build)
        {
            if (!moulds.TryGetValue(key, out GameObject mould) || mould == null)
            {
                if (shelf == null)
                {
                    var s = new GameObject("Enemy moulds");
                    s.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(s);
                    shelf = s.transform;
                }
                mould = new GameObject("Model");
                mould.transform.SetParent(shelf, false);
                build(mould.transform);
                moulds[key] = mould;
            }
            Transform t = UnityEngine.Object.Instantiate(mould, parent, false).transform;
            t.name = "Model";
            return t;
        }

        /// <summary>Enemies thrown out by others since the last frame; Game takes them from here onto the field.</summary>
        public static readonly Queue<Enemy> Launched = new Queue<Enemy>();

        public static Enemy Launch(string name, Vector3 at, Enemy mother)
        {
            Enemy e = Enemy.Create(Of(name), mother.transform.parent);
            e.Launch(at, mother);
            Launched.Enqueue(e);
            return e;
        }

        /// <summary>The named kinds that come with a wave, each already on its way in.</summary>
        public static List<Enemy> Muster(WaveRun run, Transform parent)
        {
            var all = new List<Enemy>();
            if (string.IsNullOrEmpty(run.Spec.Also)) return all;
            string[] names = run.Spec.Also.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float around = UnityEngine.Random.value * Tunnel.TwoPi;
            int wave = Entries.NextWave();
            for (int i = 0; i < names.Length; i++)
            {
                Foe foe = Of(names[i]);
                if (foe == null) continue;
                var mates = new AttackStyle[foe.Count];
                for (int m = 0; m < foe.Count; m++)
                {
                    int stream = i + m;
                    Enemy e = Enemy.Create(foe, parent);
                    mates[m] = e.Style;
                    e.SlotAngle = around + (i + m / (float)foe.Count) * Tunnel.TwoPi / names.Length;
                    e.SlotZ = foe.HoldZ;
                    e.Style.Join(run.Spec, mates, m, i);
                    EntryFrom way = Entries.Pick(run.Spec.From, stream, wave);
                    e.Enter(run, way, Entries.Angle(way, e.SlotAngle, stream), stream % 2 == 0 ? 0.7f : -0.7f, run.Spec.EnterTime + 0.25f * i, Mathf.Max(run.Spec.SwoopZ, foe.Near));
                    if (e.Style is ILurk) e.Lurk();
                    all.Add(e);
                }
            }
            return all;
        }
    }
}
