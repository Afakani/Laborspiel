using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Einstellungen (Phase 12): Lautstärke Gesamt/Musik/Effekte, Mausempfindlichkeit, Kamerawackeln, Grafik Hoch/Mittel/Niedrig, Vollbild/Fenster,
    /// Springen an/aus, Gruselmodus an/aus, Tastenbelegung (eigenes Fenster), Ton an/aus.
    /// Geöffnet aus Hauptmenü und Pause; Werte sofort in GameSettings. Esc/P schließt nur das Fenster.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        public static SettingsUI Instance { get; private set; }

        [SerializeField] GameObject root;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text[] labels = new TMP_Text[9];
        [SerializeField] Slider master, music, sfx, mouse, shake;
        [SerializeField] Button graphicsHigh, graphicsMedium, graphicsLow, fullscreen, windowed, jumpOn, jumpOff, creepyOn, creepyOff, keys, sound, back;
        [SerializeField] Color selectedColor = new Color(0.55f, 1f, 0.45f);
        [SerializeField] Color normalColor = new Color(0.96f, 0.93f, 0.82f);

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            Instance = this;
            root.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            var t = gm.Texts;
            var s = gm.Config.settings;
            title.text = t.Get("ui.settings.title");
            string[] names = { "master", "music", "sfx", "mouse", "shake", "graphics", "display", "jump", "creepy" };
            for (int i = 0; i < labels.Length && i < names.Length; i++) labels[i].text = t.Get("ui.settings." + names[i]);
            Label(graphicsHigh, t.Get("ui.settings.high"));
            Label(graphicsMedium, t.Get("ui.settings.medium"));
            Label(graphicsLow, t.Get("ui.settings.low"));
            Label(fullscreen, t.Get("ui.settings.fullscreen"));
            Label(windowed, t.Get("ui.settings.windowed"));
            Label(back, t.Get("ui.settings.back"));
            Label(jumpOn, t.Get("ui.settings.on"));
            Label(jumpOff, t.Get("ui.settings.off"));
            Label(creepyOn, t.Get("ui.settings.on"));
            Label(creepyOff, t.Get("ui.settings.off"));
            Label(keys, t.Get("ui.settings.keys"));
            foreach (var sl in new[] { master, music, sfx, shake }) Range(sl, 0f, 1f);
            Range(mouse, s.mouseMin, s.mouseMax);
            master.onValueChanged.AddListener(v => GameSettings.Master = v);
            music.onValueChanged.AddListener(v => GameSettings.Music = v);
            sfx.onValueChanged.AddListener(v => GameSettings.Sfx = v);
            mouse.onValueChanged.AddListener(v => GameSettings.Mouse = v);
            shake.onValueChanged.AddListener(v => GameSettings.Shake = v);
            graphicsHigh.onClick.AddListener(() => GameSettings.Quality = GameSettings.QualityHigh);
            graphicsMedium.onClick.AddListener(() => GameSettings.Quality = GameSettings.QualityMedium);
            graphicsLow.onClick.AddListener(() => GameSettings.Quality = GameSettings.QualityLow);
            fullscreen.onClick.AddListener(() => GameSettings.Fullscreen = true);
            windowed.onClick.AddListener(() => GameSettings.Fullscreen = false);
            sound.onClick.AddListener(() => GameSettings.Muted = !GameSettings.Muted);
            jumpOn.onClick.AddListener(() => GameSettings.JumpEnabled = true);
            jumpOff.onClick.AddListener(() => GameSettings.JumpEnabled = false);
            creepyOn.onClick.AddListener(() => GameSettings.Creepy = true);
            creepyOff.onClick.AddListener(() => GameSettings.Creepy = false);
            keys.onClick.AddListener(() => { if (KeyBindingsUI.Instance != null) KeyBindingsUI.Instance.Open(); });
            back.onClick.AddListener(Close);
            GameSettings.Changed += Refresh;
        }

        void OnDisable() => GameSettings.Changed -= Refresh;

        static void Range(Slider s, float min, float max)
        {
            s.wholeNumbers = false;
            s.minValue = min;
            s.maxValue = max;
        }

        static void Label(Button b, string text) => b.GetComponentInChildren<TMP_Text>().text = text;

        public void Open()
        {
            root.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (KeyBindingsUI.Instance != null && KeyBindingsUI.Instance.IsOpen) return;
            root.SetActive(false);
        }

        void Update()
        {
            // offenes Tastenfenster schließt Esc zuerst
            if (IsOpen && InputReader.PausePressed && (KeyBindingsUI.Instance == null || (!KeyBindingsUI.Instance.IsOpen && !KeyBindingsUI.Instance.ClosedThisFrame))) Close();
        }

        void Refresh()
        {
            if (!IsOpen) return;
            master.SetValueWithoutNotify(GameSettings.Master);
            music.SetValueWithoutNotify(GameSettings.Music);
            sfx.SetValueWithoutNotify(GameSettings.Sfx);
            mouse.SetValueWithoutNotify(GameSettings.Mouse);
            shake.SetValueWithoutNotify(GameSettings.Shake);
            // gewählte Grafikstufe farbig hervorheben
            int q = GameSettings.Quality;
            graphicsHigh.GetComponentInChildren<TMP_Text>().color = q == GameSettings.QualityHigh ? selectedColor : normalColor;
            graphicsMedium.GetComponentInChildren<TMP_Text>().color = q == GameSettings.QualityMedium ? selectedColor : normalColor;
            graphicsLow.GetComponentInChildren<TMP_Text>().color = q == GameSettings.QualityLow ? selectedColor : normalColor;
            bool full = GameSettings.Fullscreen;
            fullscreen.GetComponentInChildren<TMP_Text>().color = full ? selectedColor : normalColor;
            windowed.GetComponentInChildren<TMP_Text>().color = full ? normalColor : selectedColor;
            bool jump = GameSettings.JumpEnabled;
            jumpOn.GetComponentInChildren<TMP_Text>().color = jump ? selectedColor : normalColor;
            jumpOff.GetComponentInChildren<TMP_Text>().color = jump ? normalColor : selectedColor;
            bool creepy = GameSettings.Creepy;
            creepyOn.GetComponentInChildren<TMP_Text>().color = creepy ? selectedColor : normalColor;
            creepyOff.GetComponentInChildren<TMP_Text>().color = creepy ? normalColor : selectedColor;
            Label(sound, GameManager.Instance.Texts.Get(GameSettings.Muted ? "ui.hud.btnSoundOff" : "ui.hud.btnSoundOn"));
        }
    }
}
