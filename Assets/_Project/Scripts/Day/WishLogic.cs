using System;
using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>
    /// Sonderwünsche des Direktors (D242): Er will ein Tier mit einer bestimmten Veränderung sehen. Steht es lebend in der
    /// Kammer, gibt es Geld und weniger Wut; läuft die Zeit ab, passiert nichts weiter. Reine Regeln.
    /// </summary>
    public static class WishLogic
    {
        public static AnimalKind KindOf(DirectorWishConfig w) => w.animal == "hen" ? AnimalKind.Hen : AnimalKind.Cow;

        /// <summary>Neuen Wunsch passend zum Plan auslosen; was schon in der Kammer steht, wünscht er sich nicht. false = keiner möglich.</summary>
        public static bool Start(GameState s, GameConfig cfg, AnimalStats inChamber, float roll)
        {
            if (s.wish != null) return false;
            var free = new List<DirectorWishConfig>();
            foreach (var w in cfg.directorActs.wishes)
                if (s.planIdx + 1 >= w.fromPlan && !Fulfils(inChamber, w.id, KindOf(w))) free.Add(w);
            if (free.Count == 0) return false;
            var pick = free[Math.Min(free.Count - 1, (int)(roll * free.Count))];
            s.wish = new DirectorWish { id = pick.id, kind = KindOf(pick), left = cfg.directorActs.wishSec };
            return true;
        }

        /// <summary>Hat das Tier in der Kammer (null = keins) die gewünschte Veränderung?</summary>
        public static bool Fulfils(AnimalStats a, string id, AnimalKind kind) => a != null && a.kind == kind && a.mutations.Contains(id);

        public static WishEvent Tick(GameState s, GameConfig cfg, AnimalStats inChamber, float dt)
        {
            var w = s.wish;
            if (w == null) return WishEvent.None;
            if (Fulfils(inChamber, w.id, w.kind))
            {
                Pay(s, cfg);
                return WishEvent.Done;
            }
            w.left -= dt;
            if (w.left > 0f) return WishEvent.None;
            s.wish = null;
            return WishEvent.Missed;
        }

        /// <summary>Wunsch erfüllt: Belohnung, der Wunsch ist weg.</summary>
        public static void Pay(GameState s, GameConfig cfg)
        {
            s.wish = null;
            s.AddMoney(cfg.directorActs.wishMoney);
            s.earned += cfg.directorActs.wishMoney;
            s.AddAnger(cfg.directorActs.wishAnger, cfg);
        }

        /// <summary>Nötige Gesamtdosis für die Veränderung (für den Rezept-Hinweis).</summary>
        public static Dose Recipe(DirectorWish w, GameConfig cfg, bool creepy)
        {
            var c = Array.Find(creepy ? cfg.mutations.creepyItems : cfg.mutations.items, m => m.id == w.id && !m.surprise);
            return c != null ? new Dose(c.minA, c.minB, c.minC) : Dose.Zero;
        }

        /// <summary>Serum im Kaviar: true = er bemerkt es und wird wütend; sonst wirkt der Kaviar normal. Das Serum bleibt erhalten.</summary>
        public static Feedback SpiceCaviar(GameState s, GameConfig cfg, float roll, out bool caught)
        {
            caught = false;
            if (s.caviar <= 0) return Feedback.Error("ui.errors.noCaviar");
            if (s.serums.Count == 0) return Feedback.Error("ui.prompts.spiceNoSerum");
            caught = roll < cfg.directorActs.spiceCatchChance;
            if (!caught) return RoomLogic.DeliverCaviar(s, cfg, 1f, out _);
            s.caviar--;
            s.AddAnger(cfg.directorActs.spiceAnger, cfg);
            s.NotifyInventoryChanged();
            return Feedback.Ok;
        }
    }
}
