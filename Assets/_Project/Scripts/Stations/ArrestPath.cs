using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Weg vom Spieler zum Rolltor (D229): Punkte in gleichmäßigem Abstand, abrufbar nach zurückgelegter Strecke.
    /// Die Wegsuche läuft auf einem Raster am Boden (A*, acht Richtungen) und wird danach geglättet.
    /// </summary>
    public class ArrestPath
    {
        const float Step = 0.25f;

        readonly List<Vector3> pts = new List<Vector3>();
        readonly List<float> dist = new List<float>();

        public float Length => dist.Count > 0 ? dist[dist.Count - 1] : 0f;

        /// <summary>Aus Eckpunkten: dicht unterteilen und Ecken abrunden (Anfang und Ende bleiben).</summary>
        public ArrestPath(IList<Vector3> corners)
        {
            var dense = new List<Vector3> { corners[0] };
            for (int i = 1; i < corners.Count; i++)
            {
                float d = Vector3.Distance(corners[i - 1], corners[i]);
                int n = Mathf.Max(1, Mathf.CeilToInt(d / Step));
                for (int k = 1; k <= n; k++) dense.Add(Vector3.Lerp(corners[i - 1], corners[i], k / (float)n));
            }
            for (int i = 0; i < dense.Count; i++)
            {
                int r = Mathf.Min(2, Mathf.Min(i, dense.Count - 1 - i));
                var sum = Vector3.zero;
                for (int k = -r; k <= r; k++) sum += dense[i + k];
                pts.Add(sum / (2 * r + 1));
                dist.Add(i == 0 ? 0f : dist[i - 1] + Vector3.Distance(pts[i - 1], pts[i]));
            }
        }

        /// <summary>Punkt nach d Metern (außerhalb: Anfang bzw. Ende).</summary>
        public Vector3 At(float d)
        {
            if (d <= 0f) return pts[0];
            if (d >= Length) return pts[pts.Count - 1];
            int i = dist.BinarySearch(d);
            if (i >= 0) return pts[i];
            i = ~i;
            return Vector3.Lerp(pts[i - 1], pts[i], Mathf.InverseLerp(dist[i - 1], dist[i], d));
        }

        /// <summary>Waagerechte Laufrichtung an der Stelle d (zum Tor hin).</summary>
        public Vector3 Dir(float d)
        {
            float c = Mathf.Clamp(d, 0.3f, Mathf.Max(0.3f, Length - 0.3f));
            var v = At(c + 0.3f) - At(c - 0.3f);
            v.y = 0f;
            return v.sqrMagnitude > 1e-5f ? v.normalized : Vector3.forward;
        }

        /// <summary>
        /// Kürzester freier Weg in der Ebene (x, z) oder null. free = Stelle begehbar. Steht der Start oder das Ziel
        /// nicht frei, zählt die nächste freie Stelle im Umkreis von 2 m.
        /// </summary>
        public static List<Vector2> Find(Vector2 from, Vector2 to, Rect area, float cell, Func<Vector2, bool> free)
        {
            int w = Mathf.CeilToInt(area.width / cell) + 1, h = Mathf.CeilToInt(area.height / cell) + 1;
            var state = new sbyte[w * h];
            Vector2 Pos(int i) => new Vector2(area.xMin + i % w * cell, area.yMin + i / w * cell);
            bool Free(int i)
            {
                if (state[i] == 0) state[i] = (sbyte)(free(Pos(i)) ? 1 : -1);
                return state[i] > 0;
            }
            int Nearest(Vector2 p)
            {
                int best = -1;
                float bestD = 2f;
                for (int i = 0; i < w * h; i++)
                {
                    float d = Vector2.Distance(Pos(i), p);
                    if (d < bestD && Free(i)) { bestD = d; best = i; }
                }
                return best;
            }

            int start = Nearest(from), goal = Nearest(to);
            if (start < 0 || goal < 0) return null;
            var cost = new Dictionary<int, float> { [start] = 0f };
            var prev = new Dictionary<int, int>();
            var closed = new HashSet<int>();
            var open = new SortedSet<(float f, int i)> { (0f, start) };
            var goalPos = Pos(goal);
            while (open.Count > 0)
            {
                var top = open.Min;
                open.Remove(top);
                int cur = top.i;
                if (cur == goal) break;
                if (!closed.Add(cur)) continue;
                int cx = cur % w, cy = cur / w;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int n = ny * w + nx;
                    if (closed.Contains(n) || !Free(n)) continue;
                    // nicht diagonal um eine Ecke schneiden
                    if (dx != 0 && dy != 0 && (!Free(cy * w + nx) || !Free(ny * w + cx))) continue;
                    float c = cost[cur] + (dx != 0 && dy != 0 ? 1.4142f : 1f) * cell;
                    if (cost.TryGetValue(n, out var old) && old <= c) continue;
                    cost[n] = c;
                    prev[n] = cur;
                    open.Add((c + Vector2.Distance(Pos(n), goalPos), n));
                }
            }
            if (start != goal && !prev.ContainsKey(goal)) return null;

            var raw = new List<Vector2> { Pos(goal) };
            for (int i = goal; i != start; i = prev[i]) raw.Add(Pos(prev[i]));
            raw.Reverse();

            // Strecken begradigen: so weit springen, wie die Sichtlinie frei ist
            bool Clear(Vector2 a, Vector2 b)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(a, b) / (cell * 0.5f));
                for (int k = 1; k < n; k++)
                    if (!free(Vector2.Lerp(a, b, k / (float)n))) return false;
                return true;
            }
            var path = new List<Vector2> { raw[0] };
            int at = 0;
            while (at < raw.Count - 1)
            {
                int far = raw.Count - 1;
                while (far > at + 1 && !Clear(raw[at], raw[far])) far--;
                path.Add(raw[far]);
                at = far;
            }
            return path;
        }
    }
}
