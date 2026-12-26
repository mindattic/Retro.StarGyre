using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Builds the whole game at start-up (RSG-T4): the scene holds nothing, so there is no hand-made scene or
    /// prefab state to drift. Order matters only for Awake: input, audio, camera and effects come first.
    /// </summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<Game>() != null) return;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Tuning.ApplyVSync();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var root = new GameObject("StarGyre");
            root.AddComponent<GameInput>();
            root.AddComponent<AudioHub>();
            root.AddComponent<Juice>();
            root.AddComponent<SkyDome>();   // the painted gradient sky behind everything (RSG-T77)
            root.AddComponent<Lighting>();  // shadows, dark corners, light from things, the grade (RSG-T323)
            root.AddComponent<Effects>();
            var space = new GameObject("Backdrop");
            space.transform.SetParent(root.transform, false);
            space.AddComponent<Backdrop>();
            root.AddComponent<Quality>();   // how much of it all is drawn (RSG-T292)
            root.AddComponent<Game>();
            root.AddComponent<Hud>();
            root.AddComponent<Menu>();      // start menu, saves, campaigns, options, pause (RSG-T182)
            root.AddComponent<Radio>();     // the campaign's voices, in flight (RSG-T105)
            root.AddComponent<TunerOverlay>();
            SelfTest.Install(root);
            FrameProfile.Install(root);
        }
    }
}
