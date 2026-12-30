using System.Collections.Generic;
using NUnit.Framework;

namespace PlanErfuellt.Tests
{
    /// <summary>Befehlssuche und Ergänzung der Entwicklerkonsole (D243).</summary>
    public class DevConsoleTests
    {
        ConsoleRegistry r;
        string[] got;

        [SetUp]
        public void Setup()
        {
            got = null;
            r = new ConsoleRegistry();
            string Take(string[] a) { got = a; return "ok"; }
            r.Add("hilfe", "", "", Take);
            r.Add("direktor werfen", "", "", Take);
            r.Add("direktor wunsch", "", "", Take, () => new[] { "bigHead", "bald" });
            r.Add("kommissar weg", "", "", Take);
            r.Add("tier weg", "", "", Take);
            r.Add("spiel erfüllt", "", "", Take);
            r.Add("ende", "", "", a => a.Length > 0 ? "ok" : "!nein", null, true);
        }

        [Test]
        public void FindsCommandsAndPassesArguments()
        {
            Assert.AreEqual("ok", r.Execute("  Direktor   WUNSCH bigHead ", out _));
            CollectionAssert.AreEqual(new[] { "bigHead" }, got);
            Assert.AreEqual("ok", r.Execute("spiel erfuellt", out _));
            Assert.AreEqual("ok", r.Execute("spiel erfüllt", out _));
        }

        [Test]
        public void SecondWordAloneWorksOnlyWhenUnique()
        {
            Assert.AreEqual("direktor werfen", r.Find("werfen", out _).name);
            Assert.IsNull(r.Find("weg", out _));
            StringAssert.Contains("tier weg", r.Execute("weg", out _));
        }

        [Test]
        public void GroupAloneListsAndUnknownIsAnError()
        {
            StringAssert.Contains("direktor werfen", r.Execute("direktor", out _));
            StringAssert.StartsWith("!", r.Execute("direktor tanzen", out _));
            StringAssert.StartsWith("!", r.Execute("quatsch", out _));
            Assert.AreEqual("", r.Execute("   ", out _));
        }

        [Test]
        public void ClosesOnlyWhenItWorked()
        {
            r.Execute("ende", out bool closes);
            Assert.IsFalse(closes);
            r.Execute("ende final", out closes);
            Assert.IsTrue(closes);
        }

        [Test]
        public void TabCompletes()
        {
            Assert.AreEqual("direktor w", r.Complete("dir", out List<string> m));
            Assert.AreEqual(2, m.Count);
            Assert.AreEqual("direktor werfen ", r.Complete("direktor we", out _));
            Assert.AreEqual("direktor wunsch bigHead ", r.Complete("direktor wunsch bi", out _));
            Assert.AreEqual("direktor wunsch b", r.Complete("direktor wunsch ", out m));
            Assert.AreEqual(2, m.Count);
            Assert.AreEqual("xyz", r.Complete("xyz", out m));
            Assert.AreEqual(0, m.Count);
        }

        [Test]
        public void RealCommandsAreUniqueAndExplained()
        {
            var real = new ConsoleRegistry();
            DevCommands.Register(real, () => { });
            var seen = new HashSet<string>();
            foreach (var c in real.Commands)
            {
                Assert.IsTrue(seen.Add(ConsoleRegistry.Normalize(c.name)), c.name);
                Assert.IsNotEmpty(c.help, c.name);
                Assert.AreSame(c, real.Find(c.name, out _), c.name);
            }
        }
    }
}
