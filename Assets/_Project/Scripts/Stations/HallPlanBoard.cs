using System.Text;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Große beleuchtete Plan-Tafel an der Hallenwand rechts neben Kammer B-12 (D227):
    /// Ersetzt das Checkboard in der Hand. Zeigt live den aktuellen Plan (Milch, Eier, Fleisch Soll &amp; Ist),
    /// die laufende Lohn-Serie und den Pult-Status auf einen Blick.
    /// </summary>
    public class HallPlanBoard : MonoBehaviour
    {
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text bodyText;

        float timer;
        string lastHeader, lastBody;
        readonly StringBuilder sb = new StringBuilder(256);

        public void Setup(TMP_Text header, TMP_Text body)
        {
            headerText = header;
            bodyText = body;
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            Refresh(gm);
        }

        void Refresh(GameManager gm)
        {
            var s = gm.State;
            var q = s.quota;
            if (q == null)
            {
                Set(headerText, ref lastHeader, "TAGESPLAN");
                Set(bodyText, ref lastBody, "Bereit für Schichtbeginn.");
                return;
            }

            string head = $"TAG {Mathf.Max(1, s.dayNum)}  ·  PLAN {Mathf.Min(gm.Config.day.plans, s.planIdx + 1)}/{gm.Config.day.plans}";
            if (q.met) head += "  <color=#7ED957>[ERFÜLLT]</color>";
            Set(headerText, ref lastHeader, head);

            sb.Clear();
            AppendRow("MILCH", q.prod.m, q.target.m);
            AppendRow("EIER", q.prod.e, q.target.e);
            AppendRow("FLEISCH", q.prod.f, q.target.f);

            sb.AppendLine();
            float mult = StreakLogic.Factor(s, gm.Config);
            if (mult > 1.001f)
                sb.Append("<color=#FFD24A>LOHN-SERIE: ×").Append(mult.ToString("0.0")).Append(" (").Append(s.cleanStreak).AppendLine(" Tiere)</color>");
            else
                sb.Append("<color=#A89A82>LOHN-SERIE: ").Append(s.cleanStreak).AppendLine(" Tiere</color>");

            sb.Append(s.pultTank != null
                ? "<color=#8BE07B>PULT: Tank eingesetzt</color>"
                : "<color=#C4B89E>PULT: Leer (links einsetzen)</color>");

            Set(bodyText, ref lastBody, sb.ToString());
        }

        void AppendRow(string label, float cur, float goal)
        {
            if (goal <= 0.01f) return;
            bool ok = cur >= goal - 0.01f;
            sb.Append(ok ? "<color=#7ED957>[X] " : "<color=#F4EFE3>[ ] ");
            sb.Append(label.PadRight(8));
            sb.Append(Mathf.FloorToInt(cur).ToString().PadLeft(4));
            sb.Append(" / ");
            sb.Append(Mathf.RoundToInt(goal));
            sb.AppendLine(" t</color>");
        }

        static void Set(TMP_Text field, ref string last, string value)
        {
            if (field == null || value == last) return;
            last = value;
            field.text = value;
        }
    }
}
