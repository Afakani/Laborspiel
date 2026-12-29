using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PlanErfuellt.Tests
{
    /// <summary>Weg der Festnahme (D229): Wegsuche um Hindernisse und Abruf nach Strecke.</summary>
    public class ArrestPathTests
    {
        static readonly Rect Area = Rect.MinMaxRect(-5f, -5f, 5f, 5f);

        [Test]
        public void PathGoesAroundWall()
        {
            // Wand bei x = 0, offen nur bei z > 3
            bool Free(Vector2 p) => Mathf.Abs(p.x) > 0.6f || p.y > 3f;
            var path = ArrestPath.Find(new Vector2(-4f, 0f), new Vector2(4f, 0f), Area, 0.25f, Free);
            Assert.IsNotNull(path);
            for (int i = 1; i < path.Count; i++)
                for (int k = 0; k <= 20; k++)
                    Assert.IsTrue(Free(Vector2.Lerp(path[i - 1], path[i], k / 20f)), "Weg läuft durch die Wand");
            Assert.Less(Vector2.Distance(path[0], new Vector2(-4f, 0f)), 0.3f);
            Assert.Less(Vector2.Distance(path[path.Count - 1], new Vector2(4f, 0f)), 0.3f);
        }

        [Test]
        public void NoPathWhenClosed() =>
            Assert.IsNull(ArrestPath.Find(new Vector2(-4f, 0f), new Vector2(4f, 0f), Area, 0.25f, p => Mathf.Abs(p.x) > 0.6f));

        [Test]
        public void DistanceRunsFromStartToEnd()
        {
            var path = new ArrestPath(new List<Vector3> { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 3f) });
            Assert.AreEqual(7f, path.Length, 0.4f);
            Assert.AreEqual(Vector3.zero, path.At(-1f));
            Assert.Less(Vector3.Distance(new Vector3(4f, 0f, 3f), path.At(99f)), 0.001f);
            Assert.Greater(path.Dir(1f).x, 0.99f);
            Assert.Greater(path.Dir(6.5f).z, 0.99f);
        }
    }
}
