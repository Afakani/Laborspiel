namespace PlanErfuellt
{
    /// <summary>
    /// Geführte Einführung an Tag 1 (D212, gekürzt D221): Mischen, Klonen, Tank einsetzen, Sprühen, WEITER. Die Uhr
    /// steht so lange, danach läuft Tag 1 normal weiter. Alles andere erklärt HintLogic, wenn es zum ersten Mal vorkommt.
    /// Welche Schritte laufen, steht in tutorial.steps; die früheren Übungen (Notfall, Band, Zentrifuge, Kryo,
    /// Verkostung, Bestellen, Schlafen) lassen sich dort wieder eintragen.
    /// </summary>
    public static class TutorialLogic
    {
        /// <summary>Was im Labor gerade los ist.</summary>
        public struct Context
        {
            public bool mixingOpen;
            public bool hasAnimal;
            public bool animalDosed;
            public bool destroyed;
            public bool centrifuged;
            public bool cryoDone;
            public bool tasted;
            public bool checkboardOpened;
            public bool slept;
        }

        public static bool Active(GameState s, GameConfig cfg) => s != null && cfg != null && s.tutorialStep >= 0 && s.tutorialStep < cfg.tutorial.steps.Length;

        public static TutorialStepConfig Current(GameState s, GameConfig cfg) => Active(s, cfg) ? cfg.tutorial.steps[s.tutorialStep] : null;

        public static bool IsStep(GameState s, GameConfig cfg, string id)
        {
            var cur = Current(s, cfg);
            return cur != null && cur.id == id;
        }

        static bool HasCentrifuged(GameState s)
        {
            if (s.pultTank != null && (s.pultTank.IsConcentrated || s.pultTank.stage == SerumStage.Centrifuged)) return true;
            for (int i = 0; i < s.serums.Count; i++)
                if (s.serums[i].IsConcentrated || s.serums[i].stage == SerumStage.Centrifuged) return true;
            return false;
        }

        static bool HasFrozen(GameState s)
        {
            if (s.pultTank != null && (s.pultTank.frozen || s.pultTank.IsUltimate)) return true;
            for (int i = 0; i < s.serums.Count; i++)
                if (s.serums[i].frozen || s.serums[i].IsUltimate) return true;
            return false;
        }

        public static bool Done(string id, GameState s, Context c, GameConfig cfg) => id switch
        {
            "walkMixing" => c.mixingOpen || s.serums.Count > 0 || c.animalDosed,
            "mix" => s.serums.Count > 0 || s.pultTank != null || c.animalDosed,
            "centrifuge" => c.centrifuged || HasCentrifuged(s),
            "cryo" => c.cryoDone || HasFrozen(s),
            "clone" => c.hasAnimal,
            "pultTank" => s.pultTank != null || c.animalDosed,
            "spray" => c.animalDosed,
            "taste" => c.tasted,
            "process" => s.totals.f > 0f,
            "destroy" => c.destroyed,
            "beltRepair" => !s.beltBroken,
            "checkboard" => c.checkboardOpened,
            "order" => s.pendingOrder != null,
            "sleep" => c.slept,
            _ => s.tutorialTime >= cfg.tutorial.readSec
        };

        /// <summary>Zeitschritt: nächster Schritt (TutorialStep) bzw. Ende (TutorialDone) als Ereignis.</summary>
        public static void Tick(GameState s, GameConfig cfg, Context c, float dt, System.Collections.Generic.List<DayEvent> events)
        {
            if (!Active(s, cfg)) return;
            s.tutorialTime += dt;
            if (!Done(cfg.tutorial.steps[s.tutorialStep].id, s, c, cfg)) return;
            s.tutorialStep++;
            s.tutorialTime = 0f;
            if (s.tutorialStep >= cfg.tutorial.steps.Length)
            {
                s.tutorialStep = -1;
                events.Add(DayEvent.TutorialDone);
            }
            else events.Add(DayEvent.TutorialStep);
        }

        /// <summary>
        /// Pflicht-Mischung bis zum Schritt „mix“ (auf Wunsch: in der Einführung klappt nur die vorgegebene Mischung).
        /// null = freie Wahl.
        /// </summary>
        public static Dose? RequiredMix(GameState s, GameConfig cfg)
        {
            var d = cfg.tutorial.mixDose;
            // nur während einer Schicht (die Einführung läuft nur dort)
            if (!Active(s, cfg) || s.quota == null || d == null || d.Length < 3) return null;
            int mix = System.Array.FindIndex(cfg.tutorial.steps, x => x.id == "mix");
            return mix >= 0 && s.tutorialStep <= mix ? new Dose(d[0], d[1], d[2]) : (Dose?)null;
        }

        /// <summary>
        /// Pflicht-Bestellung im Schritt „order“: genau die empfohlene Bestellung (ungekürzt). Reicht die Kasse nicht,
        /// ist die Wahl frei (null), damit die Einführung nicht hängen bleibt.
        /// </summary>
        public static int[] RequiredOrder(GameState s, GameConfig cfg)
        {
            var step = Current(s, cfg);
            if (step == null || step.id != "order") return null;
            var r = OrderLogic.Recommended(s, cfg, false);
            return r != null && OrderLogic.Sum(cfg, r) <= s.Money ? r : null;
        }

        /// <summary>Einführung regulär abschließen (z. B. nach dem Schlafen im Bett).</summary>
        public static void Complete(GameState s)
        {
            s.tutorialStep = -1;
            s.tutorialTime = 0f;
        }

        /// <summary>Einführung abbrechen (Pause-Knopf), samt Hinweisen.</summary>
        public static void Skip(GameState s)
        {
            s.tutorialStep = -1;
            s.tutorialTime = 0f;
            s.hintsOn = false;
            s.hint = null;
        }
    }
}
