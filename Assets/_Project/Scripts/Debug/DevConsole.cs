using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PlanErfuellt
{
    /// <summary>
    /// Entwicklerkonsole (F12, D243), nur im Editor und in Development Builds: Befehle eintippen und besondere Ereignisse
    /// sofort auslösen. Das Spiel läuft dahinter weiter, die Spieltasten sind solange gesperrt. Befehle in DevCommands.
    /// Reines Entwicklerwerkzeug, deshalb stehen die Texte hier im Code und nicht in der Text-JSON.
    /// </summary>
    public class DevConsole : MonoBehaviour
    {
        const int MaxLines = 400, MaxInput = 120;
        const float HeightShare = 0.38f;

        static readonly Color Back = new Color(0.05f, 0.06f, 0.05f, 0.86f);
        static readonly Color Typed = new Color(0.95f, 0.78f, 0.35f);
        static readonly Color Answer = new Color(0.86f, 0.9f, 0.84f);
        static readonly Color Bad = new Color(1f, 0.45f, 0.38f);

        readonly List<(string text, Color color)> lines = new List<(string, Color)>();
        readonly List<string> history = new List<string>();
        ConsoleRegistry registry;
        string input = "";
        int historyAt;
        Vector2 scroll;
        bool toBottom;
        int caret;
        float repeatAt;
        Keyboard typing;
        GUIStyle text, field;

        public bool IsOpen { get; private set; }
        public ConsoleRegistry Registry => registry;

        void Awake()
        {
            if (!Debug.isDebugBuild) { Destroy(this); return; }
            registry = new ConsoleRegistry();
            DevCommands.Register(registry, () => lines.Clear());
            Print("Entwicklerkonsole. hilfe zeigt alle Befehle, hilfe direktor nur eine Gruppe.", Answer);
            Print("TAB ergänzt, Pfeil hoch holt den letzten Befehl, F12 oder Esc schließt.", Answer);
            Print("Achtung: Im normalen Spiel werden geändertes Geld, Plan und Vorrat beim nächsten Schichtbeginn gespeichert. Im Kreativmodus nicht.", Typed);
        }

        void OnDisable() => SetOpen(false);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f12Key.wasPressedThisFrame) SetOpen(!IsOpen);
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            if (!IsOpen) return;
            Keys(kb);
            if (!IsOpen) return;
            // Tippen ist kein Leerlauf, und Enter darf keinen Menüknopf auslösen
            if (DayCycle.Instance != null) DayCycle.Instance.DebugResetIdle();
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            if (typing != null) typing.onTextInput -= OnChar;
            typing = open ? Keyboard.current : null;
            if (typing != null) typing.onTextInput += OnChar;
            InputReader.Blocked = open;
            SetInput("");
            historyAt = history.Count;
            toBottom = true;
        }

        /// <summary>Eine Zeile ausführen und die Antwort anzeigen.</summary>
        public string Run(string line)
        {
            line = line.Trim();
            if (line.Length == 0) return "";
            if (history.Count == 0 || history[history.Count - 1] != line) history.Add(line);
            historyAt = history.Count;
            Print("> " + line, Typed);
            string answer = registry.Execute(line, out bool closes);
            if (answer.Length > 0) Print(answer.TrimStart('!'), answer.StartsWith("!") ? Bad : Answer);
            if (closes) SetOpen(false);
            return answer;
        }

        void Print(string s, Color c)
        {
            foreach (var l in s.Split('\n')) lines.Add((l, c));
            if (lines.Count > MaxLines) lines.RemoveRange(0, lines.Count - MaxLines);
            toBottom = true;
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            GUI.depth = -1000;
            int size = Mathf.Max(13, Mathf.RoundToInt(Screen.height / 58f));
            if (text == null)
            {
                var font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, size);
                text = new GUIStyle(GUI.skin.label) { font = font, wordWrap = true, richText = false, margin = new RectOffset(), padding = new RectOffset() };
                field = new GUIStyle(text) { wordWrap = false };
            }
            text.fontSize = field.fontSize = size;

            float pad = size * 0.7f, row = size * 1.9f, h = Screen.height * HeightShare;
            // Unten, damit man den Direktor oben am Geländer sieht
            float top = Screen.height - h;
            var old = GUI.color;
            GUI.color = Back;
            GUI.DrawTexture(new Rect(0f, top, Screen.width, h), Texture2D.whiteTexture);
            GUI.color = old;

            GUILayout.BeginArea(new Rect(pad, top + pad, Screen.width - 2f * pad, h - row - 2f * pad));
            if (toBottom) scroll.y = float.MaxValue;
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var (line, color) in lines)
            {
                text.normal.textColor = text.hover.textColor = color;
                GUILayout.Label(line.Length > 0 ? line : " ", text);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (Event.current.type == EventType.Repaint) toBottom = false;

            // Eigene Eingabezeile statt des IMGUI-Textfelds: Die Buchstaben kommen aus dem neuen Eingabesystem (OnChar)
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            field.normal.textColor = field.hover.textColor = Typed;
            var box = new Rect(pad, Screen.height - row - pad * 0.5f, Screen.width - 2f * pad, row);
            GUI.Label(box, "> " + input, field);
            if (blink) GUI.Label(box, new string(' ', caret + 2) + "_", text);
        }

        /// <summary>Löschen, Einfügen, Enter, TAB und Pfeiltasten.</summary>
        void Keys(Keyboard kb)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                string line = input;
                SetInput("");
                Run(line);
            }
            else if (kb.tabKey.wasPressedThisFrame) Complete();
            else if (kb.homeKey.wasPressedThisFrame) caret = 0;
            else if (kb.endKey.wasPressedThisFrame) caret = input.Length;
            else if (kb.ctrlKey.isPressed && kb.vKey.wasPressedThisFrame) Insert(GUIUtility.systemCopyBuffer);
            else if (Held(kb.upArrowKey)) Recall(-1);
            else if (Held(kb.downArrowKey)) Recall(1);
            else if (Held(kb.leftArrowKey)) caret = Mathf.Max(0, caret - 1);
            else if (Held(kb.rightArrowKey)) caret = Mathf.Min(input.Length, caret + 1);
            else if (Held(kb.backspaceKey) && caret > 0) input = input.Remove(--caret, 1);
            else if (Held(kb.deleteKey) && caret < input.Length) input = input.Remove(caret, 1);
        }

        /// <summary>Taste gedrückt, bei langem Halten wiederholt.</summary>
        bool Held(KeyControl key)
        {
            if (key.wasPressedThisFrame)
            {
                repeatAt = Time.unscaledTime + 0.4f;
                return true;
            }
            if (!key.isPressed || Time.unscaledTime < repeatAt) return false;
            repeatAt = Time.unscaledTime + 0.04f;
            return true;
        }

        void OnChar(char c) => Insert(c.ToString());

        void Insert(string s)
        {
            foreach (char c in s)
            {
                if (char.IsControl(c) || input.Length >= MaxInput) continue;
                input = input.Insert(caret++, c.ToString());
            }
        }

        void SetInput(string s)
        {
            input = s;
            caret = s.Length;
        }

        void Recall(int step)
        {
            if (history.Count == 0) return;
            historyAt = Mathf.Clamp(historyAt + step, 0, history.Count);
            SetInput(historyAt < history.Count ? history[historyAt] : "");
        }

        void Complete()
        {
            string before = input;
            SetInput(registry.Complete(input, out var matches));
            if (matches.Count > 1 && input == before) Print(string.Join("   ", matches), Answer);
        }
    }
}
