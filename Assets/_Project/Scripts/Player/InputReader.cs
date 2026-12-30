using UnityEngine;
using UnityEngine.InputSystem;

namespace PlanErfuellt
{
    /// <summary>
    /// Liest die projektweiten Input Actions (Settings/PlanErfuellt_Input, Maps „Player“ und „Build“).
    /// Einziger Ort, an dem Aktionsnamen stehen.
    /// </summary>
    public static class InputReader
    {
        static InputAction move, turn, look, interact, pause, antidote, logbook, build, mute, confirm, capture, sprint, jump;
        static InputAction point, place, deselect, sell;
        static readonly InputAction[] tools = new InputAction[5];
        static bool ready;

        static void Init()
        {
            if (ready) return;
            var a = InputSystem.actions;
            if (a == null)
            {
                Debug.LogError("InputReader: Keine projektweiten Input Actions gesetzt.");
                return;
            }
            // eigene Tastenbelegung aus den Einstellungen
            string overrides = GameSettings.Bindings;
            if (!string.IsNullOrEmpty(overrides)) a.LoadBindingOverridesFromJson(overrides);
            move = a.FindAction("Player/Move", true);
            turn = a.FindAction("Player/Turn", true);
            look = a.FindAction("Player/Look", true);
            interact = a.FindAction("Player/Interact", true);
            pause = a.FindAction("Player/Pause", true);
            antidote = a.FindAction("Player/Antidote", true);
            logbook = a.FindAction("Player/Logbook", true);
            build = a.FindAction("Player/Build", true);
            mute = a.FindAction("Player/Mute", true);
            confirm = a.FindAction("Player/Confirm", true);
            capture = a.FindAction("Player/CaptureMouse", true);
            sprint = a.FindAction("Player/Sprint", true);
            jump = a.FindAction("Player/Jump", true);
            a.FindActionMap("Player", true).Enable();
            point = a.FindAction("Build/Point", true);
            place = a.FindAction("Build/Place", true);
            deselect = a.FindAction("Build/Deselect", true);
            sell = a.FindAction("Build/Sell", true);
            for (int i = 0; i < tools.Length; i++) tools[i] = a.FindAction("Build/Tool" + (i + 1), true);
            a.FindActionMap("Build", true).Enable();
            ready = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            ready = false;
            TestMove = null;
            TestInteract = null;
            TestUse = null;
            TestSprint = null;
            CursorLockedFrame = -1;
            blocked = false;
            unblockedFrame = -1;
        }

        static bool blocked;
        static int unblockedFrame = -1;
        /// <summary>Spieltasten gesperrt, solange die Entwicklerkonsole offen ist (und in dem Frame, in dem sie zugeht).</summary>
        public static bool Blocked
        {
            get => blocked || Time.frameCount == unblockedFrame;
            set
            {
                if (blocked && !value) unblockedFrame = Time.frameCount;
                blocked = value;
            }
        }
        static bool Active => ready && !Blocked;

        /// <summary>Nur für automatisierte Tests: ersetzt die Laufeingabe, solange gesetzt.</summary>
        public static Vector2? TestMove { get; set; }
        /// <summary>Nur für automatisierte Tests: ersetzt „F gehalten“, solange gesetzt.</summary>
        public static bool? TestInteract { get; set; }
        /// <summary>Nur für automatisierte Tests: ersetzt „Linksklick gehalten“, solange gesetzt.</summary>
        public static bool? TestUse { get; set; }
        /// <summary>Nur für automatisierte Tests: ersetzt „Shift gehalten“, solange gesetzt.</summary>
        public static bool? TestSprint { get; set; }
        /// <summary>Frame, in dem der Mauszeiger gerade erst gefangen wurde (verhindert Fehlklick beim Reinklicken).</summary>
        public static int CursorLockedFrame { get; set; } = -1;

        /// <summary>x = seitwärts, y = vorwärts.</summary>
        public static Vector2 Move { get { if (TestMove.HasValue) return TestMove.Value; Init(); return Active ? move.ReadValue<Vector2>() : Vector2.zero; } }
        /// <summary>-1 = links drehen (Q), +1 = rechts (E).</summary>
        public static float Turn { get { Init(); return Active ? turn.ReadValue<float>() : 0f; } }
        /// <summary>Mausbewegung in Pixeln seit dem letzten Frame.</summary>
        public static Vector2 LookDelta { get { Init(); return Active ? look.ReadValue<Vector2>() : Vector2.zero; } }

        /// <summary>Aufheben/Einsetzen (F gehalten).</summary>
        public static bool InteractHeld { get { if (TestInteract.HasValue) return TestInteract.Value; Init(); return Active && interact.IsPressed(); } }
        /// <summary>Bedienen/Hebel/Knöpfe (Linksklick gehalten bei gefangenem Mauszeiger; in Tests fällt TestInteract als Fallback ein).</summary>
        public static bool UseHeld
        {
            get
            {
                if (TestUse.HasValue) return TestUse.Value;
                if (TestInteract.HasValue) return TestInteract.Value;
                Init();
                return Active && Cursor.lockState == CursorLockMode.Locked && Time.frameCount != CursorLockedFrame && capture.IsPressed();
            }
        }
        /// <summary>Sprinten (Shift gehalten).</summary>
        public static bool SprintHeld { get { if (TestSprint.HasValue) return TestSprint.Value; Init(); return Active && sprint.IsPressed(); } }
        /// <summary>Springen (Leertaste), sofern in den Einstellungen nicht abgeschaltet.</summary>
        public static bool JumpPressed { get { Init(); return Active && GameSettings.JumpEnabled && jump.WasPressedThisFrame(); } }
        public static bool InteractPressed { get { Init(); return Active && interact.WasPressedThisFrame(); } }
        public static bool PausePressed { get { Init(); return Active && pause.WasPressedThisFrame(); } }
        public static bool AntidotePressed { get { Init(); return Active && antidote.WasPressedThisFrame(); } }
        public static bool LogbookPressed { get { Init(); return Active && logbook.WasPressedThisFrame(); } }
        public static bool BuildPressed { get { Init(); return Active && build.WasPressedThisFrame(); } }
        public static bool MutePressed { get { Init(); return Active && mute.WasPressedThisFrame(); } }
        public static bool ConfirmPressed { get { Init(); return Active && confirm.WasPressedThisFrame(); } }
        public static bool CapturePressed { get { Init(); return Active && capture.WasPressedThisFrame(); } }

        // ---------- Baumodus ----------
        /// <summary>Mausposition in Bildschirmpixeln.</summary>
        public static Vector2 Point { get { Init(); return Active ? point.ReadValue<Vector2>() : Vector2.zero; } }
        public static bool PlacePressed { get { Init(); return Active && place.WasPressedThisFrame(); } }
        public static bool DeselectPressed { get { Init(); return Active && deselect.WasPressedThisFrame(); } }
        public static bool SellPressed { get { Init(); return Active && sell.WasPressedThisFrame(); } }
        /// <summary>Werkzeug-Taste 1..4 in diesem Frame gedrückt? Liefert den Index oder −1.</summary>
        public static int ToolPressed
        {
            get
            {
                Init();
                if (!Active) return -1;
                for (int i = 0; i < tools.Length; i++)
                    if (tools[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }
    }
}
