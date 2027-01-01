using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// „Programmvorschau“ am Schichtende (D250): was morgen neu ist, wie viel Geld bis zur nächsten Maschine fehlt und
    /// wie voll das Mutationsalbum ist. Ein Grund, gleich die nächste Schicht zu beginnen.
    /// </summary>
    public static class PreviewLogic
    {
        /// <summary>Nach DayLogic.EndDay aufrufen (planIdx ist dann schon der Plan von morgen).</summary>
        public static List<string> Lines(GameState s, GameConfig cfg, TextDatabase t, bool creepy)
        {
            var list = new List<string>();
            var targets = cfg.day.targets;
            int p = s.planIdx;
            if (p >= targets.Length) return list;
            if (s.lastDayResult > 0 && p > 0)
            {
                if (targets[p].e > 0f && targets[p - 1].e <= 0f) list.Add(t.Get("ui.preview.newEggs"));
                if (targets[p].f > 0f && targets[p - 1].f <= 0f) list.Add(t.Get("ui.preview.newMeat"));
                if (cfg.machinesFixed.cryo.unlockPlanIdx == p) list.Add(t.Get("ui.preview.newCryo"));
                foreach (var m in cfg.buildMachineTypes)
                    if (m.unlockPlanIdx == p) list.Add(t.Format("ui.preview.newMachine", ("name", m.displayName)));
            }
            list.Add(Saving(s, cfg, t));
            int n = AlbumLogic.Found(s, cfg, creepy), max = AlbumLogic.Items(cfg, creepy).Length;
            list.Add(n < max ? t.Format("ui.preview.album", ("n", n), ("max", max)) : t.Get("ui.preview.albumFull"));
            return list;
        }

        /// <summary>Die günstigste Maschine, die noch fehlt und morgen zu haben ist.</summary>
        static string Saving(GameState s, GameConfig cfg, TextDatabase t)
        {
            BuildMachineType next = null;
            foreach (var m in cfg.buildMachineTypes)
                if (!BuildLogic.Owned(s, m.id) && BuildLogic.Unlocked(s, m) && (next == null || m.price < next.price)) next = m;
            if (next == null)
            {
                foreach (var m in cfg.buildMachineTypes)
                    if (!BuildLogic.Owned(s, m.id) && (next == null || m.unlockPlanIdx < next.unlockPlanIdx)) next = m;
                if (next == null) return t.Get("ui.preview.allOwned");
            }
            float missing = next.price - s.Money;
            return missing <= 0f
                ? t.Format("ui.preview.afford", ("name", next.displayName))
                : t.Format("ui.preview.saving", ("sum", t.Format("ui.common.money", ("n", Mathf.CeilToInt(missing).ToString("N0", CultureInfo.GetCultureInfo("de-DE"))))), ("name", next.displayName));
        }
    }
}
