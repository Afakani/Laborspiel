using System.Collections.Generic;
using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Tagesablauf, Quote, Sonderwünsche, Einführung, Spielwerte und Spielende (GDD 7, 13).</summary>
    public class DayTests
    {
        GameConfig cfg;
        readonly List<DayEvent> events = new List<DayEvent>();

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        GameState Started(int dayBefore = 0)
        {
            var s = GameState.Create(cfg);
            s.dayNum = dayBefore;
            DayLogic.StartDay(s, cfg, () => 0f);
            return s;
        }

        [Test]
        public void StartDaySetsQuotaAndEndsTutorialAfterDayOne()
        {
            var s = Started();
            Assert.AreEqual(1, s.dayNum);
            Assert.AreEqual(cfg.day.targets[0].m, s.quota.target.m);
            Assert.AreEqual(cfg.day.dayLengthSec, s.quota.left);
            Assert.AreEqual(cfg.day.prizes[0], s.quota.prize);
            Assert.AreEqual(0, s.tutorialStep, "Tag 1 mit Einführung");
            var s2 = Started(1);
            Assert.AreEqual(-1, s2.tutorialStep);
        }

        [Test]
        public void CheckboardStartsAtZeroForNextPlan()
        {
            var s = Started();
            float goal = s.quota.target.m;
            s.totals.m = goal;
            s.quota.prod.m = goal;
            var sb = new System.Text.StringBuilder();
            ClipboardView.AppendPlan(sb, s.quota);
            StringAssert.Contains("[X] MILCH", sb.ToString());
            s.quota.met = true;
            DayLogic.EndDay(s, cfg, false);
            DayLogic.StartDay(s, cfg, () => 0f);
            // gleiches Milch-Soll wie in Plan 1: darf nicht sofort als erfüllt gelten (D217)
            s.quota.target = new GoodsValues { m = goal };
            sb.Clear();
            ClipboardView.AppendPlan(sb, s.quota);
            StringAssert.Contains("[ ] MILCH: 0 /", sb.ToString());
            Assert.AreEqual(goal, s.totals.m, "Gesamtmenge bleibt für die Endabrechnung erhalten");
        }

        [Test]
        public void OverfulfilmentPaysMore()
        {
            var s = Started(1);
            float basePay = Production.PayPerTon(cfg, 'm');
            Assert.AreEqual(10f * basePay, DayLogic.Pay(s, cfg, 'm', 10f, 50f, out _), 0.001f, "unter Soll normal");
            s.quota.prod.m = s.quota.target.m;
            Assert.AreEqual(10f * basePay * (1f + cfg.day.overfulfilPayBonus), DayLogic.Pay(s, cfg, 'm', 10f, 50f, out bool over), 0.001f);
            Assert.IsTrue(over, "erste Übererfüllung wird gemeldet");
            DayLogic.Pay(s, cfg, 'm', 1f, 50f, out over);
            Assert.IsFalse(over, "nur einmal");
        }

        [Test]
        public void PlanMetPaysPrizeAndCalmsDirector()
        {
            var s = Started();
            s.anger = 50f;
            float money = s.Money;
            s.quota.prod.m = s.quota.target.m;
            s.quota.prod.e = s.quota.target.e;
            s.quota.prod.f = s.quota.target.f;
            events.Clear();
            DayLogic.Tick(s, cfg, 0.1f, events);
            CollectionAssert.Contains(events, DayEvent.PlanMet);
            Assert.AreEqual(money + cfg.day.prizes[0], s.Money, 0.001f);
            Assert.AreEqual(50f + cfg.anger.planMet, s.anger, 0.001f);
            var r = DayLogic.EndDay(s, cfg, false);
            Assert.IsTrue(r.met);
            Assert.AreEqual(1, s.planIdx);
            Assert.IsNull(s.quota);
        }

        [Test]
        public void FailedDayRepeatsAndAngers()
        {
            var s = Started();
            s.tutorialStep = -1;
            events.Clear();
            DayLogic.Tick(s, cfg, cfg.day.dayLengthSec + 1f, events);
            CollectionAssert.Contains(events, DayEvent.TimeUp);
            var r = DayLogic.EndDay(s, cfg, false);
            Assert.IsFalse(r.met);
            Assert.AreEqual(0, s.planIdx);
            Assert.AreEqual(1, s.quotasFailed);
            Assert.AreEqual(cfg.anger.planFailed, s.anger, 0.001f);
            s.anger = cfg.anger.max - 1f;
            DayLogic.StartDay(s, cfg, () => 0f);
            Assert.IsTrue(DayLogic.EndDay(s, cfg, false).fired);
        }

        [Test]
        public void FailStreakSendsToSiberiaAndMetResetsIt()
        {
            int n = cfg.endings.siberiaFailStreak;
            var s = Started();
            for (int i = 1; i < n; i++)
            {
                var r = DayLogic.EndDay(s, cfg, false);
                Assert.IsFalse(r.siberia, $"nach {i} Fehltagen noch nicht");
                Assert.AreEqual(i, s.failStreak);
                s.anger = 0f;
                DayLogic.StartDay(s, cfg, () => 0f);
            }
            // erfüllter Plan setzt die Serie zurück
            s.quota.met = true;
            Assert.IsTrue(DayLogic.EndDay(s, cfg, false).met);
            Assert.AreEqual(0, s.failStreak);
            for (int i = 1; i <= n; i++)
            {
                DayLogic.StartDay(s, cfg, () => 0f);
                s.anger = cfg.anger.max;
                var r = DayLogic.EndDay(s, cfg, false);
                Assert.AreEqual(i == n, r.siberia);
                Assert.IsFalse(r.siberia && r.fired, "Sibirien geht vor der Entlassung");
            }
        }

        [Test]
        public void CollapseCountsAsFailedEvenIfMet()
        {
            var s = Started();
            s.quota.met = true;
            var r = DayLogic.EndDay(s, cfg, true);
            Assert.IsFalse(r.met);
            Assert.AreEqual(0, s.planIdx);
        }

        [Test]
        public void LastPlanEndsTheGame()
        {
            var s = GameState.Create(cfg);
            s.planIdx = cfg.day.plans - 1;
            DayLogic.StartDay(s, cfg, () => 0f);
            s.quota.met = true;
            Assert.IsTrue(DayLogic.EndDay(s, cfg, false).final);
        }

        [Test]
        public void TutorialFollowsTheCoreLoop()
        {
            var s = Started();
            events.Clear();
            var none = new TutorialLogic.Context();
            TutorialLogic.Tick(s, cfg, none, 0.1f, events);
            Assert.AreEqual("mix", TutorialLogic.Current(s, cfg).id, "startet beim Mischen");

            // 1. mix -> clone
            s.serums.Add(new Serum(new Dose(1, 1, 1), SerumStage.Ready));
            TutorialLogic.Tick(s, cfg, none, 0.1f, events);
            Assert.AreEqual("clone", TutorialLogic.Current(s, cfg).id);

            // 2. clone -> pultTank
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { hasAnimal = true }, 0.1f, events);
            Assert.AreEqual("pultTank", TutorialLogic.Current(s, cfg).id);

            // 3. pultTank -> spray
            s.pultTank = s.serums[0];
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { hasAnimal = true }, 0.1f, events);
            Assert.AreEqual("spray", TutorialLogic.Current(s, cfg).id);

            // 4. spray -> process
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { hasAnimal = true, animalDosed = true }, 0.1f, events);
            Assert.AreEqual("process", TutorialLogic.Current(s, cfg).id);

            // 5. process -> destroy
            s.totals.f = 1f;
            TutorialLogic.Tick(s, cfg, none, 0.1f, events);
            Assert.AreEqual("destroy", TutorialLogic.Current(s, cfg).id);

            // 6. destroy -> beltRepair
            s.beltBroken = true;
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { destroyed = true }, 0.1f, events);
            Assert.AreEqual("beltRepair", TutorialLogic.Current(s, cfg).id);

            // 7. beltRepair -> centrifuge
            s.beltBroken = false;
            TutorialLogic.Tick(s, cfg, none, 0.1f, events);
            Assert.AreEqual("centrifuge", TutorialLogic.Current(s, cfg).id);

            // 6. centrifuge -> cryo
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { centrifuged = true }, 0.1f, events);
            Assert.AreEqual("cryo", TutorialLogic.Current(s, cfg).id);

            // 7. cryo -> taste
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { cryoDone = true }, 0.1f, events);
            Assert.AreEqual("taste", TutorialLogic.Current(s, cfg).id);

            // 8. taste -> checkboard
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { tasted = true }, 0.1f, events);
            Assert.AreEqual("checkboard", TutorialLogic.Current(s, cfg).id);

            // 9. checkboard -> order
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { checkboardOpened = true }, 0.1f, events);
            Assert.AreEqual("order", TutorialLogic.Current(s, cfg).id);
            TutorialLogic.Tick(s, cfg, none, 100f, events);
            Assert.AreEqual("order", TutorialLogic.Current(s, cfg).id, "Bestellen ist kein Lese-Schritt");

            // 10. order -> sleep
            s.pendingOrder = new int[OrderLogic.Items];
            TutorialLogic.Tick(s, cfg, none, 0.1f, events);
            Assert.AreEqual("sleep", TutorialLogic.Current(s, cfg).id);

            // 11. sleep -> done
            TutorialLogic.Tick(s, cfg, new TutorialLogic.Context { slept = true }, 0.1f, events);
            Assert.AreEqual(-1, s.tutorialStep);
            CollectionAssert.Contains(events, DayEvent.TutorialDone);
        }

        [Test]
        public void IdleAngerAfterDelay()
        {
            var s = GameState.Create(cfg);
            float idle = 0f;
            Assert.IsFalse(DayLogic.TickIdle(ref idle, false, s, cfg, cfg.anger.idleAfterSec - 0.5f));
            Assert.AreEqual(0f, s.anger);
            Assert.IsTrue(DayLogic.TickIdle(ref idle, false, s, cfg, 1f), "erstes Mal Leerlauf meldet");
            Assert.Greater(s.anger, 0f);
            Assert.IsFalse(DayLogic.TickIdle(ref idle, false, s, cfg, 1f));
            DayLogic.TickIdle(ref idle, true, s, cfg, 1f);
            Assert.AreEqual(0f, idle);
        }

        [Test]
        public void WorldValuesAndEndings()
        {
            var s = GameState.Create(cfg);
            var w = WorldValues.Compute(s, cfg);
            Assert.AreEqual(cfg.world.popMax, w.pop, 0.001f, "Start ohne Hunger");
            Assert.AreEqual(cfg.world.envMax, w.env, 0.001f);
            s.explosions = 2;
            Assert.AreEqual(cfg.world.envMax - 2 * cfg.world.envPerExplosion, WorldValues.Compute(s, cfg).env, 0.001f);
            Assert.AreEqual("hero_alive", WorldValues.EndingKey(GameOverKind.Final, s, cfg));
            Production.Deliver(s, cfg, 'm', 100f, 0f);
            Assert.AreEqual("hero_dead", WorldValues.EndingKey(GameOverKind.Final, s, cfg), "Volk verhungert bei Qualität 0");
            Assert.AreEqual("fired", WorldValues.EndingKey(GameOverKind.Fired, s, cfg));
        }
    }
}
