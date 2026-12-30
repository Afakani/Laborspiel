using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Aufbauende Veränderungen im Aussehen der Tiere (D235).</summary>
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

        List<string> Spray(AnimalStats a, Dose d, float roll = 0.5f)
        {
            a.dose = new Dose(a.dose.A + d.A, a.dose.B + d.B, a.dose.C + d.C);
            return MutationLogic.Apply(a, d, cfg, () => roll, out _);
        }

        List<string> Stages(AnimalStats a) => a.mutations.Where(id => !Item(id).surprise).ToList();
        MutationConfig Item(string id) => cfg.mutations.items.First(i => i.id == id);

        [Test]
        public void EverySubstanceBuildsUpInStages()
        {
            foreach (var kind in new[] { AnimalKind.Cow, AnimalKind.Hen })
                foreach (var step in new[] { new Dose(1, 0, 0), new Dose(0, 1, 0), new Dose(0, 0, 1) })
                {
                    var a = Animal(kind, Dose.Zero);
                    for (int stage = 1; stage <= cfg.mutations.topStage; stage++)
                    {
                        var before = Stages(a);
                        float size = before.Sum(id => MutationLogic.Size(a, Item(id), cfg.mutations));
                        var fresh = Spray(a, step);
                        var now = Stages(a);
                        // Altes bleibt (oder wird in seiner Gruppe übertroffen), jede Stufe bringt Neues oder lässt Altes wachsen
                        foreach (var id in before) Assert.IsTrue(now.Contains(id) || now.Any(n => Item(n).group == Item(id).group && Item(id).group != ""), id);
                        float grown = before.Where(now.Contains).Sum(id => MutationLogic.Size(a, Item(id), cfg.mutations));
                        Assert.IsTrue(fresh.Any(id => !Item(id).surprise) || grown > size, kind + " " + step.Key + " Stufe " + stage);
                    }
                }
        }

        [Test]
        public void SameMixGivesSameStagesInAnyOrder()
        {
            foreach (var kind in new[] { AnimalKind.Cow, AnimalKind.Hen })
            {
                var once = Animal(kind, Dose.Zero);
                Spray(once, new Dose(3, 2, 2), 0.1f);
                var steps = Animal(kind, Dose.Zero);
                Spray(steps, new Dose(0, 0, 2), 0.9f);
                Spray(steps, new Dose(0, 2, 0), 0.9f);
                Spray(steps, new Dose(3, 0, 0), 0.9f);
                CollectionAssert.AreEquivalent(Stages(once), Stages(steps));
                CollectionAssert.Contains(once.mutations, "bald");
                CollectionAssert.Contains(once.mutations, "rainbow");
            }
        }

        [Test]
        public void RespectsSurprisesGroupsAndAnimal()
        {
            var rng = new System.Random(7);
            for (int n = 0; n < 200; n++)
            {
                var a = Animal(n % 2 == 0 ? AnimalKind.Cow : AnimalKind.Hen, Dose.Zero);
                for (int spray = 0; spray < 4; spray++)
                {
                    var d = new Dose(rng.Next(3), rng.Next(3), rng.Next(3));
                    a.dose = new Dose(a.dose.A + d.A, a.dose.B + d.B, a.dose.C + d.C);
                    MutationLogic.Apply(a, d, cfg, () => (float)rng.NextDouble(), out _);
                    Assert.AreEqual(a.mutations.Count, a.mutations.Distinct().Count());
                    var used = a.mutations.Select(Item).ToList();
                    Assert.AreEqual(cfg.mutations.maxSurprises, used.Count(u => u.surprise && !MutationLogic.IsAct(u)));
                    Assert.AreEqual(1, used.Count(MutationLogic.IsAct));
                    foreach (var g in used.Where(u => u.group.Length > 0).GroupBy(u => u.group)) Assert.AreEqual(1, g.Count(), g.Key);
                    foreach (var u in used) Assert.IsTrue(MutationLogic.Fits(a, u), u.id);
                }
                Assert.Less(a.spotColor, cfg.mutations.spotColors.Length);
            }
        }

        [Test]
        public void OnlyStrongestSubstanceShowsAllStages()
        {
            var a = Animal(AnimalKind.Hen, Dose.Zero);
            Spray(a, new Dose(0, 4, 4));
            CollectionAssert.IsSubsetOf(new[] { "udder", "cowLegs", "buttHead", "cowHead", "noBeak" }, a.mutations);
            CollectionAssert.DoesNotContain(a.mutations, "spikes");
            CollectionAssert.DoesNotContain(a.mutations, "grin");
        }

        [Test]
        public void OldPartsAreReportedAsGrown()
        {
            var a = Animal(AnimalKind.Cow, new Dose(0, 0, 3));
            MutationLogic.Apply(a, a.dose, cfg, () => 0.5f, out var none);
            Assert.AreEqual(0, none.Count);
            a.dose = new Dose(0, 0, 4);
            var fresh = MutationLogic.Apply(a, new Dose(0, 0, 1), cfg, () => 0.5f, out var grown);
            Assert.AreEqual(0, fresh.Count);
            CollectionAssert.AreEquivalent(new[] { "grin", "spikes" }, grown);
        }

        [Test]
        public void CreepyModeUsesItsOwnListAndSwitchesAtOnce()
        {
            foreach (var kind in new[] { AnimalKind.Cow, AnimalKind.Hen })
            {
                var a = Animal(kind, Dose.Zero);
                a.creepy = true;
                Spray(a, new Dose(4, 4, 4));
                // Wie früher: alle Stoffe zeigen alle Stufen, keine Nummern und keine Kulleraugen
                CollectionAssert.IsSubsetOf(new[] { "bellyMouth", "manyEyes", "spiderLegsDark", "tentacles", "brain", "spikes" }, a.mutations);
                CollectionAssert.DoesNotContain(a.mutations, "googly");
                Assert.IsNull(MutationLogic.ActOf(a, cfg.mutations));
                Assert.Greater(MutationLogic.Size(a, MutationLogic.Find(a, cfg.mutations, "brain"), cfg.mutations), 1f);

                MutationLogic.SetCreepy(a, false, cfg, () => 0.5f);
                CollectionAssert.Contains(a.mutations, "googly");
                CollectionAssert.DoesNotContain(a.mutations, "bellyMouth");
                Assert.IsNotNull(MutationLogic.ActOf(a, cfg.mutations));

                var plain = Animal(kind, Dose.Zero);
                MutationLogic.SetCreepy(plain, true, cfg, () => 0.5f);
                Assert.AreEqual(0, plain.mutations.Count);
            }
        }

        [Test]
        public void ActsStartMakeSoundAndEndInNormalPose()
        {
            var m = cfg.mutations;
            foreach (var id in m.items.Where(MutationLogic.IsAct).Select(i => i.id))
                foreach (bool hen in new[] { true, false })
                {
                    var act = new AnimalAct();
                    act.Reset();
                    float moved = 0f;
                    int sounds = 0;
                    void Run(float sec, bool allowed)
                    {
                        for (float t = 0f; t < sec; t += 0.02f)
                        {
                            act.Tick(id, allowed, hen, new Vector3(-0.6f, 0.7f, 0f), 1.5f, 0.02f, m);
                            moved = Mathf.Max(moved, act.Offset.magnitude + Quaternion.Angle(Quaternion.identity, act.Rot) / 90f);
                            Assert.Less(act.Offset.magnitude, 4f, id);
                            Assert.Greater(act.Scale.y, 0.3f, id);
                            if (act.TakeCue() != null) sounds++;
                        }
                    }
                    Run(m.actFirstSec + m.actOnSec * 0.6f, true);
                    Assert.Greater(moved, 0.2f, id);
                    Assert.Greater(sounds, 0, id);
                    // Unterbrechen (Tier läuft aufs Band) bringt es sofort zurück in die normale Haltung
                    Run(m.actBlendSec * 2f, false);
                    Assert.AreEqual(0f, act.K, id);
                    Assert.AreEqual(Vector3.zero, act.Offset, id);
                    Assert.AreEqual(Quaternion.identity, act.Rot, id);
                }
        }

        [Test]
        public void LooksStayCosmeticAndResetWithNewAnimal()
        {
            var a = Animal(AnimalKind.Cow, new Dose(2, 2, 1));
            float rate = a.Rate(false, cfg), stab = a.BaseStability(cfg);
            MutationLogic.Apply(a, a.dose, cfg, () => 0.3f, out _);
            Assert.AreEqual(rate, a.Rate(false, cfg));
            Assert.AreEqual(stab, a.BaseStability(cfg));
            a.Reset(cfg.animal.eggInterval);
            Assert.AreEqual(0, a.mutations.Count);
        }

        [Test]
        public void PrefabsKnowEveryLook()
        {
            var onlyColor = new HashSet<string> { "noSpots", "spots", "colorSpots", "bald", "rainbow", "bigHead", "tinyHead", "long", "wrongVoice", "breakdance", "bounce" };
            foreach (var (path, animal) in new[] { ("Assets/_Project/Prefabs/Animals/Cow.prefab", "cow"), ("Assets/_Project/Prefabs/Animals/Hen.prefab", "hen") })
            {
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<AnimalMutations>());
                var looks = so.FindProperty("looks");
                var ids = Enumerable.Range(0, looks.arraySize).Select(i => looks.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue).ToList();
                foreach (var i in cfg.mutations.items.Concat(cfg.mutations.creepyItems).Where(i => !onlyColor.Contains(i.id) && (i.animal == animal || i.animal == "both")))
                    Assert.Contains(i.id, ids, path);
            }
        }
    }
}
