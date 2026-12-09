using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Tests für den Kreativ-Modus (D174): unendlich Geld und Mixstoffe.</summary>
    public class CreativeModeTests
    {
        GameConfig cfg;
        GameState s;

        [SetUp]
        public void SetUp()
        {
            cfg = TestData.Config();
            s = new GameState { creativeMode = true };
        }

        [Test]
        public void TrySpendAlwaysSucceedsWithoutReducingMoney()
        {
            s.AddMoney(100f);
            Assert.IsTrue(s.TrySpend(5000f));
            Assert.AreEqual(100f, s.Money);
        }

        [Test]
        public void MixingAllowsFullSliderAndDoesNotConsumeSubstances()
        {
            s.substances[0] = 0;
            s.substances[1] = 0;
            s.substances[2] = 0;

            Assert.AreEqual(cfg.mixing.sliderMax, MixingLogic.MaxDose(s, cfg, 0));
            Assert.IsTrue(MixingLogic.TryAddDose(s, cfg, 0).IsOk);
            Assert.IsTrue(MixingLogic.TryAddDose(s, cfg, 1).IsOk);
            Assert.IsTrue(MixingLogic.TryStartMix(s, cfg).IsOk);
            Assert.AreEqual(0, s.substances[0]);
            Assert.AreEqual(0, s.substances[1]);
        }
    }
}
