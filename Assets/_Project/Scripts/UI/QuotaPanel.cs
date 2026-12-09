using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Quoten-Panel links (GDD 7.6, Prototyp quotaEl/currentHint): Plan und Status, Milch/Eier/Fleisch mit Balken,
    /// Sonderwunsch mit Countdown, Sonderauftrag, dazu der passende Hinweis (Einführung, Krisen, nächster Schritt).
    /// </summary>
    public class QuotaPanel : MonoBehaviour
    {
        [System.Serializable]
        public class GoodRow
        {
            public TMP_Text label;
            public TMP_Text value;
            public Image fill;
        }

        [SerializeField] GameObject root;
        [SerializeField] Image frame;
        [SerializeField] TMP_Text title;
        [SerializeField] GoodRow[] goods = new GoodRow[3];
        [SerializeField] TMP_Text hint;
        [SerializeField] Chamber chamber;
        [SerializeField] Color frameNormal = new Color(0.48f, 0.35f, 0.23f);
        [SerializeField] Color frameMet = new Color(0.27f, 0.82f, 0.31f);
        [SerializeField] Color frameLate = new Color(0.9f, 0.15f, 0.1f);
        [SerializeField] Color fillOk = new Color(0.27f, 0.82f, 0.31f);
        [SerializeField] Color fillOpen = new Color(1f, 0.82f, 0.29f);

        static readonly char[] Keys = { 'm', 'e', 'f' };
        static readonly string[] LabelKeys = { "ui.common.goodMilk", "ui.common.goodEggs", "ui.common.goodMeat" };

        // Zahlen des letzten Aufbaus: Texte nur bei Änderung formatieren (sonst jedes Bild Speichermüll)
        int shownTitle = int.MinValue;
        readonly int[] shownValue = { int.MinValue, int.MinValue, int.MinValue };
        bool labelsSet;

        void LateUpdate()
        {
            // Plan-Fenster oben links entfällt zugunsten des physischen Checkboards in der Hand (TAB, D177)
            if (root != null && root.activeSelf) root.SetActive(false);
            return;
        }

        void UnusedLegacyUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var s = gm.State;
            var q = s.quota;
            bool show = q != null && DayCycle.Instance != null && DayCycle.Instance.Mode == DayMode.Play;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;
            var t = gm.Texts;
            var cfg = gm.Config;

            bool level = s.levelMode;
            int titleHash = System.HashCode.Combine(q.met, s.planIdx, level ? Mathf.FloorToInt(q.elapsed) : Mathf.Max(0, Mathf.CeilToInt(q.left)), level);
            if (titleHash != shownTitle)
            {
                shownTitle = titleHash;
                if (level)
                    title.text = t.Format("ui.levels.hudLevel", ("n", s.planIdx + 1), ("max", LevelLogic.Count(cfg)), ("time", LevelLogic.Clock(q.elapsed)));
                else
                    title.text = t.Format(q.met ? "ui.quota.titleMet" : "ui.quota.title", ("n", s.planIdx + 1), ("max", cfg.day.plans))
                                 + "  ·  " + Clock(q.left);
            }
            bool late = !level && !q.met && q.left < cfg.day.lateWarningSec;
            frame.color = q.met ? frameMet : late ? Color.Lerp(frameNormal, frameLate, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : frameNormal;

            if (level)
            {
                LevelRows(t, s, q);
                hint.text = Hint(gm, s);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                ShowRow(i, true);
                float v = Quota.Get(q.prod, Keys[i]), target = Quota.Get(q.target, Keys[i]);
                if (!labelsSet) goods[i].label.text = t.Get(LabelKeys[i]);
                int valueHash = System.HashCode.Combine(Mathf.FloorToInt(v), Mathf.RoundToInt(target));
                if (valueHash != shownValue[i])
                {
                    shownValue[i] = valueHash;
                    goods[i].value.text = $"{Mathf.FloorToInt(v)} / {target:0} t";
                }
                goods[i].fill.fillAmount = target > 0f ? Mathf.Clamp01(v / target) : 1f;
                goods[i].fill.color = v >= target ? fillOk : fillOpen;
            }

            labelsSet = true;
            hint.text = Hint(gm, s);
        }

        void ShowRow(int i, bool on)
        {
            var r = goods[i];
            if (r.label.gameObject.activeSelf != on) r.label.gameObject.SetActive(on);
            if (r.value.gameObject.activeSelf != on) r.value.gameObject.SetActive(on);
            var bar = r.fill.transform.parent.gameObject;
            if (bar.activeSelf != on) bar.SetActive(on);
        }

        /// <summary>Level-Modus: nur die verlangten Waren, ohne Lücken untereinander; bei Ultimativ-Level eine Zeile Serum.</summary>
        void LevelRows(TextDatabase t, GameState s, Quota q)
        {
            int row = 0;
            if (q.needUltimate)
            {
                int lvl = Mathf.Clamp(s.planIdx, 0, LevelLogic.Count(GameManager.Instance.Config) - 1);
                goods[0].label.text = t.Get($"ui.levels.items[{lvl}].name");
                goods[0].value.text = t.Get(q.ultDone ? "ui.levels.ultDone" : "ui.levels.ultOpen");
                goods[0].fill.fillAmount = q.ultDone ? 1f : 0f;
                goods[0].fill.color = q.ultDone ? fillOk : fillOpen;
                ShowRow(row++, true);
            }
            for (int i = 0; i < 3 && row < 3; i++)
            {
                float target = Quota.Get(q.target, Keys[i]);
                if (target <= 0f) continue;
                float v = Quota.Get(q.prod, Keys[i]);
                goods[row].label.text = t.Get(LabelKeys[i]);
                goods[row].value.text = $"{Mathf.FloorToInt(v)} / {target:0} t";
                goods[row].fill.fillAmount = Mathf.Clamp01(v / target);
                goods[row].fill.color = v >= target ? fillOk : fillOpen;
                ShowRow(row++, true);
            }
            for (; row < 3; row++) ShowRow(row, false);
            // beim Zurückschalten in den Schichtmodus werden die Beschriftungen neu gesetzt
            labelsSet = false;
            shownValue[0] = shownValue[1] = shownValue[2] = int.MinValue;
        }

        static string Clock(float sec)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(sec));
            return $"{s / 60}:{s % 60:00}";
        }

        /// <summary>Wichtigster Hinweis in der Reihenfolge des Prototyps (currentHint).</summary>
        string Hint(GameManager gm, GameState s)
        {
            var t = gm.Texts;
            if (chamber != null && chamber.State == AnimalState.Unstable) return t.Get("ui.hints.unstable");
            if (s.infected) return t.Get(s.antidote > 0 ? "ui.hints.infectedHasAntidote" : "ui.hints.infectedNoAntidote");
            // Einführung: eigener Zielkasten (TutorialUI)
            if (TutorialLogic.Active(s, gm.Config)) return "";
            if (s.cryo != null && s.cryo.Ready) return t.Get("ui.hints.cryoReady");
            if (s.centrifuge != null && s.centrifuge.spinning) return t.Get("ui.hints.centrifugeSpin");
            if (s.inspection != null && !s.rackHidden && InspectionLogic.RackSuspicious(s, gm.Config)) return t.Get("ui.hints.inspectRack");
            if (s.inspection != null && chamber != null && chamber.HasMutatedAnimal && !s.chamberCovered) return t.Get("ui.hints.inspectCloth");
            if (s.beltBroken) return t.Get("ui.hints.beltBroken");
            if (s.contaminated) return t.Get("ui.hints.contaminated");
            if (chamber == null || chamber.State == AnimalState.Empty) return t.Get("ui.hints.emptyChamber");
            if (chamber.State == AnimalState.Ok && chamber.Stats.dose.Total == 0 && !chamber.IsUltimate)
                return t.Get(s.serums.Count > 0 ? "ui.hints.spraySerum" : "ui.hints.mixSerum");
            if (chamber.State == AnimalState.Ok && s.quota != null && s.quota.prod.f < s.quota.target.f) return t.Get("ui.hints.meatOnlyProc");
            return t.Get("ui.hints.default");
        }
    }
}
