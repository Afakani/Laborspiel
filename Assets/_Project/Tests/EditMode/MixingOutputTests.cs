using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Das fertige Serum liegt am Auslass, bis man es entnimmt.</summary>
    public class MixingOutputTests
    {
        GameConfig cfg;

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        static GameState Mixed(GameConfig cfg)
        {
            var s = GameState.Create(cfg);
            MixingLogic.SetDose(s, cfg, 0, 1);
            Assert.IsTrue(MixingLogic.TryStartMix(s, cfg).IsOk);
            Assert.NotNull(MixingLogic.Tick(s, cfg, 10f));
            return s;
        }

        [Test]
        public void SerumWaitsAtOutletUntilTaken()
        {
            var s = Mixed(cfg);
            Assert.NotNull(s.mixOutput);
            Assert.AreEqual(0, s.serums.Count);
            Assert.IsTrue(MixingLogic.CanTakeOutput(s, cfg));
            Assert.IsTrue(MixingLogic.TakeOutput(s, cfg).IsOk);
            Assert.IsNull(s.mixOutput);
            Assert.AreEqual(1, s.serums.Count);
        }

        [Test]
        public void MixingIsBlockedWhileSerumWaits()
        {
            var s = Mixed(cfg);
            MixingLogic.SetDose(s, cfg, 1, 1);
            Assert.IsFalse(MixingLogic.CanMix(s, cfg));
            Assert.AreEqual("ui.errors.mixOutputPending", MixingLogic.TryStartMix(s, cfg).key);
            MixingLogic.TakeOutput(s, cfg);
            Assert.IsTrue(MixingLogic.CanMix(s, cfg));
        }

        [Test]
        public void FullRackBlocksTakingOut()
        {
            var s = Mixed(cfg);
            for (int i = 0; i < cfg.mixing.rackSize; i++) s.serums.Add(new Serum(new Dose(1, 0, 0), SerumStage.Ready));
            Assert.IsFalse(MixingLogic.CanTakeOutput(s, cfg));
            Assert.AreEqual("ui.errors.rackFull", MixingLogic.TakeOutput(s, cfg).key);
            Assert.NotNull(s.mixOutput);
        }
    }
}
