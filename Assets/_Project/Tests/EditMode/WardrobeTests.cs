using NUnit.Framework;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Uniform des Direktors gestalten (D230): Auswahl, Speichern, vollständige Texte.</summary>
    public class WardrobeTests
    {
        GameConfig cfg;

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        [Test]
        public void EveryPartHasFourReadableColorsWithTexts()
        {
            var texts = TestData.Texts();
            var parts = cfg.sideRooms.wardrobe.parts;
            Assert.AreEqual(4, parts.Length);
            foreach (var p in parts)
            {
                Assert.AreEqual(4, p.colors.Length, p.id);
                foreach (var c in p.colors) Assert.IsTrue(ColorUtility.TryParseHtmlString(c, out _), c);
                Assert.IsTrue(texts.Has($"ui.wardrobe.parts.{p.id}.name"), p.id);
                Assert.AreEqual(4, texts.Count($"ui.wardrobe.parts.{p.id}.colors"), p.id);
                Assert.AreEqual(4, texts.Count($"ui.wardrobe.parts.{p.id}.comments"), p.id);
            }
        }

        [Test]
        public void StartsInUniformAndKeepsTheChoice()
        {
            var s = GameState.Create(cfg);
            var parts = cfg.sideRooms.wardrobe.parts;
            foreach (var p in parts) Assert.AreEqual(0, RoomLogic.OutfitColor(s, p));
            Assert.IsTrue(RoomLogic.SetOutfit(s, parts[1], 3));
            Assert.IsFalse(RoomLogic.SetOutfit(s, parts[1], 4));
            Assert.IsFalse(RoomLogic.SetOutfit(s, parts[1], -1));
            DayLogic.StartDay(s, cfg, () => 0.5f);
            Assert.AreEqual(3, RoomLogic.OutfitColor(s, parts[1]), "bleibt über die Schicht hinaus");
            Assert.AreEqual(0, RoomLogic.OutfitColor(s, parts[0]));
        }

        [Test]
        public void ChoiceIsSaved()
        {
            var s = GameState.Create(cfg);
            var part = cfg.sideRooms.wardrobe.parts[2];
            RoomLogic.SetOutfit(s, part, 2);
            var loaded = SaveGame.FromJson(SaveGame.ToJson(s)).state;
            Assert.AreEqual(2, RoomLogic.OutfitColor(loaded, part));
            loaded.outfit[part.id] = 99;
            Assert.AreEqual(0, RoomLogic.OutfitColor(loaded, part), "unbekannte Farbe = Dienstuniform");
        }
    }
}
