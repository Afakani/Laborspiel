using System;
using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Sonderwünsche, Nickerchen und Serum im Kaviar des Direktors (D242).</summary>
    public class DirectorActsTests
    {
        GameConfig cfg;
        TextDatabase texts;

        [OneTimeSetUp]
        public void Setup()
        {
            cfg = TestData.Config();
            texts = TestData.Texts();
        }

        GameState State(int plan = 0)
        {
            var s = GameState.Create(cfg);
            s.planIdx = plan;
            s.anger = 50f;
            return s;
        }

        [Test]
        public void EveryWishIsReachableInBothModesAndHasTexts()
        {
            foreach (var w in cfg.directorActs.wishes)
            {
                Assert.IsTrue(texts.Has("director.wish." + w.id), w.id);
                Assert.IsTrue(texts.Has("mutations." + w.id), w.id);
                foreach (bool creepy in new[] { false, true })
                {
                    var wish = new DirectorWish { id = w.id, kind = WishLogic.KindOf(w) };
                    var recipe = WishLogic.Recipe(wish, cfg, creepy);
                    Assert.Greater(recipe.Total, 0, w.id + " ohne Rezept, creepy " + creepy);
                    // Das angezeigte Rezept muss die Veränderung wirklich geben
                    var a = new AnimalStats { kind = wish.kind, creepy = creepy, dose = recipe };
                    MutationLogic.Apply(a, recipe, cfg, () => 0.5f, out _);
                    Assert.IsTrue(WishLogic.Fulfils(a, w.id, wish.kind), w.id + " mit " + recipe.Key + ", creepy " + creepy);
                }
            }
        }

        [Test]
        public void WishRewardsWhenAnimalIsThere()
        {
            var s = State();
            Assert.IsTrue(WishLogic.Start(s, cfg, null, 0f));
            float money = s.Money;
            var a = new AnimalStats { kind = s.wish.kind };
            Assert.AreEqual(WishEvent.None, WishLogic.Tick(s, cfg, a, 1f));
            a.mutations.Add(s.wish.id);
            Assert.AreEqual(WishEvent.Done, WishLogic.Tick(s, cfg, a, 1f));
            Assert.AreEqual(money + 200f, s.Money);
            Assert.AreEqual(30f, s.anger);
            Assert.IsNull(s.wish);
        }

        [Test]
        public void MissedWishHasNoPenalty()
        {
            var s = State();
            WishLogic.Start(s, cfg, null, 0.99f);
            float money = s.Money;
            Assert.AreEqual(WishEvent.Missed, WishLogic.Tick(s, cfg, null, cfg.directorActs.wishSec + 1f));
            Assert.AreEqual(money, s.Money);
            Assert.AreEqual(50f, s.anger);
        }

        [Test]
        public void WishesRespectPlanAndSkipWhatIsAlreadyThere()
        {
            for (float r = 0f; r < 1f; r += 0.05f)
            {
                var s = State();
                WishLogic.Start(s, cfg, null, r);
                Assert.AreEqual(1, Array.Find(cfg.directorActs.wishes, w => w.id == s.wish.id).fromPlan);
                var there = new AnimalStats { kind = AnimalKind.Cow };
                there.mutations.Add("bigHead");
                s.wish = null;
                WishLogic.Start(s, cfg, there, r);
                Assert.AreNotEqual("bigHead", s.wish.id);
            }
        }

        [Test]
        public void SpicedCaviarKeepsSerum()
        {
            var s = State(1);
            Assert.IsFalse(WishLogic.SpiceCaviar(s, cfg, 0.5f, out _).IsOk, "ohne Serum geht es nicht");
            s.serums.Add(new Serum(new Dose(1, 0, 0), SerumStage.Ready));
            s.caviar = 2;
            Assert.IsTrue(WishLogic.SpiceCaviar(s, cfg, 0.5f, out bool caught).IsOk);
            Assert.IsFalse(caught);
            Assert.AreEqual(50f - cfg.sideRooms.desk.angerReduce, s.anger);
            s.anger = 50f;
            WishLogic.SpiceCaviar(s, cfg, 0.1f, out caught);
            Assert.IsTrue(caught);
            Assert.AreEqual(65f, s.anger);
            Assert.AreEqual(0, s.caviar);
            Assert.AreEqual(1, s.serums.Count);
        }

        [Test]
        public void IdleGoesUnnoticedWhileHeNaps()
        {
            var s = State();
            float idle = 100f;
            s.directorAsleep = true;
            DayLogic.TickIdle(ref idle, false, s, cfg, 5f);
            Assert.AreEqual(50f, s.anger);
            s.directorAsleep = false;
            DayLogic.TickIdle(ref idle, false, s, cfg, 5f);
            Assert.Greater(s.anger, 50f);
        }
    }
}
