using System.Text;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Karte links, solange der Kommissar eine Frage stellt (D244): Frage, drei Antworten auf den Tasten 1 bis 3 und die Restzeit.</summary>
    public class InterrogationHud : MonoBehaviour
    {
        [SerializeField] GameObject card;
        [SerializeField] TMP_Text title, question, answers, clock;

        string shown;
        int shownSec = -1;

        void Awake() => card.SetActive(false);

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var dc = DayCycle.Instance;
            var ins = dc != null && dc.Mode == DayMode.Play ? gm.State.inspection : null;
            string id = ins?.question;
            if (card.activeSelf != (id != null)) card.SetActive(id != null);
            if (id == null)
            {
                shown = null;
                return;
            }
            if (id != shown)
            {
                shown = id;
                string root = "inspector.questions." + id + ".";
                title.text = gm.Texts.Get("ui.interrogation.title");
                question.text = gm.Texts.Get(root + "ask");
                var sb = new StringBuilder();
                for (int i = 0; i < ins.order.Length; i++)
                    sb.Append(i > 0 ? "\n" : "").Append('[').Append(i + 1).Append("]<indent=2.2em>").Append(gm.Texts.Get(root + InspectorActLogic.Answers[ins.order[i]])).Append("</indent>");
                answers.text = sb.ToString();
            }
            int sec = Mathf.Max(0, Mathf.CeilToInt(ins.busy));
            if (sec == shownSec) return;
            shownSec = sec;
            clock.text = "0:" + sec.ToString("00");
        }
    }
}
