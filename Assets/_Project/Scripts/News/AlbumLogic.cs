using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Mutationsalbum (D248): merkt sich, welche Veränderungen schon einmal an einem Tier zu sehen waren, zahlt für
    /// jede neue eine kleine Fundprämie und liefert den Hinweis für noch fehlende. Lustige Liste und Gruselmodus zählen getrennt.
    /// </summary>
    public static class AlbumLogic
    {
        /// <summary>Schlüssel einer Mutation in GameState.logbookNew.</summary>
        public static string Key(string id) => "M:" + id;

        public static MutationConfig[] Items(GameConfig cfg, bool creepy) => creepy ? cfg.mutations.creepyItems : cfg.mutations.items;

        public static int Found(GameState s, GameConfig cfg, bool creepy)
        {
            int n = 0;
            foreach (var c in Items(cfg, creepy)) if (s.foundMutations.Contains(c.id)) n++;
            return n;
        }

        /// <summary>Neue Veränderungen eintragen; liefert die erstmals entdeckten. Im Level-Modus wird nicht gesammelt.</summary>
        public static List<string> Add(GameState s, GameConfig cfg, List<string> ids, out float bonus)
        {
            var found = new List<string>();
            bonus = 0f;
            if (s.levelMode) return found;
            foreach (var id in ids)
            {
                if (!s.foundMutations.Add(id)) continue;
                s.logbookNew.Add(Key(id));
                found.Add(id);
            }
            if (s.creativeMode || found.Count == 0) return found;
            bonus = found.Count * cfg.album.foundBonus;
            s.AddMoney(bonus);
            return found;
        }

        /// <summary>Tier für das Sammelbild: Kuh, außer die Veränderung gibt es nur beim Huhn.</summary>
        public static AnimalKind PictureKind(MutationConfig c) => c.animal == "hen" ? AnimalKind.Hen : AnimalKind.Cow;

        /// <summary>Hinweis auf eine fehlende Mutation: Tierart und nötige Stoffe oder „Zufallsfund“.</summary>
        public static string Hint(MutationConfig c, GameConfig cfg, TextDatabase t)
        {
            var parts = new List<string>();
            var need = new Dose(c.minA, c.minB, c.minC);
            for (int i = 0; i < 3; i++)
                if (need[i] > 0) parts.Add(t.Format("ui.album.dose", ("name", cfg.substances[i].displayName), ("n", need[i])));
            if (c.surprise || parts.Count == 0) parts.Insert(0, t.Get("ui.album.surprise"));
            return t.Format("ui.album.hint", ("animal", t.Get("ui.album." + c.animal)), ("list", string.Join(", ", parts)));
        }
    }
}
