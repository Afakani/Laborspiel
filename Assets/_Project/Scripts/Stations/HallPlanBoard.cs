using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Große Plan-Tafel über dem Verkostungs-Automaten (D227/D228): je verlangter Ware eine Zeile mit Name, Menge und
    /// Fortschrittsbalken, unten die Lohn-Serie. Nicht verlangte Waren sind ausgeblendet. Texte: ui.hallBoard.
    /// </summary>
    public class HallPlanBoard : MonoBehaviour
    {
        static readonly Color Open = new Color(0.96f, 0.94f, 0.89f);
        static readonly Color Met = new Color(0.55f, 0.88f, 0.42f);

        [SerializeField] TMP_Text header, footer;
        [SerializeField] GameObject[] rows = new GameObject[0];
        [SerializeField] TMP_Text[] names = new TMP_Text[0];
        [SerializeField] TMP_Text[] values = new TMP_Text[0];
        [SerializeField] Transform[] tracks = new Transform[0];
        [SerializeField] Transform[] fills = new Transform[0];
        [SerializeField] Renderer[] fillRenderers = new Renderer[0];
        [SerializeField] Material fillOpen, fillMet;

        // Zeilenfeld zwischen Kopfband und Fußzeile; wenige Waren bekommen höhere Zeilen und größere Schrift
        const float RowsTop = 0.54f, RowsHeight = 1.26f, MaxRow = 0.7f, BaseRow = 0.42f, BaseFont = 2.9f;

        float timer;
        int shownRows = -1;

        public void Setup(TMP_Text headerText, TMP_Text footerText, GameObject[] rowRoots, TMP_Text[] nameTexts, TMP_Text[] valueTexts,
            Transform[] trackBars, Transform[] fillPivots, Renderer[] fillRends, Material open, Material met)
        {
            header = headerText;
            footer = footerText;
            rows = rowRoots;
            names = nameTexts;
            values = valueTexts;
            tracks = trackBars;
            fills = fillPivots;
            fillRenderers = fillRends;
            fillOpen = open;
            fillMet = met;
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
            var t = gm.Texts;
            var q = s.quota;
            if (q == null)
            {
                Set(header, t.Get("ui.hallBoard.idle"));
                Set(footer, "");
                foreach (var r in rows) r.SetActive(false);
                return;
            }

            int max = gm.Config.day.plans;
            Set(header, t.Format(q.met ? "ui.hallBoard.titleMet" : "ui.hallBoard.title",
                ("n", Mathf.Min(max, s.planIdx + 1)), ("max", max), ("d", Mathf.Max(1, s.dayNum))));
            header.color = q.met ? Met : Open;

            Layout();
            Row(t, 0, "ui.hallBoard.milk", q.prod.m, q.target.m);
            Row(t, 1, "ui.hallBoard.eggs", q.prod.e, q.target.e);
            Row(t, 2, "ui.hallBoard.meat", q.prod.f, q.target.f);

            int bonus = Mathf.RoundToInt((StreakLogic.Factor(s, gm.Config) - 1f) * 100f);
            Set(footer, t.Format(bonus > 0 ? "ui.hallBoard.streakBonus" : "ui.hallBoard.streak", ("n", s.cleanStreak), ("p", bonus)));
        }

        /// <summary>Sichtbare Zeilen gleichmäßig verteilen; nur wenn sich ihre Zahl ändert.</summary>
        void Layout()
        {
            var tg = GameManager.Instance.State.quota.target;
            var wanted = new[] { tg.m > 0.01f, tg.e > 0.01f, tg.f > 0.01f };
            int mask = (wanted[0] ? 1 : 0) | (wanted[1] ? 2 : 0) | (wanted[2] ? 4 : 0);
            if (mask == shownRows) return;
            shownRows = mask;
            int count = 0;
            foreach (bool w in wanted) if (w) count++;
            if (count == 0) return;

            float slot = RowsHeight / count, h = Mathf.Min(slot, MaxRow), y = RowsTop - slot * 0.5f;
            for (int i = 0; i < rows.Length; i++)
            {
                if (!wanted[i]) continue;
                var pos = rows[i].transform.localPosition;
                rows[i].transform.localPosition = new Vector3(pos.x, y, pos.z);
                y -= slot;
                foreach (var text in new[] { names[i], values[i] })
                {
                    var rt = text.rectTransform;
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, h * 0.72f);
                    rt.localPosition = new Vector3(rt.localPosition.x, h * 0.12f, rt.localPosition.z);
                    text.fontSizeMax = BaseFont * h / BaseRow;
                }
                float bar = h / BaseRow;
                tracks[i].localPosition = new Vector3(tracks[i].localPosition.x, -h * 0.35f, tracks[i].localPosition.z);
                tracks[i].localScale = new Vector3(tracks[i].localScale.x, bar, tracks[i].localScale.z);
                fills[i].localPosition = new Vector3(fills[i].localPosition.x, -h * 0.35f, fills[i].localPosition.z);
                fills[i].localScale = new Vector3(fills[i].localScale.x, bar, 1f);
            }
        }

        void Row(TextDatabase t, int i, string nameKey, float cur, float goal)
        {
            bool wanted = goal > 0.01f;
            if (rows[i].activeSelf != wanted) rows[i].SetActive(wanted);
            if (!wanted) return;
            bool ok = cur >= goal - 0.01f;
            Set(names[i], t.Get(nameKey));
            Set(values[i], t.Format("ui.hallBoard.value", ("cur", Mathf.FloorToInt(cur)), ("goal", Mathf.RoundToInt(goal))));
            names[i].color = values[i].color = ok ? Met : Open;
            fills[i].localScale = new Vector3(Mathf.Clamp(cur / goal, 0.001f, 1f), fills[i].localScale.y, 1f);
            fillRenderers[i].sharedMaterial = ok ? fillMet : fillOpen;
        }

        static void Set(TMP_Text field, string value)
        {
            if (field.text != value) field.text = value;
        }
    }
}
