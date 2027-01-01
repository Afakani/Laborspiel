using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Auftritte des Kommissars und Mutationen der Menschen (D244).</summary>
    public class InspectorActsTests
    {
        GameConfig cfg;
        TextDatabase texts;

        [OneTimeSetUp]
        public void Setup()
        {
            cfg = TestData.Config();
            texts = TestData.Texts();
        }

        GameState State()
        {
            var s = GameState.Create(cfg);
            InspectionLogic.Start(s, cfg);
            s.inspection.arriveIn = 0f;
            return s;
        }

        [Test]
        public void EveryQuestionHasTextsAndAReachableCondition()
        {
            foreach (var q in cfg.inspectorActs.questions)
            {
                Assert.IsTrue(texts.Has("inspector.questions." + q.id + ".ask"), q.id);
                foreach (var a in InspectorActLogic.Answers) Assert.IsTrue(texts.Has("inspector.questions." + q.id + "." + a), q.id + a);
                bool known = q.when is "" or "contaminated" or "animal" || Array.Exists(cfg.mutations.items, m => m.id == q.when);
                Assert.IsTrue(known, q.id + ": " + q.when);
            }
        }

        [Test]
        public void SaluteContestAlternatesAndTheDirectorWinsByOne()
        {
            float end = cfg.inspectorActs.quarrelSec - 0.01f;
            Assert.AreEqual(1, SaluteShow.Count(SaluteShow.Beats(0f, false)));
            Assert.AreEqual(0, SaluteShow.Count(SaluteShow.Beats(0f, true)));
            int a = SaluteShow.Count(SaluteShow.Beats(end, false)), b = SaluteShow.Count(SaluteShow.Beats(end, true));
            Assert.AreEqual(b + 1, a);
            Assert.Greater(b, 5);
            Assert.AreEqual(1f, SaluteShow.Hand(2.3f), 0.01f);
            Assert.AreEqual(0f, SaluteShow.Hand(2.8f), 0.01f);
            Assert.Greater(SaluteShow.Knee(2.76f), 0.95f);
            Assert.AreEqual(2, SaluteShow.Stamps(2.89f));
            Assert.AreEqual(3, SaluteShow.Stamps(2.91f));
            Assert.Greater(SaluteShow.CapHop(7.75f), SaluteShow.CapHop(1.75f));
        }

        [Test]
        public void QuestionsFitTheSituation()
        {
            var s = State();
            var seen = new HashSet<string>();
            for (float r = 0f; r < 1f; r += 0.01f) seen.Add(InspectorActLogic.PickQuestion(s, cfg, null, r));
            CollectionAssert.AreEquivalent(new[] { "sweat", "yesterday", "press" }, seen);
            var a = new AnimalStats();
            a.mutations.Add("twoHeads");
            seen.Clear();
            for (float r = 0f; r < 1f; r += 0.01f) seen.Add(InspectorActLogic.PickQuestion(s, cfg, a, r));
            Assert.IsTrue(seen.Contains("twoHeads") && seen.Contains("stare") && seen.Contains("sweat"));
            Assert.IsFalse(seen.Contains("smell") || seen.Contains(null));
        }

        [Test]
        public void AnswersChangeSuspicionButNeverCauseTheScandalAlone()
        {
            var ins = State().inspection;
            ins.suspicion = 50f;
            Assert.AreEqual(cfg.inspectorActs.askGood, InspectorActLogic.Answer(ins, cfg, 0), 0.01f);
            Assert.AreEqual(0f, InspectorActLogic.Answer(ins, cfg, -1), 0.01f);
            Assert.AreEqual(cfg.inspectorActs.askHonest, InspectorActLogic.Answer(ins, cfg, 2), 0.01f);
            ins.suspicion = cfg.inspection.suspMax - 5f;
            InspectorActLogic.Answer(ins, cfg, 2);
            Assert.Less(ins.suspicion, cfg.inspection.suspMax);
            ins.suspicion = 5f;
            InspectorActLogic.Answer(ins, cfg, 0);
            Assert.AreEqual(0f, ins.suspicion);
        }

        [Test]
        public void ShuffleKeepsAllThree()
        {
            var rnd = new System.Random(4);
            for (int i = 0; i < 50; i++) CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, InspectorActLogic.Shuffle(() => (float)rnd.NextDouble()));
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, InspectorActLogic.Shuffle(() => 1f));
        }

        [Test]
        public void HeStandsStillAndChecksNothingDuringAScene()
        {
            var s = State();
            s.contaminated = true;
            s.inspection.x = cfg.layout.chamber.x;
            InspectorActLogic.Begin(s.inspection, InspectorAct.Quarrel, 8f);
            var ev = new List<InspectionEvent>();
            for (int i = 0; i < 79; i++) InspectionLogic.Step(s, cfg, 0.1f, default, cfg.layout.chamber.x, -7.5f, ev, out _);
            Assert.AreEqual(0f, s.inspection.suspicion);
            Assert.AreEqual(cfg.layout.chamber.x, s.inspection.x, 0.001f);
            for (int i = 0; i < 5; i++) InspectionLogic.Step(s, cfg, 0.1f, default, cfg.layout.chamber.x, -7.5f, ev, out _);
            Assert.Greater(s.inspection.suspicion, 0f);
        }

        [Test]
        public void NotesListEachFindingOnceAndHaveTexts()
        {
            var s = State();
            s.contaminated = s.beltBroken = s.directorAsleep = true;
            var a = new AnimalStats();
            a.mutations.Add("wrongVoice");
            Assert.IsTrue(InspectorActLogic.Note(s.inspection, s, cfg, a, false));
            Assert.IsFalse(InspectorActLogic.Note(s.inspection, s, cfg, a, false));
            s.chamberCovered = true;
            Assert.IsTrue(InspectorActLogic.Note(s.inspection, s, cfg, a, false));
            foreach (var n in s.inspection.notes) Assert.IsTrue(texts.Has("inspector.notes." + n), n);
            Assert.IsTrue(texts.Has("inspector.notes.rack"));
            Assert.GreaterOrEqual(texts.GetList("inspector.notes.general").Count, cfg.inspectorActs.readNotes);
        }

        [Test]
        public void EveryHumanGetsAMutationForEverySubstanceInBothModes()
        {
            var c = cfg.humanMutations;
            foreach (var who in new[] { "director", "inspector" })
                foreach (bool creepy in new[] { false, true })
                    foreach (var d in new[] { new Dose(3, 1, 0), new Dose(0, 2, 1), new Dose(0, 0, 4) })
                        for (float r = 0f; r <= 1f; r += 0.1f)
                        {
                            string id = InspectorActLogic.PickMutation(c, d, who, creepy, r);
                            Assert.IsNotNull(id, who + creepy + d.Key);
                            if (!creepy) Assert.IsFalse(id == "extraArms" || id == "extraEyes", id);
                            if (who == "director") Assert.IsTrue(texts.Has("director.spiced." + id), id);
                            if (who == "inspector") Assert.IsTrue(texts.Has("inspector.mutated." + id), id);
                        }
        }

        [Test]
        public void DirectorHasManyEffectsAndAlwaysASideEffect()
        {
            var c = cfg.humanMutations;
            foreach (var d in new[] { new Dose(1, 0, 0), new Dose(0, 1, 0), new Dose(0, 0, 1) })
            {
                var seen = new HashSet<string>();
                for (float r = 0f; r < 1f; r += 0.01f) seen.Add(InspectorActLogic.PickMutation(c, d, "director", false, r));
                Assert.GreaterOrEqual(seen.Count, 4, d.Key);
            }
            for (float r = 0f; r <= 1f; r += 0.1f) CollectionAssert.Contains(HumanSide.All, HumanSide.Pick(c, r));
            foreach (var id in c.sideEffects) Assert.Less(HumanSide.Length(id), c.sideEverySec, id);
        }
    }
}
