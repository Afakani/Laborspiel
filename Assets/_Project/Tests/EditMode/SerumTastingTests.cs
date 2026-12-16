using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    public class SerumTastingTests
    {
        static Serum Make(int a, int b, int c) => new Serum(new Dose(a, b, c), SerumStage.Raw);

        [Test]
        public void StabilizerNeutralizesEqualAAndB()
        {
            var fx = SerumTastingLogic.Evaluate(Make(1, 1, 1));
            Assert.IsTrue(fx.neutralized);
            Assert.IsTrue(fx.soberCure);
            Assert.AreEqual(0, fx.effA);
            Assert.AreEqual(0, fx.effB);
            Assert.AreEqual(0, fx.pukeBursts);
            Assert.AreEqual(0f, fx.heightOffset);
        }

        [Test]
        public void StabilizerReducesButDoesNotCancelHigherDoses()
        {
            var fx = SerumTastingLogic.Evaluate(Make(2, 2, 1));
            Assert.IsFalse(fx.neutralized);
            Assert.AreEqual(1, fx.effA);
            Assert.AreEqual(1, fx.effB);
            Assert.Greater(fx.heightOffset, 0f);
            Assert.AreEqual(1, fx.pukeBursts);
        }

        [Test]
        public void PureGrowthMakesTallerAndSlowerWithoutPuking()
        {
            var g1 = SerumTastingLogic.Evaluate(Make(1, 0, 0));
            var g4 = SerumTastingLogic.Evaluate(Make(4, 0, 0));
            Assert.AreEqual(0, g1.pukeBursts);
            Assert.AreEqual(0, g4.pukeBursts);
            Assert.Greater(g4.heightOffset, g1.heightOffset);
            Assert.Less(g4.speedMult, g1.speedMult);
        }

        [Test]
        public void LactationScalesPukingAndRainbowUpToFour()
        {
            var l1 = SerumTastingLogic.Evaluate(Make(0, 1, 0));
            var l2 = SerumTastingLogic.Evaluate(Make(0, 2, 0));
            var l4 = SerumTastingLogic.Evaluate(Make(0, 4, 0));
            Assert.AreEqual(1, l1.pukeBursts);
            Assert.Greater(l2.pukeBursts, l1.pukeBursts);
            Assert.Greater(l4.pukeBursts, l2.pukeBursts);
            Assert.IsTrue(l4.rainbowPuke);
            Assert.Greater(l4.rainbowIntensity, 0.4f);
            Assert.IsTrue(l4.cowHallucination);
        }

        [Test]
        public void MaxFourByFourTriggersFullChaosCombo()
        {
            var fx = SerumTastingLogic.Evaluate(Make(4, 4, 0));
            Assert.AreEqual(4, fx.effA);
            Assert.AreEqual(4, fx.effB);
            Assert.IsTrue(fx.rainbowPuke);
            Assert.IsTrue(fx.cowHallucination);
            Assert.IsTrue(fx.directorScold);
            Assert.Greater(fx.heightOffset, 1.3f);
            Assert.Less(fx.speedMult, 0.55f);
            StringAssert.Contains("4×4", fx.title);
        }

        [Test]
        public void UltimateSerumTriggersGoldenRush()
        {
            var fx = SerumTastingLogic.Evaluate(new Serum(Dose.Zero, SerumStage.Raw) { ultimateId = UltimateIds.Omega });
            Assert.IsTrue(fx.ultimate);
            Assert.IsTrue(fx.goldenGlow);
            Assert.Greater(fx.speedMult, 1.2f);
        }
    }
}
