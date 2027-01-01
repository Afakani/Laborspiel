using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>Schreibt Messwerte als Notizen im Laborheft (D261): ganze Sätze statt Stichpunkte, je Eintrag immer dieselben.</summary>
    public static class LogbookNotes
    {
        const string Root = "ui.logbook.notes.";

        /// <summary>Dosis in Worten, z. B. „2 × Wachstum, 1 × Stabilisator. Hält zu 85 %.“</summary>
        public static string DoseLine(Dose d, int stability, GameConfig cfg, TextDatabase t) =>
            t.Format(Root + "doseWords", ("list", DoseWords(d, cfg, t)), ("stab", stability));

        public static string DoseWords(Dose d, GameConfig cfg, TextDatabase t)
        {
            int[] n = { d.A, d.B, d.C };
            var parts = new List<string>();
            for (int i = 0; i < n.Length; i++)
                if (n[i] > 0) parts.Add(t.Format(Root + "dosePart", ("n", n[i]), ("name", cfg.substances[i].displayName)));
            return parts.Count > 0 ? string.Join(", ", parts) : t.Get(Root + "doseNone");
        }

        /// <summary>Vor- und Nachteile einer Mischung als Fließtext.</summary>
        public static string Effects(Dose d, ComboInfo info, TextDatabase t)
        {
            var parts = new List<string>();
            foreach (var e in info.pros) parts.Add(Sentence(d, e, t));
            foreach (var e in info.cons) parts.Add(Sentence(d, e, t));
            return string.Join(" ", parts);
        }

        static string Sentence(Dose d, ComboEffect e, TextDatabase t)
        {
            var list = t.GetList(Root + "effects." + e.type);
            return TextDatabase.Fill(Choose(list, ((d.A * 7919) ^ (d.B * 6947) ^ (d.C * 5417) ^ ((int)e.type * 1301)) / 7), ("n", e.value));
        }

        /// <summary>Fester Griff in eine Liste, damit derselbe Eintrag immer gleich lautet.</summary>
        public static string Choose(IReadOnlyList<string> list, int seed) => list[((seed % list.Count) + list.Count) % list.Count];

        /// <summary>Rotstift-Bemerkung des Direktors, nur an jedem zweiten Eintrag; sonst null.</summary>
        public static string Remark(int index, TextDatabase t) => index % 2 == 1 ? null : Choose(t.GetList(Root + "remarks"), index / 2);
    }
}
