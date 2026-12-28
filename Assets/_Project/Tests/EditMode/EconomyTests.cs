using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Neues Balancing: Bestellen für morgen, Standardlieferung, Laken als Verbrauchsartikel, Klonkosten.</summary>
    public class EconomyTests
    {
        GameConfig cfg;

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        [Test]
        public void OrderIsPaidNowAndDeliveredNextMorning()
        {
            var s = GameState.Create(cfg);
            float money = s.Money;
            var order = new int[OrderLogic.Items];
            order[1] = 2;
            order[6] = 1;
            Assert.IsTrue(OrderLogic.Place(s, cfg, order));
            Assert.AreEqual(money - 2 * cfg.prices.B - cfg.prices.cloth, s.Money, 0.01f, "sofort bezahlt");
            int b = s.substances[1], cloths = s.cloths;
            Assert.IsFalse(OrderLogic.Place(s, cfg, order), "unverändert: nichts zu bezahlen");
            order[1] = 4;
            order[6] = 2;
            Assert.IsTrue(OrderLogic.Place(s, cfg, order), "Liste erhöht");
            Assert.AreEqual(money - 4 * cfg.prices.B - 2 * cfg.prices.cloth, s.Money, 0.01f, "nur der Unterschied kostet");
            var (got, standard) = OrderLogic.Deliver(s, cfg);
            Assert.IsFalse(standard);
            Assert.AreEqual(4, got[1]);
            Assert.AreEqual(b + 4, s.substances[1]);
            Assert.AreEqual(cloths + 2, s.cloths);
            Assert.IsNull(s.pendingOrder);
        }

        [Test]
        public void OrderCanBeReducedAndCancelled()
        {
            var s = GameState.Create(cfg);
            float money = s.Money;
            var order = new int[OrderLogic.Items];
            order[0] = 3;
            Assert.IsTrue(OrderLogic.Place(s, cfg, order));
            order[0] = 1;
            Assert.AreEqual(3, s.pendingOrder[0], "vorgemerkt ist eine Kopie");
            Assert.IsTrue(OrderLogic.Place(s, cfg, order));
            Assert.AreEqual(money - cfg.prices.A, s.Money, 0.01f, "Gestrichenes wird erstattet");
            order[0] = 0;
            Assert.IsTrue(OrderLogic.Place(s, cfg, order));
            Assert.IsNull(s.pendingOrder, "storniert, dann Standardlieferung");
            Assert.AreEqual(money, s.Money, 0.01f);
            order[0] = 1 + (int)(money / cfg.prices.A);
            Assert.IsFalse(OrderLogic.Place(s, cfg, order), "zu teuer");
            Assert.AreEqual(money, s.Money, 0.01f);
            Assert.IsNull(s.pendingOrder);
        }

        [Test]
        public void StandardOrderWhenNothingOrdered()
        {
            var s = GameState.Create(cfg);
            float money = s.Money;
            int a = s.substances[0];
            var (got, standard) = OrderLogic.Deliver(s, cfg);
            Assert.IsTrue(standard);
            CollectionAssert.AreEqual(cfg.day.standardOrder, got);
            Assert.AreEqual(a + cfg.day.standardOrder[0], s.substances[0]);
            Assert.AreEqual(money - OrderLogic.Sum(cfg, cfg.day.standardOrder), s.Money, 0.01f);
        }

        [Test]
        public void StandardOrderShrinksToCash()
        {
            var s = GameState.Create(cfg);
            s.SetMoney(cfg.prices.A);
            var (got, _) = OrderLogic.Deliver(s, cfg);
            Assert.LessOrEqual(OrderLogic.Sum(cfg, got), cfg.prices.A);
            Assert.GreaterOrEqual(s.Money, 0f);
        }

        [Test]
        public void ClothIsUsedUp()
        {
            var s = GameState.Create(cfg);
            s.cloths = 1;
            Assert.AreEqual(ClothLogic.Result.Covered, ClothLogic.Toggle(s));
            Assert.AreEqual(0, s.cloths);
            Assert.IsTrue(s.chamberCovered);
            Assert.AreEqual(ClothLogic.Result.Removed, ClothLogic.Toggle(s));
            Assert.IsFalse(s.chamberCovered);
            Assert.AreEqual(ClothLogic.Result.NoCloth, ClothLogic.Toggle(s), "zerfressen, kein zweites Mal");
            Assert.IsFalse(s.chamberCovered);
        }

        [Test]
        public void GrowthHormoneIsWorthIt()
        {
            // Eine Dosis A mehr als verdoppelt das Fleisch (ohne C) und kostet weniger Stabilität als B
            var none = new Dose(0, 0, 0);
            var oneA = new Dose(1, 0, 0);
            Assert.GreaterOrEqual(Formula.Meat(AnimalKind.Cow, oneA, cfg) / Formula.Meat(AnimalKind.Cow, none, cfg), 2.5f);
            Assert.Greater(Formula.Rate(AnimalKind.Cow, oneA, cfg), Formula.Rate(AnimalKind.Cow, none, cfg) * 1.3f);
            Assert.Less(cfg.formulas.stability.perA, cfg.formulas.stability.perB);
        }

        [Test]
        public void LactationDrivesEggsHarderThanMilk()
        {
            // B wirkt beim Huhn stärker als bei der Kuh (Eier über Laktation, Milch bleibt schwer)
            var oneB = new Dose(0, 1, 0);
            Assert.Greater(Formula.RateFactor(oneB, cfg, AnimalKind.Hen), Formula.RateFactor(oneB, cfg, AnimalKind.Cow));
            Assert.AreEqual(cfg.Animal(AnimalKind.Hen).baseRate * Formula.RateFactor(oneB, cfg, AnimalKind.Hen), Formula.Rate(AnimalKind.Hen, oneB, cfg), 0.0001f);
            Assert.AreEqual(Formula.RateFactor(oneB, cfg), Formula.RateFactor(oneB, cfg, AnimalKind.Cow), 0.0001f, "ohne Tierart gilt die Kuh");
        }

        [Test]
        public void CleanStreakRaisesOnlyThePay()
        {
            var s = GameState.Create(cfg);
            DayLogic.StartDay(s, cfg, () => 0.5f);
            s.quota.target.m = 1000f;
            float normal = DayLogic.Pay(s, cfg, 'm', 10f, 50f, out _);
            float before = 1f;
            foreach (var step in cfg.day.payStreak)
            {
                bool up = false;
                while (s.cleanStreak < step.animals)
                {
                    Assert.IsFalse(up, "Stufe erst bei " + step.animals);
                    up = StreakLogic.Add(s, cfg);
                }
                Assert.IsTrue(up);
                Assert.Greater(step.factor, before, "Stufen steigen");
                before = step.factor;
                float tons = s.quota.prod.m;
                Assert.AreEqual(normal * step.factor, DayLogic.Pay(s, cfg, 'm', 10f, 50f, out _), 0.001f);
                Assert.AreEqual(tons + 10f, s.quota.prod.m, 0.001f, "Tonnen bleiben gleich");
            }
            Assert.AreEqual(s.cleanStreak, SaveGame.FromJson(SaveGame.ToJson(s)).state.cleanStreak, "Serie wird gespeichert");
            Assert.IsTrue(StreakLogic.Break(s, cfg));
            Assert.AreEqual(1f, StreakLogic.Factor(s, cfg));
            Assert.IsFalse(StreakLogic.Break(s, cfg), "ohne Stufe keine Meldung");
        }

        [Test]
        public void BalancingDirections()
        {
            Assert.Greater(cfg.prices.cloneCow, cfg.prices.cloneHen);
            Assert.Greater(OrderLogic.CloneCost(cfg, AnimalKind.Cow), 0f);
            Assert.Greater(cfg.day.overfulfilPayBonus, 0f, "Überschuss zahlt mehr");
            Assert.AreEqual(420f, cfg.day.dayLengthSec, "Schicht 7 Minuten");
            Assert.AreEqual(OrderLogic.Items, cfg.day.standardOrder.Length);
            Assert.Greater(cfg.start.cloths, 0);
        }
    }
}
