using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using ITouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace StarGyre
{
    /// <summary>
    /// One input layer for every medium (RSG-T8). Each frame it folds phone, controller and keyboard into the
    /// same few signals the game reads:
    ///   rotate  - left-half finger slide, left stick / d-pad, A / D (and arrow keys)
    ///   fire    - RT, Enter, the on-screen fire button (held = auto-fire)
    ///   roll    - LT, Space, the on-screen roll button, a phone flick
    /// "Right" means counter-clockwise everywhere, which is screen-right while the ship sits at the bottom.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInput : MonoBehaviour
    {
        public static GameInput I { get; private set; }

        public float RotateAxis { get; private set; }     // -1..1 from keys and sticks
        public float SlideRadians { get; private set; }   // direct angle change from a finger this frame
        public bool FireHeld { get; private set; }
        public bool RollPressed { get; private set; }
        /// <summary>Enter / Space / A / Start - keyboard and controller only.</summary>
        public bool ConfirmPressed { get; private set; }
        /// <summary>A touch began or the mouse clicked anywhere (menus use their own buttons for these).</summary>
        public bool TapPressed { get; private set; }
        public bool BackPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool TunerTogglePressed { get; private set; }
        public bool DevSkipPressed { get; private set; }
        public bool TouchUi { get; private set; }
        public bool FlickedThisFrame { get; private set; }
        public string LastRollSource { get; private set; } = "";

        public readonly FlickDetector Flick = new FlickDetector();

        /// <summary>Screen-space (IMGUI, top-left origin) centre and radius of the on-screen buttons.</summary>
        public Vector2 FireCentre { get; private set; }
        public Vector2 RollCentre { get; private set; }
        public float ButtonRadius { get; private set; }
        public bool FireTouched { get; private set; }

        /// <summary>When true (menus, overlays) touches don't drive the ship.</summary>
        public bool UiCapturesTouch { get; set; }

        int slideId = -1;
        float slideLastX;
        bool leftTriggerWasDown;
        int lastTouchCount;

        void Awake()
        {
            I = this;
            TouchUi = Application.isMobilePlatform;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            LayoutButtons();

            float axis = 0f;
            bool fire = false, roll = false, confirm = false, back = false, pause = false, tuner = false, skip = false;
            string rollSource = "";

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) axis -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) axis += 1f;
                if (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed) fire = true;
                if (kb.spaceKey.wasPressedThisFrame) { roll = true; rollSource = "Space"; }
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) confirm = true;
                if (kb.escapeKey.wasPressedThisFrame) { pause = true; back = true; }
                if (kb.f1Key.wasPressedThisFrame) tuner = true;
                if (kb.f2Key.wasPressedThisFrame) skip = true;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float stick = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(stick) < 0.18f) stick = 0f;
                axis += stick;
                axis += pad.dpad.ReadValue().x;
                if (pad.rightTrigger.ReadValue() > 0.35f) fire = true;
                float lt = pad.leftTrigger.ReadValue();
                if (!leftTriggerWasDown && lt > 0.5f) { roll = true; rollSource = "LT"; leftTriggerWasDown = true; }
                else if (leftTriggerWasDown && lt < 0.3f) leftTriggerWasDown = false;
                if (pad.buttonSouth.wasPressedThisFrame) confirm = true;
                if (pad.buttonEast.wasPressedThisFrame) back = true;
                if (pad.startButton.wasPressedThisFrame) { pause = true; confirm = true; }
                if (pad.selectButton.wasPressedThisFrame) tuner = true;
            }

            bool tap = false;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) tap = true;

            float slide = 0f;
            bool fireTouch = false;
            Touchscreen ts = Touchscreen.current;
            int activeTouches = 0;
            if (ts != null)
            {
                bool slideSeen = false;
                foreach (TouchControl t in ts.touches)
                {
                    ITouchPhase phase = t.phase.ReadValue();
                    if (phase == ITouchPhase.None) continue;
                    bool ended = phase == ITouchPhase.Ended || phase == ITouchPhase.Canceled;
                    int id = t.touchId.ReadValue();
                    Vector2 p = t.position.ReadValue();
                    Vector2 gui = new Vector2(p.x, Screen.height - p.y);
                    if (!ended) activeTouches++;
                    if (phase == ITouchPhase.Began)
                    {
                        TouchUi = true;
                        tap = true;
                        if (!UiCapturesTouch)
                        {
                            if (Vector2.Distance(gui, RollCentre) <= ButtonRadius * 1.15f) { roll = true; rollSource = "Roll button"; }
                            else if (p.x < Screen.width * 0.5f && slideId < 0) { slideId = id; slideLastX = p.x; }
                        }
                    }
                    if (id == slideId)
                    {
                        slideSeen = true;
                        if (ended) slideId = -1;
                        else
                        {
                            slide += (p.x - slideLastX) / Mathf.Max(1f, Screen.width) * Tuning.D.slideSensitivity;
                            slideLastX = p.x;
                        }
                    }
                    else if (!ended && !UiCapturesTouch && p.x >= Screen.width * 0.5f
                             && Vector2.Distance(gui, RollCentre) > ButtonRadius * 1.15f)
                    {
                        // The fire icon marks the spot, but the whole right half outside the roll button fires.
                        fireTouch = true;
                    }
                }
                if (!slideSeen) slideId = -1;
                if (activeTouches >= 3 && lastTouchCount < 3) tuner = true;
            }
            lastTouchCount = activeTouches;
            if (UiCapturesTouch) slideId = -1;

            FlickedThisFrame = Flick.Tick(dt);
            if (FlickedThisFrame) { roll = true; rollSource = "Flick"; }

            if (SelfTest.Active && Game.I != null && Game.I.State == Game.Mode.Playing)
            {
                SelfTest.Drive(out float autoAxis, out bool autoFire, out bool autoRoll);
                axis = autoAxis;
                fire |= autoFire;
                if (autoRoll) { roll = true; rollSource = "Autopilot"; }
            }

            RotateAxis = Mathf.Clamp(axis, -1f, 1f);
            SlideRadians = slide;
            FireTouched = fireTouch;
            FireHeld = fire || fireTouch;
            RollPressed = roll;
            if (roll) LastRollSource = rollSource;
            ConfirmPressed = confirm;
            TapPressed = tap;
            BackPressed = back;
            PausePressed = pause;
            TunerTogglePressed = tuner;
            DevSkipPressed = skip;
        }

        void LayoutButtons()
        {
            float s = Mathf.Min(Screen.width, Screen.height);
            ButtonRadius = s * 0.11f;
            FireCentre = new Vector2(Screen.width - ButtonRadius * 1.45f, Screen.height - ButtonRadius * 1.45f);
            RollCentre = new Vector2(FireCentre.x - ButtonRadius * 1.25f, FireCentre.y - ButtonRadius * 2.05f);
        }
    }
}
