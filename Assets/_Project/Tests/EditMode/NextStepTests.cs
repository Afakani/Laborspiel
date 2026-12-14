using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Hinweis auf den nächsten Arbeitsschritt (D196) und Lochkarte der letzten Mischung (D197).</summary>
    public class NextStepTests
    {
        GameConfig cfg;

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        GameState Started()
        {
            var s = GameState.Create(cfg);
            DayLogic.StartDay(s, cfg, () => 0.5f);
            s.tutorialStep = -1;
            s.hintsOn = true;
            return s;
        }

        static NextStepLogic.Context Animal(AnimalState a, bool dosed = false) => new NextStepLogic.Context { animal = a, dosed = dosed };

        [Test]
        public void EveryNextStepHasTextAndTarget()
        {
            var t = TestData.Texts();
            Assert.IsNotEmpty(cfg.tutorial.nextSteps);
            foreach (var n in cfg.tutorial.nextSteps)
            {
                string text = t.Get("ui.tutorial.next." + n.id);
                Assert.IsFalse(string.IsNullOrEmpty(text) || text.StartsWith("ui."), n.id);
                Assert.IsFalse(string.IsNullOrEmpty(n.target), n.id);
            }
            Assert.IsFalse(t.Get("ui.tutorial.nextTitle").StartsWith("ui."));
        }

        [Test]
        public void ActiveOnlyInFirstPlansWithHints()
        {
            var s = Started();
            Assert.IsTrue(NextStepLogic.Active(s, cfg), "Plan 1 mit Einführung");
            s.planIdx = cfg.tutorial.nextStepPlans;
            Assert.IsFalse(NextStepLogic.Active(s, cfg), "ab Plan nextStepPlans + 1 nicht mehr");
            s = Started();
            s.hintsOn = false;
            Assert.IsFalse(NextStepLogic.Active(s, cfg), "ohne Einführung");
            s = Started();
            s.hint = "belt";
            Assert.IsFalse(NextStepLogic.Active(s, cfg), "ein Hinweis bei erstem Auftreten hat Vorrang");
            s = Started();
            s.tutorialStep = 0;
            Assert.IsFalse(NextStepLogic.Active(s, cfg), "nicht während der geführten Schritte");
        }

        [Test]
        public void FollowsTheWorkflow()
        {
            var s = Started();
            Assert.AreEqual("clone", NextStepLogic.Next(s, cfg, Animal(AnimalState.Empty)));
            Assert.IsNull(NextStepLogic.Next(s, cfg, Animal(AnimalState.Enter)), "Tier fährt ein");
            Assert.AreEqual("mix", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
            s.mixTimer = 1f;
            Assert.AreEqual("waitMix", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
            s.mixTimer = 0f;
            s.mixOutput = new Serum(new Dose(1, 1, 0), SerumStage.Ready);
            Assert.AreEqual("takeSerum", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
            Assert.IsTrue(MixingLogic.TakeOutput(s, cfg).IsOk);
            Assert.AreEqual("insert", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
            PultTankLogic.SelectSlot(s, 0);
            Assert.IsTrue(PultTankLogic.TryInsertSelected(s));
            Assert.AreEqual("gas", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
            s.pultTank = null;
            Assert.AreEqual("advance", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok, true)));
            s.beltBroken = true;
            Assert.AreEqual("belt", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok, true)));
            s.beltBroken = false;
            for (int i = 0; i < 3; i++) s.substances[i] = 0;
            Assert.AreEqual("order", NextStepLogic.Next(s, cfg, Animal(AnimalState.Ok)));
        }

        [Test]
        public void RecipeCardSetsLastMixWithoutUsingStock()
        {
            var s = Started();
            for (int i = 0; i < 3; i++) s.substances[i] = 10;
            Assert.IsFalse(MixingLogic.CanRecall(s), "noch nie gemischt");
            Assert.AreEqual("ui.errors.noRecipeCard", MixingLogic.TryRecall(s, cfg).key);
            s.mix = new Dose(2, 1, 1);
            Assert.IsTrue(MixingLogic.TryStartMix(s, cfg).IsOk);
            Assert.AreEqual(new Dose(2, 1, 1), s.lastMix);
            Assert.IsFalse(MixingLogic.CanRecall(s), "Kessel mischt noch");
            s.mixTimer = 0f;
            Assert.IsTrue(MixingLogic.CanRecall(s));
            int a = s.substances[0];
            Assert.IsTrue(MixingLogic.TryRecall(s, cfg).IsOk);
            Assert.AreEqual(new Dose(2, 1, 1), s.mix, "Hebel stehen auf der Lochkarte");
            Assert.AreEqual(a, s.substances[0], "Einlesen verbraucht nichts");
            Assert.IsFalse(MixingLogic.CanRecall(s), "schon eingestellt");
            s.mix = Dose.Zero;
            s.substances[0] = 1;
            Assert.IsFalse(MixingLogic.CanRecall(s), "zu wenig A");
            Assert.AreEqual("ui.errors.notEnough", MixingLogic.TryRecall(s, cfg).key);
        }
    }
}
