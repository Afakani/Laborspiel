using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Regeln der Mischstation (GDD 4.2, Prototyp startMix/finishMix). Arbeitet nur auf GameState und Config,
    /// damit sie ohne Szene testbar sind.
    /// </summary>
    public static class MixingLogic
    {
        /// <summary>Höchste einstellbare Dosis für Stoff i: Lagerbestand, höchstens sliderMax (im Kreativ-Modus immer sliderMax).</summary>
        public static int MaxDose(GameState s, GameConfig cfg, int i) => s.creativeMode ? cfg.mixing.sliderMax : Mathf.Min(cfg.mixing.sliderMax, s.substances[i]);

        /// <summary>Regler setzen (begrenzt durch Lager).</summary>
        public static void SetDose(GameState s, GameConfig cfg, int i, int value)
        {
            int v = Mathf.Clamp(value, 0, MaxDose(s, cfg, i));
            var d = s.mix;
            s.mix = new Dose(i == 0 ? v : d.A, i == 1 ? v : d.B, i == 2 ? v : d.C);
        }

        /// <summary>Hebel ziehen: Stoff i um 1 Dosis erhöhen (begrenzt durch Lager und sliderMax).</summary>
        public static Feedback TryAddDose(GameState s, GameConfig cfg, int i)
        {
            if (s.mix[i] >= cfg.mixing.sliderMax) return Feedback.Error("ui.errors.leverMax", ("max", cfg.mixing.sliderMax));
            if (!s.creativeMode && s.mix[i] >= s.substances[i]) return Feedback.Error("ui.errors.leverEmpty", ("code", cfg.substances[i].code));
            SetDose(s, cfg, i, s.mix[i] + 1);
            return Feedback.Ok;
        }

        /// <summary>Alle Hebel zurück auf 0 (nichts wird verbraucht).</summary>
        public static void ResetDoses(GameState s) => s.mix = Dose.Zero;

        /// <summary>Regler nachziehen, falls das Lager kleiner geworden ist.</summary>
        public static void ClampToStock(GameState s, GameConfig cfg)
        {
            for (int i = 0; i < 3; i++)
                if (s.mix[i] > MaxDose(s, cfg, i)) SetDose(s, cfg, i, s.mix[i]);
        }

        public static bool IsMixing(GameState s) => s.mixTimer > 0f;

        /// <summary>Reicht das Lager für die Dosis (im Kreativ-Modus immer)?</summary>
        public static bool HasStock(GameState s, Dose d)
        {
            if (s.creativeMode) return true;
            for (int i = 0; i < 3; i++)
                if (s.substances[i] < d[i]) return false;
            return true;
        }

        /// <summary>Kann die Lochkarte die letzte Mischung an den Hebeln einstellen?</summary>
        public static bool CanRecall(GameState s) =>
            s.lastMix.HasValue && !IsMixing(s) && s.mixOutput == null && s.mix.Key != s.lastMix.Value.Key && HasStock(s, s.lastMix.Value);

        /// <summary>Lochkarte: Hebel auf die letzte Mischung stellen (verbraucht nichts, gemischt wird erst mit MISCHEN).</summary>
        public static Feedback TryRecall(GameState s, GameConfig cfg)
        {
            if (!s.lastMix.HasValue) return Feedback.Error("ui.errors.noRecipeCard");
            if (IsMixing(s)) return Feedback.Error("ui.errors.mixBusy");
            if (s.mixOutput != null) return Feedback.Error("ui.errors.mixOutputPending");
            var d = s.lastMix.Value;
            for (int i = 0; i < 3; i++)
                if (!s.creativeMode && s.substances[i] < d[i]) return Feedback.Error("ui.errors.notEnough", ("code", cfg.substances[i].code));
            s.mix = d;
            return Feedback.Ok;
        }

        /// <summary>Kann jetzt gemischt werden (Knopf aktiv)?</summary>
        public static bool CanMix(GameState s, GameConfig cfg) =>
            s.mix.Total > 0 && !IsMixing(s) && s.mixOutput == null && s.serums.Count < cfg.mixing.rackSize;

        /// <summary>Mischen starten: Stoffe verbrauchen, Timer setzen, Regler leeren.</summary>
        public static Feedback TryStartMix(GameState s, GameConfig cfg)
        {
            var m = s.mix;
            if (IsMixing(s)) return Feedback.Error("ui.errors.mixBusy");
            if (s.mixOutput != null) return Feedback.Error("ui.errors.mixOutputPending");
            if (m.Total == 0) return Feedback.Error("ui.errors.mixEmpty");
            // Einführung: nur die vorgegebene Mischung
            var need = TutorialLogic.RequiredMix(s, cfg);
            if (need.HasValue && m.Key != need.Value.Key)
                return Feedback.Error("ui.errors.tutorialMix", ("a", need.Value.A), ("b", need.Value.B), ("c", need.Value.C));
            if (s.serums.Count >= cfg.mixing.rackSize) return Feedback.Error("ui.errors.rackFull", ("n", cfg.mixing.rackSize));
            if (!s.creativeMode)
            {
                for (int i = 0; i < 3; i++)
                    if (s.substances[i] < m[i]) return Feedback.Error("ui.errors.notEnough", ("code", cfg.substances[i].code));

                for (int i = 0; i < 3; i++) s.substances[i] -= m[i];
            }
            s.mixPending = m;
            s.lastMix = m;
            s.mixTimer = cfg.mixing.mixTimeSec;
            s.mix = Dose.Zero;
            return Feedback.Ok;
        }

        /// <summary>Zeit weiterlaufen lassen; gibt das fertige Serum zurück (sonst null).</summary>
        public static Serum Tick(GameState s, GameConfig cfg, float dt)
        {
            if (!IsMixing(s)) return null;
            s.mixTimer -= dt;
            if (s.mixTimer > 0f) return null;
            s.mixTimer = 0f;
            var d = s.mixPending ?? Dose.Zero;
            s.mixPending = null;
            var serum = new Serum(d, cfg.UltimateForRecipe(d) != null ? SerumStage.Raw : SerumStage.Ready);
            s.mixOutput = serum;   // liegt am Auslass, bis man es entnimmt
            return serum;
        }

        /// <summary>Kann das Serum vom Auslass ins Regal (Regal nicht voll)?</summary>
        public static bool CanTakeOutput(GameState s, GameConfig cfg) => s.mixOutput != null && s.serums.Count < cfg.mixing.rackSize;

        /// <summary>Serum vom Auslass ins Regal legen.</summary>
        public static Feedback TakeOutput(GameState s, GameConfig cfg)
        {
            if (s.mixOutput == null) return Feedback.Error("ui.errors.noSerum");
            if (s.serums.Count >= cfg.mixing.rackSize) return Feedback.Error("ui.errors.rackFull", ("n", cfg.mixing.rackSize));
            s.serums.Add(s.mixOutput);
            s.mixOutput = null;
            return Feedback.Ok;
        }
    }
}
