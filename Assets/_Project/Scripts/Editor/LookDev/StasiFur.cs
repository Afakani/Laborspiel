using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>Schwarzer Pelz für die Stasi-Männer an der Mine (D265): viele kleine hängende Zotteln über Mantel, Ärmeln und Kragen.</summary>
    internal static class StasiFur
    {
        /// <summary>Zotteln auf einer Drehform; profile = (Radius, Höhe) von unten nach oben, len = Länge in m, lift 0..1 = wie weit sie abstehen.</summary>
        public static Mesh Shell(string key, Vector2[] profile, Vector2 squash, float perMeter, float len, float lift, int seed)
        {
            var f = new MineMeshes.Facets();
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 lo = profile[i], hi = profile[i + 1], along = hi - lo;
                int rows = Mathf.Max(1, Mathf.CeilToInt(along.magnitude / (len * 0.42f)));
                for (int r = 0; r < rows; r++)
                {
                    var q = Vector2.Lerp(lo, hi, (r + 0.5f) / rows);
                    int n = Mathf.Max(6, Mathf.RoundToInt(q.x * Mathf.PI * 2f * perMeter));
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k + (r % 2) * 0.5f + R(-0.3f, 0.3f)) * Mathf.PI * 2f / n;
                        var side = new Vector3(Mathf.Cos(a) * squash.x, 0f, Mathf.Sin(a) * squash.y);
                        var normal = (side.normalized * along.y - Vector3.up * along.x).normalized;
                        var down = Vector3.ProjectOnPlane(Vector3.down, normal).normalized;
                        var root = side * q.x + Vector3.up * (q.y + R(-0.01f, 0.01f)) - normal * 0.012f;
                        var dir = (down + normal * lift * R(0.6f, 1.4f) + Vector3.Cross(normal, down) * R(-0.35f, 0.35f)).normalized;
                        f.Limb(root, root + dir * len * R(0.75f, 1.25f), len * 0.24f, 0.001f, 3);
                    }
                }
            }
            return f.Save(key);
        }
    }
}
