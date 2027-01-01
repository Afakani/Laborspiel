using System;
using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>Regeln der Ehrentafel (D251): Punkte nach Mutationen und Dosis, nur die besten Tiere bleiben stehen.</summary>
    public static class FameLogic
    {
        public static float Score(AnimalStats a, GameConfig cfg) =>
            a.mutations.Count * cfg.fame.perMutation + a.dose.Total + (a.IsUltimate ? cfg.fame.ultimateScore : 0f);

        /// <summary>Verarbeitetes Tier bewerben. Liefert den Platz (1 = bestes) oder 0. Gleichstand: das ältere bleibt vorn.</summary>
        public static int Add(GameState s, GameConfig cfg, AnimalStats a, Func<IReadOnlyList<string>, string> pickName, IReadOnlyList<string> names)
        {
            if (s.levelMode || (a.mutations.Count < cfg.fame.minMutations && !a.IsUltimate)) return 0;
            float score = Score(a, cfg);
            int at = s.fame.FindIndex(e => score > e.score);
            if (at < 0) at = s.fame.Count;
            if (at >= cfg.fame.slots) return 0;
            // Kein Name doppelt auf der Tafel
            var free = new List<string>();
            foreach (var n in names) if (!s.fame.Exists(e => e.name == n)) free.Add(n);
            s.fame.Insert(at, new FameEntry
            {
                name = pickName(free.Count > 0 ? free : names),
                kind = a.kind,
                dose = a.dose,
                ultimateId = a.IsUltimate ? a.ultimate.id : null,
                mutations = new List<string>(a.mutations),
                creepy = a.creepy,
                spotColor = a.spotColor,
                day = s.dayNum,
                score = score
            });
            if (s.fame.Count > cfg.fame.slots) s.fame.RemoveRange(cfg.fame.slots, s.fame.Count - cfg.fame.slots);
            return at + 1;
        }

        /// <summary>Werte für die Figur im Glas.</summary>
        public static AnimalStats Stats(FameEntry e, GameConfig cfg)
        {
            var a = new AnimalStats { kind = e.kind, dose = e.dose, creepy = e.creepy, spotColor = e.spotColor };
            if (!string.IsNullOrEmpty(e.ultimateId)) a.ultimate = cfg.UltimateById(e.ultimateId);
            a.mutations.AddRange(e.mutations);
            return a;
        }
    }
}
