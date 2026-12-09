using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Tests für 6-Slot-Serum-Inventar und Pult-Steckplatz (D172).</summary>
    public class PultTankTests
    {
        GameConfig cfg;
        GameState s;

        [SetUp]
        public void SetUp()
        {
            cfg = TestData.Config();
            s = new GameState();
        }

        [Test]
        public void InsertAndRemovePultTankRoundtrip()
        {
            var a = new Serum(new Dose(1, 0, 0), SerumStage.Raw);
            var b = new Serum(new Dose(0, 2, 1), SerumStage.Raw);
            s.serums.Add(a);
            s.serums.Add(b);
            PultTankLogic.SelectSlot(s, 1);

            Assert.IsTrue(PultTankLogic.CanInsert(s));
            Assert.IsTrue(PultTankLogic.TryInsertSelected(s));
            Assert.AreSame(b, s.pultTank);
            Assert.AreEqual(1, s.serums.Count);
            Assert.IsFalse(PultTankLogic.CanInsert(s));

            Assert.IsTrue(PultTankLogic.CanRemove(s, cfg));
            Assert.IsTrue(PultTankLogic.TryRemoveToInventory(s, cfg));
            Assert.IsNull(s.pultTank);
            Assert.AreEqual(2, s.serums.Count);
            Assert.AreSame(b, PultTankLogic.SelectedSerum(s));
        }

        [Test]
        public void ScrollWrapsAcrossSixSlots()
        {
            PultTankLogic.SelectSlot(s, 0);
            PultTankLogic.ScrollSlot(s, -1);
            Assert.AreEqual(5, s.selectedSerum);
            PultTankLogic.ScrollSlot(s, 1);
            Assert.AreEqual(0, s.selectedSerum);
        }

        [Test]
        public void CannotInsertWhenSelectedSlotIsEmpty()
        {
            s.serums.Add(new Serum(new Dose(1, 1, 1), SerumStage.Raw));
            PultTankLogic.SelectSlot(s, 3);
            Assert.IsNull(PultTankLogic.SelectedSerum(s));
            Assert.IsFalse(PultTankLogic.CanInsert(s));
            Assert.IsFalse(PultTankLogic.TryInsertSelected(s));
        }
    }
}
