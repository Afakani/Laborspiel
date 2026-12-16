using System.Text;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Klotz-PC "Mischprüfer" neben dem Mischkessel (ersetzt die frühere Infokarte am Bildrand): zeigt die aktuelle
    /// Mischung. Bekannte Mischung (im Logbuch): Name, Vor- und Nachteile. Unbekannte: UNBEKANNT. Dazu die Lochkarte
    /// der letzten Mischung (D197): ragt aus dem Schlitz, Löcher je Dosis; neue Mischung = Karte wird ausgeworfen,
    /// Einlesen (MixingRecipeCard) = Karte fährt kurz in den Schlitz.
    /// </summary>
    public class MixingTerminal : MonoBehaviour
    {
        [SerializeField] TMP_Text screen;
        [SerializeField] Transform card;
        [Tooltip("Löcher der Lochkarte: Zeile je Stoff (A, B, C), je MixingControls.LampsPerLever Plätze")]
        [SerializeField] GameObject[] holes;
        [SerializeField] float slideDepth = 0.09f;
        [SerializeField] float ejectSec = 0.45f;
        [SerializeField] float readSec = 0.6f;

        const string Green = "6DFF8A";
        const string Pro = "8DFF9A";
        const string Con = "FFB86B";
        const string Dim = "3FA55A";

        string shownKey;
        string cardKey;
        Vector3 cardBase;
        float eject, read;

        void Awake()
        {
            if (card != null)
            {
                cardBase = card.localPosition;
                card.gameObject.SetActive(false);
            }
        }

        void OnEnable() => MixingRecipeCard.Recalled += OnRecalled;
        void OnDisable() => MixingRecipeCard.Recalled -= OnRecalled;
        void OnRecalled() => read = 1f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || card == null) return;
            var last = gm.State.lastMix;
            string key = last.HasValue ? last.Value.Key : "";
            if (key != cardKey)
            {
                // neue Mischung gestanzt: Karte kommt aus dem Schlitz
                if (cardKey != null && last.HasValue) eject = 1f;
                cardKey = key;
                card.gameObject.SetActive(last.HasValue);
                if (last.HasValue && holes != null)
                    for (int i = 0; i < holes.Length; i++)
                        if (holes[i] != null) holes[i].SetActive(i % MixingControls.LampsPerLever < last.Value[i / MixingControls.LampsPerLever]);
            }
            if (!last.HasValue) return;
            float dt = Time.deltaTime;
            eject = Mathf.Max(0f, eject - dt / ejectSec);
            read = Mathf.Max(0f, read - dt / readSec);
            // Auswurf: von tief im Schlitz nach außen; Einlesen: rein und wieder raus
            float inside = Mathf.Max(eject * eject, Mathf.Sin(read * Mathf.PI));
            card.localPosition = cardBase + new Vector3(0f, 0f, slideDepth * inside);
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || screen == null) return;
            var s = gm.State;
            var cfg = gm.Config;
            var t = gm.Texts;
            var d = s.mix;
            bool mixing = MixingLogic.IsMixing(s);
            string key = d.Key + "|" + mixing + "|" + Mathf.CeilToInt(s.mixTimer) + "|" + s.serums.Count + "|" + s.discoveredRecipes.Count + "|" + (s.lastMix.HasValue ? s.lastMix.Value.Key : "");
            if (key == shownKey) return;
            shownKey = key;

            var sb = new StringBuilder();
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Get("ui.mixing.terminalTitle")).Append("</color>\n");
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Format("ui.mixing.doses", ("a", d.A), ("b", d.B), ("c", d.C))).Append("</color>\n");
            // Ampel-Anzeige für sofortiges Risiko-Verständnis ohne Formeln (D209)
            if (d.Total > 0)
            {
                int stab = Formula.RoundHalfUp(Formula.Stability(d, cfg));
                string ampCol = stab >= 70 ? "6DFF8A" : stab >= 40 ? "FFD24A" : "FF5544";
                string ampTxt = stab >= 70 ? "SICHER" : stab >= 40 ? "RISKANT" : "EXPLOSIONSGEFAHR!";
                sb.Append("<color=#").Append(ampCol).Append(">AMPEL: ").Append(ampTxt).Append(" (").Append(stab).Append("%)</color>\n");
            }
            if (mixing)
                sb.Append(t.Format("ui.mixing.mixing", ("sec", Mathf.CeilToInt(s.mixTimer)))).Append('\n');
            else if (d.Total == 0)
                sb.Append(t.Get("ui.mixing.hintEmpty")).Append('\n');
            else if (s.discoveredRecipes.Contains(d.Key))
            {
                var info = Formula.GetComboInfo(d, cfg);
                sb.Append(Formula.ComboName(d, cfg, t)).Append('\n');
                sb.Append("<color=#").Append(Dim).Append('>').Append(t.Get("ui.mixing.terminalPros")).Append("</color>\n");
                foreach (var p in ComboTexts.Effects(info.pros, t)) sb.Append("<color=#").Append(Pro).Append(">+ ").Append(p).Append("</color>\n");
                sb.Append("<color=#").Append(Dim).Append('>').Append(t.Get("ui.mixing.terminalCons")).Append("</color>\n");
                foreach (var c in ComboTexts.Effects(info.cons, t)) sb.Append("<color=#").Append(Con).Append(">- ").Append(c).Append("</color>\n");
            }
            else
            {
                sb.Append(t.Get("ui.mixing.terminalUnknown")).Append('\n');
                sb.Append("<color=#").Append(Dim).Append('>').Append(t.Get("ui.mixing.unknownText")).Append("</color>\n");
            }
            if (s.lastMix.HasValue)
            {
                var l = s.lastMix.Value;
                sb.Append("<color=#").Append(Dim).Append('>').Append(t.Format("ui.mixing.recipeCard", ("a", l.A), ("b", l.B), ("c", l.C))).Append("</color>\n");
            }
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Format("ui.mixing.rackCount", ("n", s.serums.Count), ("max", cfg.mixing.rackSize))).Append("</color>");
            screen.text = sb.ToString();
        }
    }
}
