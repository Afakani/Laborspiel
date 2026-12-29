using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lost nach dem Sprühen zufällige Veränderungen im Aussehen aus (D232). Welche in Frage kommen, hängt von Tierart
    /// und Gesamtdosis ab; je Gruppe (z. B. Hörner) gibt es höchstens eine. Auf Ertrag und Stabilität hat das keine Wirkung.
    /// </summary>
    public static class MutationLogic
    {
        /// <summary>Neue Veränderungen für dieses Tier auslosen, eintragen und zurückgeben.</summary>
        public static List<string> Roll(AnimalStats s, int sprayedDoses, GameConfig cfg, Func<float> random)
        {
            var m = cfg.mutations;
            var fresh = new List<string>();
            int rolls = Mathf.Min(m.maxPerSpray, Mathf.CeilToInt(sprayedDoses * m.rollsPerDose));
            for (int i = 0; i < rolls && s.mutations.Count < m.maxTotal; i++)
            {
                float sum = 0f;
                foreach (var c in m.items)
                    if (Allowed(s, c, cfg)) sum += c.weight;
                if (sum <= 0f) break;
                float pick = random() * sum;
                MutationConfig hit = null;
                foreach (var c in m.items)
                {
                    if (!Allowed(s, c, cfg)) continue;
                    hit = c;
                    pick -= c.weight;
                    if (pick < 0f) break;
                }
                if (s.mutations.Count == 0) s.spotColor = Mathf.Min(m.spotColors.Length - 1, (int)(random() * m.spotColors.Length));
                s.mutations.Add(hit.id);
                fresh.Add(hit.id);
            }
            return fresh;
        }

        /// <summary>Passt die Veränderung zu Tierart und Dosis, und ist sie samt ihrer Gruppe noch frei?</summary>
        public static bool Allowed(AnimalStats s, MutationConfig c, GameConfig cfg)
        {
            if (c.animal != "both" && c.animal != (s.kind == AnimalKind.Cow ? "cow" : "hen")) return false;
            if (s.dose.A < c.minA || s.dose.B < c.minB || s.dose.C < c.minC) return false;
            foreach (var id in s.mutations)
            {
                if (id == c.id) return false;
                if (c.group.Length > 0 && Array.Exists(cfg.mutations.items, o => o.id == id && o.group == c.group)) return false;
            }
            return true;
        }
    }
}
