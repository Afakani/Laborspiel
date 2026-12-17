using System.Globalization;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Schlanke obere Leiste (D196): Links Tag &amp; Plan, Mitte Restzeit (farbcodiert), Rechts Kasse &amp; aktive Rate.
    /// Setzt Texte nur bei Änderung (kein Speichermüll pro Bild).
    /// </summary>
    public class HudTopBar : MonoBehaviour
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        static readonly Color ClockNormal = new Color(0.96f, 0.93f, 0.82f);
        static readonly Color ClockWarn = new Color(1f, 0.78f, 0.22f);
        static readonly Color ClockCritical = new Color(1f, 0.34f, 0.26f);

        [SerializeField] TMP_Text leftInfo;
        [SerializeField] TMP_Text clock;
        [SerializeField] TMP_Text cash;

        string lastLeft, lastClock, lastCash;
        int shownLevel = int.MinValue;
        bool levelHud;
        bool shownCreative;
        // Zahlen des letzten Aufbaus: Texte nur bei Änderung formatieren (sonst jedes Bild Speichermüll)
        int shownMoney = int.MinValue, shownRate = int.MinValue, shownDay = int.MinValue, shownSec = int.MinValue, shownPlan = int.MinValue;

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var t = gm.Texts;
            var s = gm.State;
            // Level-Modus: Level-Fortschritt links, Stoppuhr mittig, Bestzeit rechts
            if (s.levelMode && s.quota != null)
            {
                LevelHud(gm, s);
                return;
            }
            if (levelHud)
            {
                levelHud = false;
                shownMoney = shownRate = shownDay = shownSec = shownPlan = int.MinValue;
            }

            int dayNum = Mathf.Max(1, s.dayNum);
            int planNo = Mathf.Min(gm.Config.day.plans, s.planIdx + 1);
            if (dayNum != shownDay || planNo != shownPlan)
            {
                shownDay = dayNum;
                shownPlan = planNo;
                string dayPart = t.Format("ui.hud.day", ("n", dayNum));
                string planPart = t.Format("ui.hud.plan", ("n", planNo), ("max", gm.Config.day.plans));
                Set(leftInfo, ref lastLeft, $"{dayPart}  <color=#8C7858>·</color>  {planPart}");
            }

            int sec = s.quota != null ? Mathf.Max(0, Mathf.CeilToInt(s.quota.left)) : -1;
            if (sec != shownSec)
            {
                shownSec = sec;
                Set(clock, ref lastClock, sec >= 0 ? Clock(sec) : "–:––");
                if (clock != null)
                    clock.color = sec >= 0 && sec < 15 ? ClockCritical : sec >= 0 && sec < 60 ? ClockWarn : ClockNormal;
            }

            int money = Mathf.RoundToInt(s.Money);
            int rate10 = Mathf.RoundToInt(s.currentRate * 10f);
            if (money != shownMoney || rate10 != shownRate || s.creativeMode != shownCreative)
            {
                shownMoney = money;
                shownRate = rate10;
                shownCreative = s.creativeMode;
                string cashText = s.creativeMode
                    ? "KASSE: ∞ SM  <color=#8C7858>·</color>  <color=#9FD97B>KREATIV</color>"
                    : $"<size=20><color=#C0AE8E>KASSE</color></size>  {t.Format("ui.common.money", ("n", money.ToString("N0", German)))}";
                // Rate nur bei > 0,0 t/s einblenden, damit die Leiste ruhig bleibt
                if (rate10 > 0)
                {
                    string ratePart = t.Format("ui.common.ratePerSec", ("n", (rate10 / 10f).ToString("0.0", German)));
                    cashText = $"<size=20><color=#AEEB84>+{ratePart}</color></size>  <color=#8C7858>·</color>  {cashText}";
                }
                Set(cash, ref lastCash, cashText);
            }
        }

        void LevelHud(GameManager gm, GameState s)
        {
            var t = gm.Texts;
            int count = LevelLogic.Count(gm.Config);
            int lvl = Mathf.Clamp(s.planIdx, 0, Mathf.Max(0, count - 1));
            int sec = Mathf.FloorToInt(s.quota.elapsed);
            int hash = System.HashCode.Combine(lvl, sec, s.quota.met);
            if (levelHud && hash == shownLevel) return;
            levelHud = true;
            shownLevel = hash;

            var sb = new System.Text.StringBuilder();
            sb.Append("LEVEL ").Append(lvl + 1).Append('/').Append(count).Append("  <color=#8C7858>·</color>  ");
            for (int i = 0; i < count; i++)
            {
                string col = i == lvl ? "#FFD24A" : i < lvl ? "#7ED957" : "#8A7A66";
                if (i > 0) sb.Append(' ');
                sb.Append("<color=").Append(col).Append('>').Append(i == lvl ? "[" : "").Append(i + 1).Append(i == lvl ? "]" : "").Append("</color>");
            }
            Set(leftInfo, ref lastLeft, sb.ToString());

            Set(clock, ref lastClock, LevelLogic.Clock(s.quota.elapsed));
            if (clock != null) clock.color = ClockNormal;

            float best = LevelLogic.BestTime(lvl);
            string bestLabel = t.Get("ui.levels.hudBest");
            Set(cash, ref lastCash, $"<color=#A8967A>{bestLabel}</color>  {(best >= 0f ? LevelLogic.Clock(best) : "–")}");
        }

        static string Clock(int sec)
        {
            int s = Mathf.Max(0, sec);
            return $"{s / 60}:{s % 60:00}";
        }

        static void Set(TMP_Text field, ref string last, string value)
        {
            if (field == null || value == last) return;
            last = value;
            field.text = value;
        }
    }
}
