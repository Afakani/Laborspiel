namespace PlanErfuellt
{
    /// <summary>
    /// Lohn-Serie (D223): Jedes ohne Zwischenfall verarbeitete Tier verlängert die Serie, ab bestimmten Längen steigt der
    /// Lohn pro Tonne (day.payStreak). Explosion und VERNICHTUNG setzen sie auf null. Tonnen und Plan bleiben unberührt.
    /// Die Serie läuft über Schichten weiter. Reine Logik auf GameState und Config.
    /// </summary>
    public static class StreakLogic
    {
        /// <summary>Lohnfaktor der laufenden Serie (1 = keine Stufe erreicht).</summary>
        public static float Factor(GameState s, GameConfig cfg) => FactorAt(s.cleanStreak, cfg);

        /// <summary>Aufschlag in Prozent für Anzeige und Meldung.</summary>
        public static int BonusPercent(GameState s, GameConfig cfg) => UnityEngine.Mathf.RoundToInt((Factor(s, cfg) - 1f) * 100f);

        static float FactorAt(int animals, GameConfig cfg)
        {
            float f = 1f;
            foreach (var step in cfg.day.payStreak)
                if (animals >= step.animals && step.factor > f) f = step.factor;
            return f;
        }

        /// <summary>Tier sauber verarbeitet. true = neue Lohnstufe erreicht.</summary>
        public static bool Add(GameState s, GameConfig cfg)
        {
            float before = Factor(s, cfg);
            s.cleanStreak++;
            return Factor(s, cfg) > before;
        }

        /// <summary>Zwischenfall. true = es ging eine Lohnstufe verloren.</summary>
        public static bool Break(GameState s, GameConfig cfg)
        {
            bool lost = Factor(s, cfg) > 1f;
            s.cleanStreak = 0;
            return lost;
        }
    }
}
