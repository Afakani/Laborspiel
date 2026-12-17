using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Anzeige der Einführung: Zielkasten oben („EINFÜHRUNG 3/9“ und Aufgabe) und ein Pfeil, der auf die Zielstation
    /// zeigt (über der Station mit Entfernung, außerhalb des Bildes am Rand in Blickrichtung). Ein neuer Schritt
    /// blinkt kurz auf. Vor großen Panels (Bestellung, Logbuch) tritt der Kasten zurück. Nach der Einführung zeigt er
    /// in den ersten Plänen den nächsten Arbeitsschritt (NextStepLogic, ohne Aufblinken).
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        [SerializeField] GameObject box;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text text;
        [SerializeField] RectTransform marker;
        [SerializeField] RectTransform arrow;
        [SerializeField] TMP_Text distance;
        [SerializeField] float markerHeight = 2.6f;
        [SerializeField] float edgeMargin = 70f;
        [Tooltip("Oberer Bereich (Canvas-Einheiten) bleibt für Leiste, Chips und Einführungskasten frei")]
        [SerializeField] float topReserve = 300f;
        [SerializeField] float bobAmp = 8f;
        [SerializeField] float bobFreq = 4f;
        [SerializeField] Image frame;
        [SerializeField] Color flashColor = new Color(1f, 0.85f, 0.3f, 1f);
        [SerializeField] float flashSec = 1.2f;
        [SerializeField] float flashScale = 0.06f;

        string shownKey = "";
        Transform target;
        Camera cam;
        RectTransform canvasRect;
        Color frameColor;
        float flash;
        Chamber chamber;

        /// <summary>Ziel des aktuellen Schritts (für die Bodenpfeile), sonst null.</summary>
        public Transform Target => target;
        /// <summary>Sollen Hinweise im Raum gezeigt werden (Einführung aktiv, Spiel läuft, kein Panel offen)?</summary>
        public bool Guiding { get; private set; }

        void Start()
        {
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;
            if (frame != null) frameColor = frame.color;
            box.SetActive(false);
            marker.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var dc = DayCycle.Instance;
            if (gm == null || dc == null) return;
            var s = gm.State;
            bool tutorial = dc.Mode == DayMode.Play && TutorialLogic.Active(s, gm.Config);
            bool hint = !tutorial && dc.Mode == DayMode.Play && s.hint != null;
            // Nach dem Tutorial keinen dauerhaften grünen "NÄCHSTER SCHRITT"-Kasten mehr anzeigen (D215)
            string next = null;
            bool active = tutorial || hint;
            // Schlüssel des Inhalts: Schritt der Einführung, Id des Hinweises oder nächster Arbeitsschritt
            string key = tutorial ? "step" + s.tutorialStep : hint ? "hint" + s.hint : next != null ? "next" + next : "";
            if (key != shownKey)
            {
                shownKey = key;
                if (tutorial) Fill(gm, s.tutorialStep);
                else if (hint) FillHint(gm, s.hint);
                else if (next != null) FillNext(gm, next);
                if (tutorial || hint) flash = 1f;
            }
            if (tutorial && TutorialLogic.IsStep(s, gm.Config, "mix"))
                UpdateMixLiveText(s, gm.Config);
            // große Panels überdecken den Kasten nicht
            string open = PanelBase.OpenId;
            bool covered = open == "order" || open == "logbook" || open == "canteen" || open == "dayStart";
            if (box.activeSelf != (active && !covered)) box.SetActive(active && !covered);
            Flash();
            Guiding = active && !gm.Clock.Paused && !gm.PanelOpen && target != null;
            UpdateMarker(active && !gm.Clock.Paused && !gm.PanelOpen);
        }

        /// <summary>Neuer Schritt: Rahmen leuchtet golden auf, Kasten federt kurz.</summary>
        void Flash()
        {
            if (flash <= 0f || frame == null) return;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime / flashSec);
            float pulse = flash * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 14f));
            frame.color = Color.Lerp(frameColor, flashColor, pulse);
            box.transform.localScale = Vector3.one * (1f + flashScale * flash * flash);
        }

        void Fill(GameManager gm, int step)
        {
            var t = gm.Texts;
            title.text = t.Format("ui.tutorial.title", ("n", step + 1), ("max", gm.Config.tutorial.steps.Length));
            // Platzhalter: Pflicht-Mischung {a}/{b}/{c}, empfohlene Bestellung {list}
            var cfg = gm.Config;
            var d = cfg.tutorial.mixDose;
            var order = OrderLogic.Recommended(gm.State, cfg, false);
            string list = order != null && DayCycle.Instance != null ? OrderLogic.List(order, DayCycle.Instance.ItemNames()) : "";
            text.text = t.Format($"ui.tutorial.steps[{step}].text", ("a", d.Length > 0 ? d[0] : 0), ("b", d.Length > 1 ? d[1] : 0),
                ("c", d.Length > 2 ? d[2] : 0), ("list", list));
            target = FindTarget(cfg.tutorial.steps[step].target);
        }

        string lastMixHint;

        /// <summary>Live-Text im Misch-Schritt synchron zum grünen X-Ray-Highlight (D212).</summary>
        void UpdateMixLiveText(GameState s, GameConfig cfg)
        {
            var reqOpt = TutorialLogic.RequiredMix(s, cfg);
            if (!reqOpt.HasValue) return;
            var req = reqOpt.Value;
            string msg;
            if (s.mixOutput != null)
                msg = "MISCHSTATION: Fertigen Serum-Tank rechts am Auslass anklicken (Linksklick)!";
            else if (MixingLogic.IsMixing(s))
                msg = "MISCHSTATION: Kessel mischt … kurz warten, dann rechts den Tank nehmen.";
            else if (s.mix.A > req.A || s.mix.B > req.B || s.mix.C > req.C)
                msg = "MISCHSTATION: Zu viel dosiert – klicke links auf RESET und starte neu.";
            else if (s.mix.A < req.A)
                msg = $"MISCHSTATION: Klicke grün markierten Hebel WACHSTUM ({s.mix.A}/{req.A}) · ERTRAG ({s.mix.B}/{req.B}) · SCHUTZ ({s.mix.C}/{req.C}).";
            else if (s.mix.B < req.B)
                msg = $"MISCHSTATION: Klicke grün markierten Hebel ERTRAG ({s.mix.B}/{req.B}) · WACHSTUM OK · SCHUTZ ({s.mix.C}/{req.C}).";
            else if (s.mix.C < req.C)
                msg = $"MISCHSTATION: Klicke grün markierten Hebel SCHUTZ ({s.mix.C}/{req.C}) · WACHSTUM OK · ERTRAG OK.";
            else
                msg = "MISCHSTATION: Alle 3 Stoffe drin! Jetzt grün markierten Knopf MISCHEN klicken (Linksklick).";

            if (msg != lastMixHint)
            {
                lastMixHint = msg;
                text.text = msg;
            }
        }

        /// <summary>Hinweis bei erstem Auftreten: Titel „HINWEIS“, Text und Ziel aus tutorial.hints.</summary>
        void FillHint(GameManager gm, string id)
        {
            var t = gm.Texts;
            title.text = t.Get("ui.tutorial.hintTitle");
            text.text = t.Get($"ui.tutorial.hints.{id}");
            var h = HintLogic.Find(id, gm.Config);
            target = h != null ? FindTarget(h.target) : null;
        }

        NextStepLogic.Context NextContext()
        {
            if (chamber == null) chamber = FindAnyObjectByType<Chamber>();
            if (chamber == null) return new NextStepLogic.Context { animal = AnimalState.Empty };
            return new NextStepLogic.Context
            {
                animal = chamber.State,
                dosed = chamber.Stats.dose.Total > 0 || chamber.IsUltimate
            };
        }

        /// <summary>Nächster Arbeitsschritt: Titel „NÄCHSTER SCHRITT“, Text und Ziel aus tutorial.nextSteps.</summary>
        void FillNext(GameManager gm, string id)
        {
            var t = gm.Texts;
            title.text = t.Get("ui.tutorial.nextTitle");
            text.text = t.Get($"ui.tutorial.next.{id}");
            var n = NextStepLogic.Find(id, gm.Config);
            target = n != null ? FindTarget(n.target) : null;
        }

        /// <summary>Ziel einmal pro Schritt suchen (nicht jedes Bild): Station_&lt;id&gt; oder die Kammer.</summary>
        static Transform FindTarget(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id == "inspector") return InspectorEntry();
            if (id == "chamber")
            {
                var c = FindAnyObjectByType<Chamber>();
                return c != null ? c.transform : null;
            }
            var go = GameObject.Find("Station_" + id);
            return go != null ? go.transform : null;
        }

        static Transform entry;

        /// <summary>Punkt, an dem der Kommissar die Halle betritt (rechts, inspector.startX / pathZ).</summary>
        static Transform InspectorEntry()
        {
            if (entry != null) return entry;
            var c = GameManager.Instance.Config.inspector;
            entry = new GameObject("InspectorEntry").transform;
            entry.position = LayoutConfig.ToUnity(c.startX, 0f, c.pathZ);
            return entry;
        }

        void UpdateMarker(bool show)
        {
            if (cam == null) cam = Camera.main;
            if (!show || target == null || cam == null)
            {
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                return;
            }
            if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);

            var world = target.position + Vector3.up * markerHeight;
            var sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) sp = new Vector3(Screen.width - sp.x, Screen.height - sp.y, 0f);
            float topM = Mathf.Max(edgeMargin, topReserve * canvasRect.localScale.y);
            bool inside = !behind && sp.x > edgeMargin && sp.x < Screen.width - edgeMargin && sp.y > edgeMargin && sp.y < Screen.height - topM;

            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 pos = sp;
            float angle;
            if (inside)
            {
                // über der Station: Pfeil zeigt nach unten und wippt
                pos.y += Mathf.Sin(Time.unscaledTime * bobFreq) * bobAmp;
                angle = 180f;
            }
            else
            {
                // am Bildrand in Richtung des Ziels
                var dir = ((Vector2)sp - center).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
                float kx = (Screen.width * 0.5f - edgeMargin) / Mathf.Max(0.001f, Mathf.Abs(dir.x));
                float ky = (Screen.height * 0.5f - (dir.y > 0f ? topM : edgeMargin)) / Mathf.Max(0.001f, Mathf.Abs(dir.y));
                pos = center + dir * Mathf.Min(kx, ky);
                angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pos, null, out var local);
            marker.anchoredPosition = local;
            arrow.localEulerAngles = new Vector3(0f, 0f, angle);
            var flat = target.position - cam.transform.position;
            flat.y = 0f;
            distance.text = GameManager.Instance.Texts.Format("ui.tutorial.distance", ("m", Mathf.RoundToInt(flat.magnitude)));
        }
    }
}
