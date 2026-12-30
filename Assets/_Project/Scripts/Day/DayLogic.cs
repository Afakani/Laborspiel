using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Meta-Kreislauf ohne Szene (GDD 7, Prototyp startDay/endDay/updateBoss/updateTutorial):
    /// Schichtbeginn mit Soll, Quote mit Prämie, Einführung, Schichtende mit Planfortschritt oder Wiederholung.
    /// Wut-Änderungen passieren hier, Meldungen macht der Aufrufer. Sonderwunsch und Sonderauftrag sind gestrichen (D152).
    /// </summary>
    public static class DayLogic
    {
        /// <summary>Ergebnis eines Schichtendes.</summary>
        public struct DayResult
        {
            public bool met;
            public bool collapse;
            /// <summary>Alle Pläne erfüllt → Spielende „final“.</summary>
            public bool final;
            /// <summary>Wut am Maximum → entlassen.</summary>
            public bool fired;
            /// <summary>Zu viele verfehlte Pläne in Folge → Sibirien (geht vor der Entlassung).</summary>
            public bool siberia;
            public int planBefore;
        }

        // ---------- Schicht ----------

        public static void StartDay(GameState s, GameConfig cfg, Func<float> rnd)
        {
            s.dayNum++;
            var d = cfg.day;
            int p = Mathf.Clamp(s.planIdx, 0, d.targets.Length - 1);
            s.quota = new Quota
            {
                // Kopie: die Schicht darf die Config nie verändern (D224)
                target = new GoodsValues { m = d.targets[p].m, e = d.targets[p].e, f = d.targets[p].f },
                left = d.dayLengthSec,
                duration = d.dayLengthSec,
                prize = d.prizes[p]
            };
            // Kantinen-Schub und Schutzkittel gelten nur eine Schicht
            s.mealBoost = 1f;
            s.coatOn = false;
            // die geführte Einführung gibt es nur an Tag 1
            if (s.dayNum > 1) s.tutorialStep = -1;
        }

        /// <summary>Zeitschritt der Quote: Prämie bei Erfüllung, Meldung bei Ablauf.</summary>
        public static void Tick(GameState s, GameConfig cfg, float dt, List<DayEvent> events)
        {
            var q = s.quota;
            if (q == null) return;
            // Level-Modus & Tutorial-Tag: keine ablaufende Schichtuhr (entspanntes Üben im Tutorial, D212)
            if (!s.levelMode && !TutorialLogic.Active(s, cfg)) q.left -= dt;
            q.elapsed += dt;
            if (!q.met && q.Reached && (!q.needInspection || s.inspectionDoneAt > float.NegativeInfinity))
            {
                q.met = true;
                s.quotasMet++;
                s.AddAnger(cfg.anger.planMet, cfg);
                if (q.prize > 0f) s.AddMoney(q.prize);
                events.Add(DayEvent.PlanMet);
            }
            if (q.left <= 0f) events.Add(DayEvent.TimeUp);
        }

        /// <summary>Schichtende: Plan geschafft → nächster Plan, sonst Wut und Wiederholung. collapse = Infektionsfrist abgelaufen.</summary>
        public static DayResult EndDay(GameState s, GameConfig cfg, bool collapse)
        {
            var q = s.quota;
            var r = new DayResult { planBefore = s.planIdx, collapse = collapse, met = q != null && q.met && !collapse };
            if (q != null) s.meatTargetTotal += q.target.f;
            s.quota = null;
            // laufende Kontrolle endet mit der Schicht (ohne Prämie); der Kommissar kommt am nächsten Morgen wieder
            if (s.inspection != null)
            {
                s.inspection = null;
                s.inspectionAnnounced = false;
                s.inspectionDoneAt = s.playTime;
                s.nextInspectionAt = s.playTime + cfg.inspection.firstAfterDay2StartSec;
            }
            if (r.met)
            {
                s.planIdx++;
                s.failStreak = 0;
            }
            else
            {
                s.AddAnger(cfg.anger.planFailed, cfg);
                s.quotasFailed++;
                s.failStreak++;
            }
            r.final = s.planIdx >= cfg.day.plans;
            r.siberia = !r.met && s.failStreak >= cfg.endings.siberiaFailStreak;
            r.fired = !r.siberia && s.anger >= cfg.anger.max;
            return r;
        }

        /// <summary>Freischaltungen beim Erreichen eines Plan-Index (Prototyp checkUnlocks) als Textpfade mit Name.</summary>
        public static List<(string key, string name)> Unlocks(int planIdx, GameConfig cfg)
        {
            var list = new List<(string, string)>();
            var f = cfg.machinesFixed;
            if (f.cryo.unlockPlanIdx == planIdx && planIdx > 0) list.Add(("ui.toasts.unlockCryo", null));
            if (f.tasting.unlockPlanIdx == planIdx && planIdx > 0) list.Add(("ui.toasts.unlockTasting", null));
            if (f.ultimate.unlockPlanIdx == planIdx && planIdx > 0) list.Add(("ui.toasts.unlockUltRumor", null));
            return list;
        }

        // ---------- Lieferung ----------

        /// <summary>
        /// Bezahlung einer Lieferung mit Quote (Übererfüllung) und Lohn-Serie (StreakLogic). Liefert den Preis;
        /// newlyOver = Ware hat das Soll gerade überschritten.
        /// </summary>
        public static float Pay(GameState s, GameConfig cfg, char good, float tons, float quality, out bool newlyOver)
        {
            newlyOver = false;
            float pay = tons * Production.PayPerTon(cfg, good) * StreakLogic.Factor(s, cfg);
            var q = s.quota;
            if (q != null)
            {
                if (Quota.Get(q.prod, good) >= Quota.Get(q.target, good))
                {
                    pay *= 1f + cfg.day.overfulfilPayBonus;
                    int i = Quota.Index(good);
                    if (!q.over[i])
                    {
                        q.over[i] = true;
                        // Ohne Soll für diese Ware keine Meldung „übererfüllt“ (D224)
                        newlyOver = Quota.Get(q.target, good) > 0f;
                    }
                }
                Quota.Add(q.prod, good, tons);
            }
            return pay;
        }

        // Einführung (Tag 1): siehe TutorialLogic

        // ---------- Leerlauf ----------

        /// <summary>Leerlauf-Wut (GDD 7.2): nach idleAfterSec ohne Bewegung oder Aktion steigt die Wut. Liefert true beim ersten Mal.</summary>
        public static bool TickIdle(ref float idleTimer, bool busy, GameState s, GameConfig cfg, float dt)
        {
            if (busy)
            {
                idleTimer = 0f;
                return false;
            }
            bool wasIdle = idleTimer > cfg.anger.idleAfterSec;
            idleTimer += dt;
            if (idleTimer <= cfg.anger.idleAfterSec || s.directorAsleep) return false;
            s.AddAnger(cfg.anger.idlePerSec * dt, cfg);
            return !wasIdle;
        }
    }
}
