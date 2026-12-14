namespace PlanErfuellt
{
    /// <summary>
    /// Hinweis auf den nächsten Arbeitsschritt (auf Wunsch, D196): Nach der Einführung zeigt der Kasten in den ersten
    /// tutorial.nextStepPlans Plänen, was als Nächstes zu tun ist – klonen, mischen, Tank holen, einsetzen, begasen,
    /// weiterschicken. Nur mit Einführung (hintsOn), nicht während der geführten Schritte und nicht, solange ein
    /// Hinweis bei erstem Auftreten läuft. Reine Logik auf GameState und Config.
    /// </summary>
    public static class NextStepLogic
    {
        /// <summary>Was im Labor gerade los ist (aus der Szene).</summary>
        public struct Context
        {
            public AnimalState animal;
            /// <summary>Hat das Tier in der Kammer schon Serum bekommen?</summary>
            public bool dosed;
        }

        /// <summary>Soll der Nächster-Schritt-Hinweis überhaupt erscheinen?</summary>
        public static bool Active(GameState s, GameConfig cfg) =>
            s.hintsOn && !s.levelMode && !s.creativeMode && s.quota != null && s.planIdx < cfg.tutorial.nextStepPlans
            && !TutorialLogic.Active(s, cfg) && s.hint == null;

        /// <summary>Id des nächsten Schritts (Texte ui.tutorial.next.&lt;id&gt;), null = gerade nichts zu tun (Tier unterwegs).</summary>
        public static string Next(GameState s, GameConfig cfg, Context c)
        {
            if (s.contaminated) return "clean";
            if (s.beltBroken) return "belt";
            if (s.mixOutput != null && MixingLogic.CanTakeOutput(s, cfg)) return "takeSerum";
            if (c.animal == AnimalState.Empty) return "clone";
            if (c.animal != AnimalState.Ok && c.animal != AnimalState.Unstable) return null;   // Tier fährt ein oder aus
            if (c.dosed) return "advance";
            if (s.pultTank != null) return "gas";
            if (s.serums.Count > 0) return "insert";
            if (MixingLogic.IsMixing(s)) return "waitMix";
            if (s.mixOutput != null) return "takeSerum";
            return CanMixAnything(s) ? "mix" : "order";
        }

        static bool CanMixAnything(GameState s)
        {
            for (int i = 0; i < 3; i++)
                if (s.substances[i] > 0) return true;
            return false;
        }

        public static TutorialNextConfig Find(string id, GameConfig cfg)
        {
            if (cfg.tutorial.nextSteps == null) return null;
            foreach (var n in cfg.tutorial.nextSteps) if (n.id == id) return n;
            return null;
        }
    }
}
