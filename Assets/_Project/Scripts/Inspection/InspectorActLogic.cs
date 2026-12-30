using System;
using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>Regeln der Auftritte des Kommissars (D244): Verhör, Mängelliste und welche Mutation ein Mensch bekommt. Ohne Unity-Objekte.</summary>
    public static class InspectorActLogic
    {
        /// <summary>Antworten in fester Reihenfolge, wie sie in den Texten stehen.</summary>
        public static readonly string[] Answers = { "good", "lame", "honest" };

        /// <summary>Szene beginnen; so lange steht er still.</summary>
        public static void Begin(Inspection ins, InspectorAct act, float sec)
        {
            ins.act = act;
            ins.busy = sec;
        }

        /// <summary>Frage auslosen. Fragen, die genau zur Lage passen, gehen vor den allgemeinen.</summary>
        public static string PickQuestion(GameState s, GameConfig cfg, AnimalStats visible, float roll)
        {
            var fit = new List<string>();
            var always = new List<string>();
            foreach (var q in cfg.inspectorActs.questions)
            {
                if (q.when.Length == 0) always.Add(q.id);
                else if (q.when == "contaminated" ? s.contaminated : visible != null && (q.when == "animal" || visible.mutations.Contains(q.when))) fit.Add(q.id);
            }
            var list = fit.Count > 0 && (roll < 0.7f || always.Count == 0) ? fit : always;
            if (list.Count == 0) return null;
            float k = list == fit ? roll / 0.7f : fit.Count > 0 ? (roll - 0.7f) / 0.3f : roll;
            return list[Math.Max(0, Math.Min(list.Count - 1, (int)(k * list.Count)))];
        }

        /// <summary>Reihenfolge der drei Antworten auf den Tasten 1 bis 3 mischen.</summary>
        public static int[] Shuffle(Func<float> random)
        {
            var o = new[] { 0, 1, 2 };
            for (int i = 2; i > 0; i--)
            {
                int j = Math.Min(i, (int)(random() * (i + 1)));
                (o[i], o[j]) = (o[j], o[i]);
            }
            return o;
        }

        /// <summary>Antwort (Index in Answers, −1 = keine) auf den Verdacht anrechnen. Allein löst sie nie den Skandal aus. Liefert die Änderung.</summary>
        public static float Answer(Inspection ins, GameConfig cfg, int answer)
        {
            var c = cfg.inspectorActs;
            float before = ins.suspicion;
            float d = answer == 0 ? c.askGood : answer == 2 ? c.askHonest : c.askLame;
            float max = Math.Max(before, cfg.inspection.suspMax - 1f);
            ins.suspicion = Math.Max(0f, Math.Min(max, before + d));
            ins.question = null;
            return ins.suspicion - before;
        }

        /// <summary>Was ihm bei der Kammer (atMixing = false) bzw. am Regal auffällt. true = etwas Neues steht auf der Liste.</summary>
        public static bool Note(Inspection ins, GameState s, GameConfig cfg, AnimalStats animal, bool atMixing)
        {
            int n = ins.notes.Count;
            void Add(string id, bool when) { if (when && !ins.notes.Contains(id)) ins.notes.Add(id); }
            if (atMixing) Add("rack", !s.rackHidden && InspectionLogic.RackSuspicious(s, cfg));
            else
            {
                bool mutated = animal != null && animal.mutations.Count > 0;
                Add("contaminated", s.contaminated);
                Add("belt", s.beltBroken);
                Add("covered", s.chamberCovered && animal != null);
                Add("wrongVoice", mutated && animal.mutations.Contains("wrongVoice"));
                Add("mutated", mutated && !s.chamberCovered);
                Add("asleep", s.directorAsleep);
            }
            return ins.notes.Count > n;
        }

        /// <summary>Mutation für einen Menschen: Der stärkste Stoff bestimmt die Auswahl, der Gruselmodus schaltet einzelne frei.</summary>
        public static string PickMutation(HumanMutationsConfig c, Dose d, string who, bool creepy, float roll)
        {
            string sub = d.A >= d.B && d.A >= d.C ? "A" : d.B >= d.C ? "B" : "C";
            var fit = Array.FindAll(c.items, m => m.substance == sub && (m.who == "both" || m.who == who) && (m.creepy == "both" || m.creepy == (creepy ? "on" : "off")));
            return fit.Length == 0 ? null : fit[Math.Max(0, Math.Min(fit.Length - 1, (int)(roll * fit.Length)))].id;
        }
    }
}
