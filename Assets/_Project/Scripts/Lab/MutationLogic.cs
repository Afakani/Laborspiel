using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Sichtbare Veränderungen nach dem Sprühen (D235): Jeder Stoff hat feste Stufen, die mit der Gesamtdosis im Tier
    /// dazukommen (alle nur beim stärksten Stoff), Mischungen geben Extras, und vorhandene Teile wachsen weiter. Dazu wird höchstens eine Überraschung
    /// ausgelost. Auf Ertrag und Stabilität hat das keine Wirkung.
    /// </summary>
    public static class MutationLogic
    {
        /// <summary>Stufen nach dem Sprühen eintragen (stats.dose enthält sprayed schon). Liefert neue und weiter gewachsene Veränderungen.</summary>
        public static List<string> Apply(AnimalStats s, Dose sprayed, GameConfig cfg, Func<float> random, out List<string> grown)
        {
            var m = cfg.mutations;
            var old = new List<string>(s.mutations);
            if (old.Count == 0) s.spotColor = Mathf.Min(m.spotColors.Length - 1, (int)(random() * m.spotColors.Length));

            // Überraschungen bleiben, alles andere ergibt sich aus der Dosis
            var now = new List<MutationConfig>();
            foreach (var c in Items(s, m))
                if (c.surprise && old.Contains(c.id)) now.Add(c);
            foreach (var c in Items(s, m))
            {
                if (c.surprise || !Fits(s, c) || !StageOpen(s, c, m)) continue;
                now.RemoveAll(o => SameGroup(o, c));
                now.Add(c);
            }
            Draw(s, m, now, true, 1, random);
            Draw(s, m, now, false, m.maxSurprises, random);
            s.mutations.Clear();
            foreach (var c in now) s.mutations.Add(c.id);

            // Auffälligstes zuerst: Überraschung, dann hohe Stufen
            now.Sort((x, y) => Rank(y).CompareTo(Rank(x)));
            var before = new Dose(s.dose.A - sprayed.A, s.dose.B - sprayed.B, s.dose.C - sprayed.C);
            var fresh = new List<string>();
            grown = new List<string>();
            foreach (var c in now)
                if (!old.Contains(c.id)) fresh.Add(c.id);
                else if (Size(s.dose, c, m) > Size(before, c, m)) grown.Add(c.id);
            return fresh;
        }

        /// <summary>Die Nummer (Kasatschok, Pupsantrieb …), die das Tier aufführt, oder null.</summary>
        public static string ActOf(AnimalStats s, MutationsConfig m)
        {
            foreach (var c in Items(s, m))
                if (IsAct(c) && s.mutations.Contains(c.id)) return c.id;
            return null;
        }

        /// <summary>Liste zum Modus: lustig (Standard) oder Gruselmodus (Einstellungen, D239).</summary>
        public static MutationConfig[] Items(AnimalStats s, MutationsConfig m) => s.creepy ? m.creepyItems : m.items;

        public static MutationConfig Find(AnimalStats s, MutationsConfig m, string id) => Array.Find(Items(s, m), c => c.id == id);

        /// <summary>Modus wechseln: Ein schon verändertes Tier bekommt sofort die Veränderungen des anderen Modus.</summary>
        public static void SetCreepy(AnimalStats s, bool creepy, GameConfig cfg, Func<float> random)
        {
            if (s.creepy == creepy) return;
            s.creepy = creepy;
            if (s.mutations.Count == 0) return;
            s.mutations.Clear();
            Apply(s, s.dose, cfg, random, out _);
        }

        public static bool IsAct(MutationConfig c) => c.group == AnimalAct.Group;

        /// <summary>Überraschungen (oder die eine Nummer) auslosen, bis count erreicht ist.</summary>
        static void Draw(AnimalStats s, MutationsConfig m, List<MutationConfig> now, bool act, int count, Func<float> random)
        {
            for (int left = count - now.FindAll(c => c.surprise && IsAct(c) == act).Count; left > 0; left--)
            {
                var free = Array.FindAll(Items(s, m), c => c.surprise && IsAct(c) == act && Fits(s, c) && !now.Exists(o => o.id == c.id || SameGroup(o, c)));
                if (free.Length == 0) break;
                now.Add(Pick(free, random));
            }
        }

        /// <summary>Größe eines Teils: 1 auf der Stufe, auf der es erscheint, bis grow auf der höchsten Stufe.</summary>
        public static float Size(AnimalStats s, MutationConfig c, MutationsConfig m) => Size(s.dose, c, m);

        static float Size(Dose d, MutationConfig c, MutationsConfig m)
        {
            if (c == null || c.grow <= 1f) return 1f;
            int min = c.minA > 0 ? c.minA : c.minB > 0 ? c.minB : c.minC;
            int have = c.minA > 0 ? d.A : c.minB > 0 ? d.B : d.C;
            return Mathf.Lerp(1f, c.grow, Mathf.InverseLerp(min, m.topStage, have));
        }

        /// <summary>Passt die Veränderung zu Tierart und Gesamtdosis?</summary>
        public static bool Fits(AnimalStats s, MutationConfig c) =>
            (c.animal == "both" || c.animal == (s.kind == AnimalKind.Cow ? "cow" : "hen")) && s.dose.A >= c.minA && s.dose.B >= c.minB && s.dose.C >= c.minC;

        /// <summary>Damit es lustig statt überladen aussieht, zeigt nur der stärkste Stoff alle Stufen (bei Gleichstand der erste).</summary>
        static bool StageOpen(AnimalStats s, MutationConfig c, MutationsConfig m)
        {
            var d = s.dose;
            int sum = c.minA + c.minB + c.minC;
            if (sum <= (s.creepy ? m.creepySideStages : m.sideStages) || Mathf.Max(c.minA, c.minB, c.minC) < sum) return true;
            int lead = d.A >= d.B && d.A >= d.C ? 0 : d.B >= d.C ? 1 : 2;
            return new Dose(c.minA, c.minB, c.minC)[lead] > 0;
        }

        static bool SameGroup(MutationConfig a, MutationConfig b) => a.group.Length > 0 && a.group == b.group;

        static int Rank(MutationConfig c) => IsAct(c) ? int.MaxValue : c.surprise ? int.MaxValue - 1 : c.minA + c.minB + c.minC;

        static MutationConfig Pick(MutationConfig[] list, Func<float> random)
        {
            float sum = 0f;
            foreach (var c in list) sum += c.weight;
            float pick = random() * sum;
            foreach (var c in list)
            {
                pick -= c.weight;
                if (pick < 0f) return c;
            }
            return list[list.Length - 1];
        }
    }
}
