using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Kleine Karte am rechten Bildrand, solange man an den Hebeln der Mischstation steht (ersetzt das frühere
    /// Misch-Panel): aktuelle Dosen, Ergebnis der Mischung (bekannt: Vor-/Nachteile, unbekannt: Hinweis) und Regal.
    /// Reine Anzeige, keine Bedienung.
    /// </summary>
    public class MixInfoCard : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text doses;
        [SerializeField] TMP_Text rackCount;
        [SerializeField] SerumInfoBox info;

        InteractionSystem interaction;
        string shownKey;
        string punchKey;
        float punch;

        void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            Hide();
        }

        void Hide()
        {
            group.alpha = 0f;
            shownKey = null;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (interaction == null) interaction = FindAnyObjectByType<InteractionSystem>();
            bool at = interaction != null && interaction.Current is MixingLever && !gm.PanelOpen;
            if (!at)
            {
                punchKey = null;
                if (group.alpha != 0f) Hide();
                return;
            }
            group.alpha = 1f;
            Refresh(gm);
            // Zahlen "poppen" kurz auf, wenn sich eine Dosis ändert
            if (punchKey != gm.State.mix.Key)
            {
                if (punchKey != null) punch = 1f;
                punchKey = gm.State.mix.Key;
            }
            punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 4f);
            float e = punch * punch;
            doses.rectTransform.localScale = Vector3.one * (1f + 0.3f * e);
        }

        void Refresh(GameManager gm)
        {
            var s = gm.State;
            var cfg = gm.Config;
            var t = gm.Texts;
            var d = s.mix;
            string key = d.Key + "|" + s.serums.Count + "|" + Mathf.CeilToInt(s.mixTimer) + "|" + s.discoveredRecipes.Count;
            if (key == shownKey) return;
            shownKey = key;

            title.text = t.Get("ui.mixing.bowl");
            doses.text = t.Format("ui.mixing.doses", ("a", d.A), ("b", d.B), ("c", d.C));
            if (d.Total == 0) info.Clear(MixingLogic.IsMixing(s) ? t.Format("ui.mixing.mixing", ("sec", Mathf.CeilToInt(s.mixTimer))) : t.Get("ui.mixing.hintEmpty"));
            else if (s.discoveredRecipes.Contains(d.Key)) info.ShowCombo(d, cfg, t);
            else info.ShowUnknown(t);

            string count = t.Format("ui.mixing.rackCount", ("n", s.serums.Count), ("max", cfg.mixing.rackSize));
            rackCount.text = count;
        }
    }
}
