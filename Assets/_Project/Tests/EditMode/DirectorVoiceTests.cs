using NUnit.Framework;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Stimme des Direktors (D234, D245): Jeder Satz lässt sich einer eigenen Aufnahme zuordnen.</summary>
    public class DirectorVoiceTests
    {
        TextDatabase texts;
        DirectorVoice voice;

        [OneTimeSetUp]
        public void Setup()
        {
            texts = TestData.Texts();
            voice = new DirectorVoice(texts);
        }

        [Test]
        public void KeyIsReadableFileName()
        {
            Assert.AreEqual("director-shouts-0-1", DirectorVoice.KeyOf("director.shouts[0][1]"));
            Assert.AreEqual("ui-tutorial-steps-2-say", DirectorVoice.KeyOf("ui.tutorial.steps[2].say"));
        }

        [Test]
        public void EveryLineHasAFileNameForOwnRecordings()
        {
            foreach (var root in new[] { "director", "ui.intro.lines", "ui.directorPunch.lines", "ui.wardrobe.parts", "ui.tutorial.steps", "inspector" })
                foreach (var (path, text) in texts.AllUnder(root))
                {
                    if (path.StartsWith("director.tutorial") || path == "director.speechless") continue;
                    // Die Antworten im Verhör gibt der Spieler
                    if (path.StartsWith("inspector.questions.") && !path.EndsWith(".ask")) continue;
                    if (root == "ui.wardrobe.parts" && !path.Contains("comments")) continue;
                    if (root == "ui.tutorial.steps" && !path.EndsWith(".say") || text.Length == 0) continue;
                    Assert.IsNotNull(voice.Find(TextDatabase.Fill(text, ("plan", "260 t Milch"))), "kein Dateiname: " + path);
                }
            foreach (var path in new[] { "siberia.director", "siberia.directorRage", "siberia.mine.director" })
                Assert.IsNotNull(voice.Find(texts.Get(path)), path);
        }

        [Test]
        public void PlanTextMatchesTemplate()
        {
            string line = texts.Format("director.start[1][0]", ("plan", "260 t Milch, 40 Eier"));
            Assert.AreEqual("director-start-1-0", voice.Find(line));
        }

        [Test]
        public void UnknownLineHasNone()
        {
            Assert.IsNull(voice.Find("Diesen Satz sagt er nie."));
            Assert.IsNull(voice.Clip(""));
        }
    }
}
