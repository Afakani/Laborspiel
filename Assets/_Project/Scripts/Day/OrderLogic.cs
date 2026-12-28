using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Bestellen für den nächsten Tag (auf Wunsch statt Bestellung vor der Schicht): am Terminal im Lager jederzeit,
    /// sofort bezahlt; geliefert wird zu Schichtbeginn. Ohne Bestellung kommt die Standardbestellung (soweit bezahlbar).
    /// Artikel: 0–2 Grundstoffe A/B/C, 3 Gegenmittel, 4 Wodka, 5 Kaviar, 6 Laken.
    /// </summary>
    public static class OrderLogic
    {
        public const int Items = 7;

        public static float Price(GameConfig cfg, int i)
        {
            var p = cfg.prices;
            return i switch { 0 => p.A, 1 => p.B, 2 => p.C, 3 => p.antidote, 4 => p.vodka, 5 => p.caviar, _ => p.cloth };
        }

        public static float Sum(GameConfig cfg, int[] amounts)
        {
            float sum = 0f;
            for (int i = 0; i < amounts.Length && i < Items; i++) sum += amounts[i] * Price(cfg, i);
            return sum;
        }

        public static int Stock(GameState s, int i) =>
            i < 3 ? s.substances[i] : i == 3 ? s.antidote : i == 4 ? s.vodka : i == 5 ? s.caviar : s.cloths;

        static void AddStock(GameState s, int i, int n)
        {
            if (i < 3) s.substances[i] += n;
            else if (i == 3) s.antidote += n;
            else if (i == 4) s.vodka += n;
            else if (i == 5) s.caviar += n;
            else s.cloths += n;
        }

        /// <summary>Wert der für morgen vorgemerkten, schon bezahlten Bestellung.</summary>
        public static float PaidSum(GameState s, GameConfig cfg) => s.pendingOrder != null ? Sum(cfg, s.pendingOrder) : 0f;

        /// <summary>Was die neue Liste gegenüber der bezahlten Bestellung kostet (negativ = Geld zurück).</summary>
        public static float ChangeCost(GameState s, GameConfig cfg, int[] amounts) => Sum(cfg, amounts) - PaidSum(s, cfg);

        /// <summary>Weicht die Liste von der vorgemerkten Bestellung ab?</summary>
        public static bool Changed(GameState s, int[] amounts) => !Same(amounts, s.pendingOrder ?? new int[Items]);

        /// <summary>
        /// Liste für morgen festlegen (D225): ersetzt die vorgemerkte Bestellung, bezahlt bzw. erstattet wird nur der
        /// Unterschied. Alles auf null = storniert. false = nichts geändert oder zu wenig Geld.
        /// </summary>
        public static bool Place(GameState s, GameConfig cfg, int[] amounts)
        {
            if (!Changed(s, amounts)) return false;
            float cost = ChangeCost(s, cfg, amounts);
            if (cost > 0f)
            {
                if (!s.TrySpend(cost)) return false;
            }
            else if (!s.creativeMode) s.AddMoney(-cost);
            var next = new int[Items];
            for (int i = 0; i < Items && i < amounts.Length; i++) next[i] = amounts[i];
            s.pendingOrder = System.Array.Exists(next, n => n > 0) ? next : null;
            return true;
        }

        /// <summary>
        /// Lieferung zu Schichtbeginn: vorgemerkte Bestellung, sonst Standardbestellung (wird jetzt bezahlt, von hinten
        /// gekürzt, bis sie in die Kasse passt). Liefert die gelieferten Mengen und ob es die Standardbestellung war.
        /// </summary>
        public static (int[] amounts, bool standard) Deliver(GameState s, GameConfig cfg)
        {
            bool standard = s.pendingOrder == null;
            var amounts = new int[Items];
            if (standard)
            {
                var std = cfg.day.standardOrder;
                for (int i = 0; i < Items && i < std.Length; i++) amounts[i] = std[i];
                while (Sum(cfg, amounts) > s.Money)
                {
                    int last = System.Array.FindLastIndex(amounts, a => a > 0);
                    if (last < 0) break;
                    amounts[last]--;
                }
                s.TrySpend(Sum(cfg, amounts));
            }
            else
            {
                for (int i = 0; i < Items; i++) amounts[i] = s.pendingOrder[i];
                s.pendingOrder = null;
                s.lastOrder = (int[])amounts.Clone();
            }
            for (int i = 0; i < Items; i++) AddStock(s, i, amounts[i]);
            return (amounts, standard);
        }

        /// <summary>„2× Laktation B-08, 1× Laken“ für Meldungen.</summary>
        public static string List(int[] amounts, IReadOnlyList<string> names)
        {
            var parts = new List<string>();
            for (int i = 0; i < amounts.Length && i < names.Count; i++)
                if (amounts[i] > 0) parts.Add($"{amounts[i]}× {names[i]}");
            return string.Join(", ", parts);
        }

        /// <summary>
        /// Empfohlene Bestellung für morgen (orderHelp, nach dem Plan von morgen). Mit trim von hinten nach orderHelp.trim
        /// gekürzt, bis sie in die Kasse passt (schon Bezahltes zählt mit). null = keine Empfehlung in der Config.
        /// </summary>
        public static int[] Recommended(GameState s, GameConfig cfg, bool trim)
        {
            var plans = cfg.orderHelp.plans;
            if (plans == null || plans.Length == 0) return null;
            int p = Mathf.Clamp(s.planIdx + (s.quota != null && s.quota.met ? 1 : 0), 0, plans.Length - 1);
            var amounts = new int[Items];
            var src = plans[p].amounts;
            for (int i = 0; i < Items && i < src.Length; i++) amounts[i] = src[i];
            if (!trim) return amounts;
            var order = cfg.orderHelp.trim;
            while (ChangeCost(s, cfg, amounts) > s.Money)
            {
                int k = System.Array.FindIndex(order, i => i < Items && amounts[i] > 0);
                if (k < 0) break;
                amounts[order[k]]--;
            }
            return amounts;
        }

        public static bool Same(int[] a, int[] b)
        {
            for (int i = 0; i < Items; i++)
                if ((i < a.Length ? a[i] : 0) != (i < b.Length ? b[i] : 0)) return false;
            return true;
        }

        /// <summary>Kosten fürs Klonen.</summary>
        public static float CloneCost(GameConfig cfg, AnimalKind kind) => kind == AnimalKind.Cow ? cfg.prices.cloneCow : cfg.prices.cloneHen;
    }
}
