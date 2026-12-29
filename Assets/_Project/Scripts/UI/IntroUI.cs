using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Hauptmenü als Plakat (links dunkler Beton mit Titel, Parole und Menüzeilen, rechts der Direktor im Halbdunkel, D220):
    /// Weiterspielen (nur mit Spielstand), Neues Spiel, Einstellungen, Beenden. „Neues Spiel“ startet die
    /// Eröffnungsszene (D221): Der Direktor gibt den Auftrag Satz für Satz (ui.intro.lines), der Text läuft mit seiner
    /// Stimme ein. „Weiter“ zeigt erst den ganzen Satz, dann den nächsten; am Ende „Für den Plan!“ (mit Einführung).
    /// </summary>
    public class IntroUI : MonoBehaviour
    {
        [Header("Hauptmenü")]
        [SerializeField] GameObject menuRoot;
        [SerializeField] TMP_Text menuTitle;
        [SerializeField] TMP_Text slogan;
        [SerializeField] TMP_Text caption;
        [SerializeField] TMP_Text footer;
        [SerializeField] Button cont;
        [SerializeField] Button newGame;
        Button levelMode;
        Button creativeMode;
        [SerializeField] Button settings;
        [SerializeField] Button quit;

        [Header("Eröffnungsszene")]
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text body;
        [SerializeField] Button start;
        [SerializeField] TMP_Text startLabel;
        [SerializeField] Button back;
        [SerializeField] Button startNoTutorial;
        [SerializeField] IntroDirector speaker;
        [SerializeField] TMP_Text controls;
        [SerializeField] float charsPerSec = 32f;
        [Tooltip("Pause nach Satzzeichen in s")]
        [SerializeField] float sentencePause = 0.35f;

        bool shown, briefing;
        int page, syllableAt;
        float typed, pause, spokenRate;

        void Awake()
        {
            start.onClick.AddListener(() =>
            {
                if (Typing) FinishLine();
                else if (page < PageCount - 1) ShowPage(page + 1);
                else DayCycle.Instance.StartFromIntro(true);
            });
            startNoTutorial.onClick.AddListener(() => DayCycle.Instance.StartFromIntro(false));
            back.onClick.AddListener(() =>
            {
                if (page > 0) ShowPage(page - 1);
                else ShowBriefing(false);
            });
            // Kreativ-Modus: eigener Knopf direkt über „Neues Spiel“ (D174, Level-Modus auf Wunsch entfernt D208)
            creativeMode = Instantiate(newGame, newGame.transform.parent);
            creativeMode.name = "CreativeMode";
            creativeMode.onClick.RemoveAllListeners();
            creativeMode.transform.SetSiblingIndex(newGame.transform.GetSiblingIndex());
            creativeMode.onClick.AddListener(() => DayCycle.Instance.StartCreativeMode());
            newGame.onClick.AddListener(() => ShowBriefing(true));
            cont.onClick.AddListener(() =>
            {
                if (!DayCycle.Instance.ContinueSaved()) cont.gameObject.SetActive(false);
            });
            settings.onClick.AddListener(() => SettingsUI.Instance.Open());
            quit.onClick.AddListener(Quit);
            menuRoot.SetActive(false);
            root.SetActive(false);
        }

        void Update()
        {
            var dc = DayCycle.Instance;
            bool want = dc != null && dc.Mode == DayMode.Intro;
            if (want != shown)
            {
                shown = want;
                if (want)
                {
                    Fill();
                    ShowBriefing(false);
                }
                else
                {
                    menuRoot.SetActive(false);
                    root.SetActive(false);
                    AudioService.Instance?.StopDirector();
                }
            }
            // Esc in der Besprechung: zurück ins Hauptmenü
            if (shown && briefing && InputReader.PausePressed && (SettingsUI.Instance == null || !SettingsUI.Instance.IsOpen))
                ShowBriefing(false);
            if (shown && briefing) TypeLine(Time.unscaledDeltaTime);
        }

        bool Typing => body.maxVisibleCharacters < body.textInfo.characterCount;

        /// <summary>Satz einlaufen lassen; alle paar Zeichen brummt der Direktor eine Silbe.</summary>
        void TypeLine(float dt)
        {
            bool talking = AudioService.Instance != null && AudioService.Instance.DirectorTalking;
            speaker.Speaking = talking || Typing && pause <= 0f && spokenRate <= 0f;
            if (!Typing) return;
            // Mit Stimme (D234): Der Text läuft im Tempo der Aufnahme mit
            if (spokenRate > 0f)
            {
                typed += dt * spokenRate;
                body.maxVisibleCharacters = Mathf.Min((int)typed, body.textInfo.characterCount);
                return;
            }
            if (pause > 0f)
            {
                pause -= dt;
                return;
            }
            int before = body.maxVisibleCharacters;
            typed += dt * charsPerSec;
            int now = Mathf.Min((int)typed, body.textInfo.characterCount);
            for (int i = before; i < now; i++)
            {
                char c = body.textInfo.characterInfo[i].character;
                if (c != '.' && c != '!' && c != '?' && c != '…') continue;
                pause = sentencePause;
                typed = now = i + 1;
            }
            body.maxVisibleCharacters = now;
            if (now < syllableAt) return;
            syllableAt = now + GameManager.Instance.Config.audio.grumbleCharsPerSyllable;
            if (AudioService.Instance != null) AudioService.Instance.GrumbleSyllable();
        }

        void FinishLine()
        {
            body.maxVisibleCharacters = body.textInfo.characterCount;
            speaker.Speaking = false;
        }

        void ShowBriefing(bool on)
        {
            briefing = on;
            menuRoot.SetActive(!on);
            root.SetActive(on);
            if (on) ShowPage(0);
            else AudioService.Instance?.StopDirector();
        }

        static int PageCount => GameManager.Instance.Texts.Count("ui.intro.lines");

        /// <summary>Ein Satz des Direktors mit „Weiter“ bzw. „Für den Plan!“.</summary>
        void ShowPage(int p)
        {
            var t = GameManager.Instance.Texts;
            int n = PageCount;
            page = Mathf.Clamp(p, 0, n - 1);
            subtitle.text = t.Format("ui.intro.pageOf", ("n", page + 1), ("max", n));
            body.text = t.Get($"ui.intro.lines[{page}]");
            body.maxVisibleCharacters = 0;
            body.ForceMeshUpdate();
            typed = pause = 0f;
            syllableAt = 0;
            float sec = AudioService.Instance != null ? AudioService.Instance.SpeakDirector(t.Get($"ui.intro.lines[{page}]"), false) : 0f;
            spokenRate = sec > 0f ? body.textInfo.characterCount / sec : 0f;
            startLabel.text = t.Get(page < n - 1 ? "ui.intro.next" : "ui.intro.start");
        }

        void Fill()
        {
            var gm = GameManager.Instance;
            var t = gm.Texts;
            menuTitle.text = t.Get("ui.intro.title");
            slogan.text = t.Get("ui.signs.wallSlogan");
            caption.text = t.Get("ui.signs.directorCaption");
            footer.text = t.Get("ui.menu.footer");
            Label(newGame, t.Get("ui.menu.newGame"));
            Label(creativeMode, t.Get("ui.menu.creativeMode"));
            Label(settings, t.Get("ui.intro.settings"));
            Label(quit, t.Get("ui.intro.quit"));
            // Weiterspielen nur mit gültigem Spielstand, mit Tag und Plan
            var save = SaveGame.Load();
            cont.gameObject.SetActive(save != null);
            if (save != null)
                Label(cont, t.Format("ui.intro.continue", ("day", save.state.dayNum + 1), ("plan", save.state.planIdx + 1), ("max", gm.Config.day.plans)));

            title.text = t.Get("ui.signs.directorCaption");
            controls.text = t.Get("ui.intro.controls");
            Label(back, t.Get("ui.menu.back"));
            Label(startNoTutorial, t.Get("ui.intro.startNoTutorial"));
        }

        static void Label(Button b, string text) => b.GetComponentInChildren<TMP_Text>().text = text;

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
