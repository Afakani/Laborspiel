using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Level-Modus (auf Wunsch): 5 Level à ca. 1 Minute, Ziel statt Schichtuhr, fester Vorrat statt Geld und Bestellen.
    /// Reine Regeln ohne Szene. Die Level stehen in Balancing.json unter levels, Texte unter ui.levels.
    /// Das Level ist der Plan-Index (GameState.planIdx); Zustand: GameState.levelMode.
    /// </summary>
    public static class LevelLogic
    {
        /// <summary>Aktuelles Level oder null (kein Level-Modus bzw. keine Level in der Config).</summary>
        public static LevelConfig Current(GameState s, GameConfig cfg)
        {
            if (s == null || !s.levelMode) return null;
            var items = cfg.levels.items;
            if (items == null || items.Length == 0) return null;
            return items[Mathf.Clamp(s.planIdx, 0, items.Length - 1)];
        }

        public static int Count(GameConfig cfg) => cfg.levels.items != null ? cfg.levels.items.Length : 0;

        /// <summary>Ist dieses Risiko im aktuellen Level aktiv? Außerhalb des Level-Modus immer.</summary>
        public static bool RiskOn(GameState s, GameConfig cfg, string id)
        {
            if (!s.levelMode) return true;
            var l = Current(s, cfg);
            return l != null && l.risks != null && System.Array.IndexOf(l.risks, id) >= 0;
        }

        /// <summary>Darf ein Huhn geklont werden?</summary>
        public static bool HenOn(GameState s, GameConfig cfg)
        {
            if (!s.levelMode) return true;
            var l = Current(s, cfg);
            return l == null || l.hen;
        }

        /// <summary>Kommt in diesem Level ein Kommissar?</summary>
        public static bool InspectionOn(GameState s, GameConfig cfg)
        {
            var l = Current(s, cfg);
            return l != null && l.inspection;
        }

        /// <summary>Ist die Station (Interactable.Key) im aktuellen Level benutzbar? Außerhalb des Level-Modus immer.</summary>
        public static bool StationOn(string key)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || !gm.State.levelMode || key == null) return true;
            var cfg = gm.Config;
            if (System.Array.IndexOf(cfg.levels.stationsOff, key) >= 0) return false;
            if (key == "centrifuge" || key == "cryo")
            {
                var l = Current(gm.State, cfg);
                return l != null && l.ultimate;
            }
            return true;
        }

        /// <summary>
        /// Levelbeginn (nach DayLogic.StartDay): Ziel, Vorrat und Kasse aus dem Level, Zustand des Labors zurücksetzen,
        /// Kontrolle für Level mit Kommissar einplanen.
        /// </summary>
        public static void StartLevel(GameState s, GameConfig cfg)
        {
            var l = Current(s, cfg);
            if (l == null) return;
            var q = s.quota;
            q.target = new GoodsValues { m = l.goal.m, e = l.goal.e, f = l.goal.f };
            q.needUltimate = l.ultimate;
            q.needInspection = l.inspection;
            q.ultDone = false;
            q.prize = 0f;
            q.elapsed = 0f;

            s.substances[0] = l.inventory.A;
            s.substances[1] = l.inventory.B;
            s.substances[2] = l.inventory.C;
            s.antidote = l.antidote;
            s.cloths = l.cloths;
            s.vodka = 0;
            s.caviar = 0;
            s.pendingOrder = null;
            s.SetMoney(cfg.levels.startMoney);

            s.serums.Clear();
            s.mix = default;
            s.mixTimer = 0f;
            s.mixPending = null;
            s.mixOutput = null;
            s.centrifuge = null;
            s.cryo = null;
            s.lastSprayed = null;
            s.selectedSerum = 0;

            s.contaminated = false;
            s.cleanTimer = 0f;
            s.blackoutTimer = 0f;
            s.chamberCovered = false;
            s.beltBroken = false;
            s.rackHidden = false;
            s.infected = false;
            s.infectionLevel = 0f;
            s.anger = 0f;
            s.authority = 0f;

            s.inspection = null;
            s.inspectionAnnounced = false;
            s.inspectionDoneAt = float.NegativeInfinity;
            s.bossAt = 0f;
            s.nextInspectionAt = l.inspection ? s.playTime + l.inspectionAfterSec : float.PositiveInfinity;
            s.NotifyInventoryChanged();
        }

        // ---------- Zeiten ----------

        /// <summary>Zeit als m:ss.</summary>
        public static string Clock(float sec)
        {
            int t = Mathf.Max(0, Mathf.FloorToInt(sec));
            return $"{t / 60}:{t % 60:00}";
        }

        static string BestKey(int level) => "levelBest" + level;

        /// <summary>Bestzeit des Levels in Sekunden oder −1 (noch keine).</summary>
        public static float BestTime(int level) => PlayerPrefs.GetFloat(BestKey(level), -1f);

        /// <summary>Zeit eintragen; true = neue Bestzeit.</summary>
        public static bool RecordTime(int level, float sec)
        {
            float best = BestTime(level);
            if (best >= 0f && sec >= best) return false;
            PlayerPrefs.SetFloat(BestKey(level), sec);
            return true;
        }
    }
}
