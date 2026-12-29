using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Zufällige Veränderungen im Aussehen der Tiere (D232).</summary>
    public class MutationTests
    {
        GameConfig cfg;

        [OneTimeSetUp]
        public void Setup() => cfg = TestData.Config();

        AnimalStats Animal(AnimalKind kind, Dose d)
        {
            var a = new AnimalStats();
            a.Reset(cfg.animal.eggInterval);
            a.kind = kind;
            a.dose = d;
            return a;
        }

        [Test]
        public void EverySubstanceChangesBothAnimals()
        {
            foreach (var kind in new[] { AnimalKind.Cow, AnimalKind.Hen })
                foreach (var d in new[] { new Dose(1, 0, 0), new Dose(0, 1, 0), new Dose(0, 0, 1) })
                    Assert.AreEqual(1, MutationLogic.Roll(Animal(kind, d), 1, cfg, () => 0.5f).Count, kind + " " + d.Key);
        }

        [Test]
        public void RespectsLimitsGroupsAndAnimal()
        {
            var rng = new System.Random(7);
            for (int n = 0; n < 200; n++)
            {
                var a = Animal(n % 2 == 0 ? AnimalKind.Cow : AnimalKind.Hen, new Dose(4, 4, 4));
                for (int spray = 0; spray < 4; spray++)
                    Assert.LessOrEqual(MutationLogic.Roll(a, 8, cfg, () => (float)rng.NextDouble()).Count, cfg.mutations.maxPerSpray);
                Assert.LessOrEqual(a.mutations.Count, cfg.mutations.maxTotal);
                Assert.AreEqual(a.mutations.Count, a.mutations.Distinct().Count());
                var used = a.mutations.Select(id => cfg.mutations.items.First(i => i.id == id)).ToList();
                foreach (var g in used.Where(u => u.group.Length > 0).GroupBy(u => u.group)) Assert.AreEqual(1, g.Count(), g.Key);
                foreach (var u in used) Assert.IsTrue(u.animal == "both" || u.animal == (a.kind == AnimalKind.Cow ? "cow" : "hen"));
                Assert.Less(a.spotColor, cfg.mutations.spotColors.Length);
            }
        }

        [Test]
        public void LooksStayCosmeticAndResetWithNewAnimal()
        {
            var a = Animal(AnimalKind.Cow, new Dose(2, 2, 1));
            float rate = a.Rate(false, cfg), stab = a.BaseStability(cfg);
            MutationLogic.Roll(a, 5, cfg, () => 0.3f);
            Assert.AreEqual(rate, a.Rate(false, cfg));
            Assert.AreEqual(stab, a.BaseStability(cfg));
            a.Reset(cfg.animal.eggInterval);
            Assert.AreEqual(0, a.mutations.Count);
        }

        [Test]
        public void PrefabsKnowEveryLook()
        {
            var onlyColor = new HashSet<string> { "noSpots", "spots", "colorSpots", "bald", "rainbow", "bigHead", "tinyHead" };
            foreach (var (path, animal) in new[] { ("Assets/_Project/Prefabs/Animals/Cow.prefab", "cow"), ("Assets/_Project/Prefabs/Animals/Hen.prefab", "hen") })
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<AnimalMutations>());
                var looks = so.FindProperty("looks");
                var ids = Enumerable.Range(0, looks.arraySize).Select(i => looks.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue).ToList();
                foreach (var i in cfg.mutations.items.Where(i => !onlyColor.Contains(i.id) && (i.animal == animal || i.animal == "both")))
                    Assert.Contains(i.id, ids, path);
            }
        }
    }
}
