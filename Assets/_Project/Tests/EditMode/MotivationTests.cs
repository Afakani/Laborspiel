using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Mutationsalbum, feste Upgrades, Programmvorschau und Ehrentafel (D248–D251).</summary>
    public class MotivationTests
    {
        GameConfig cfg;
        TextDatabase texts;

        [SetUp]
        public void SetUp()
        {
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            texts = new TextDatabase(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Json/Texte_de.json").text, cfg.anger.tiers);
        }

        [Test]
        public void AlbumPaysOncePerMutation()
        {
            var s = GameState.Create(cfg);
            float money = s.Money;
            var ids = new List<string> { "googly", "bigHead" };
            Assert.AreEqual(2, AlbumLogic.Add(s, cfg, ids, out float bonus).Count);
            Assert.AreEqual(2f * cfg.album.foundBonus, bonus, 0.001f);
            Assert.AreEqual(money + bonus, s.Money, 0.001f);
            Assert.AreEqual(0, AlbumLogic.Add(s, cfg, ids, out bonus).Count);
            Assert.AreEqual(0f, bonus);
            Assert.AreEqual(2, AlbumLogic.Found(s, cfg, false));
            Assert.IsTrue(s.logbookNew.Contains(AlbumLogic.Key("bigHead")));
        }

        [Test]
        public void EveryMutationHasPictureTextAndHint()
        {
            foreach (bool creepy in new[] { false, true })
                foreach (var c in AlbumLogic.Items(cfg, creepy))
                {
                    Assert.IsTrue(texts.Has("ui.album.lines." + c.id), c.id);
                    Assert.IsTrue(texts.Has("mutations." + c.id), c.id);
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/UI/Album/{c.id}.png"), c.id);
                    Assert.IsNotEmpty(AlbumLogic.Hint(c, cfg, texts));
                }
        }

        [Test]
        public void UpgradeIsBoughtOnce()
        {
            var s = GameState.Create(cfg);
            var pump = BuildLogic.Type(cfg, BuildLogic.Pump);
            s.SetMoney(pump.price - 1f);
            Assert.IsFalse(BuildLogic.Buy(s, pump).IsOk, "zu wenig Geld");
            s.SetMoney(pump.price * 3f);
            Assert.IsFalse(BuildLogic.Buy(s, BuildLogic.Type(cfg, BuildLogic.Doc)).IsOk, "noch gesperrt");
            Assert.IsTrue(BuildLogic.Buy(s, pump).IsOk);
            Assert.IsFalse(BuildLogic.Buy(s, pump).IsOk, "steht schon");
            Assert.AreEqual(pump.price * 2f, s.Money, 0.001f);
            Assert.AreEqual(pump.milkPerSec, BuildLogic.PumpRate(s, cfg, true), 0.001f);
        }

        [Test]
        public void PreviewNamesNewGoodsAndSavingGoal()
        {
            var s = GameState.Create(cfg);
            s.planIdx = 1;
            s.lastDayResult = 1;
            s.SetMoney(100f);
            var lines = PreviewLogic.Lines(s, cfg, texts, false);
            CollectionAssert.Contains(lines, texts.Get("ui.preview.newEggs"));
            Assert.IsTrue(lines.Exists(l => l.Contains(BuildLogic.Type(cfg, BuildLogic.Pump).displayName)));
            s.lastDayResult = -1;
            CollectionAssert.DoesNotContain(PreviewLogic.Lines(s, cfg, texts, false), texts.Get("ui.preview.newEggs"));
            s.planIdx = cfg.day.plans;
            Assert.IsEmpty(PreviewLogic.Lines(s, cfg, texts, false));
        }

        [Test]
        public void FameKeepsTheWeirdestAndSurvivesSaving()
        {
            var s = GameState.Create(cfg);
            var names = texts.GetList("ui.fame.cowNames");
            int Enter(int n)
            {
                var a = new AnimalStats { kind = AnimalKind.Cow, dose = new Dose(n, 0, 0) };
                for (int i = 0; i < n; i++) a.mutations.Add(cfg.mutations.items[i].id);
                return FameLogic.Add(s, cfg, a, l => l[0], names);
            }
            Assert.AreEqual(0, Enter(1), "zu normal");
            Assert.AreEqual(1, Enter(3));
            Assert.AreEqual(1, Enter(5));
            Assert.AreEqual(3, Enter(2));
            Assert.AreEqual(2, Enter(4));
            Assert.AreEqual(0, Enter(2), "Tafel voll");
            Assert.AreEqual(cfg.fame.slots, s.fame.Count);
            s.foundMutations.Add("googly");
            var l = SaveGame.FromJson(SaveGame.ToJson(s)).state;
            Assert.AreEqual(s.fame[0].name, l.fame[0].name);
            Assert.AreEqual(5, l.fame[0].mutations.Count);
            Assert.AreEqual(5, l.fame[0].dose.A);
            Assert.IsTrue(l.foundMutations.Contains("googly"));
        }
    }
}
