using System.Text;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Klotz-PC "Mischprüfer" neben dem Mischkessel (ersetzt die frühere Infokarte am Bildrand): zeigt die aktuelle
    /// Mischung. Bekannte Mischung (im Logbuch): Name, Vor- und Nachteile. Unbekannte: UNBEKANNT. Reine Anzeige.
    /// </summary>
    public class MixingTerminal : MonoBehaviour
    {
        [SerializeField] TMP_Text screen;

        const string Green = "6DFF8A";
        const string Pro = "8DFF9A";
        const string Con = "FFB86B";
        const string Dim = "3FA55A";

        string shownKey;

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || screen == null) return;
            var s = gm.State;
            var cfg = gm.Config;
            var t = gm.Texts;
            var d = s.mix;
            bool mixing = MixingLogic.IsMixing(s);
            string key = d.Key + "|" + mixing + "|" + Mathf.CeilToInt(s.mixTimer) + "|" + s.serums.Count + "|" + s.discoveredRecipes.Count;
            if (key == shownKey) return;
            shownKey = key;

            var sb = new StringBuilder();
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Get("ui.mixing.terminalTitle")).Append("</color>\n");
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Format("ui.mixing.doses", ("a", d.A), ("b", d.B), ("c", d.C))).Append("</color>\n");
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
            sb.Append("<color=#").Append(Dim).Append('>').Append(t.Format("ui.mixing.rackCount", ("n", s.serums.Count), ("max", cfg.mixing.rackSize))).Append("</color>");
            screen.text = sb.ToString();
        }
    }
}
