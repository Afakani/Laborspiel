using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>Kantige Formen für die Mine (D263): Fels als Netz aus flachen Flächen, Waldboden, Tannen und tote Bäume.</summary>
    internal static class MineMeshes
    {
        /// <summary>Sammelt Dreiecke mit eigener Normale; UV in Metern entlang der stärksten Achse.</summary>
        internal class Facets
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized;
                foreach (var p in new[] { a, b, c })
                {
                    t.Add(v.Count);
                    v.Add(p);
                    n.Add(nn);
                    float x = Mathf.Abs(nn.x), y = Mathf.Abs(nn.y), z = Mathf.Abs(nn.z);
                    uv.Add(y > x && y > z ? new Vector2(p.x, p.z) : x > z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                }
            }

            /// <summary>Dünner werdender Ast mit drei Seiten.</summary>
            public void Limb(Vector3 a, Vector3 b, float r0, float r1, int sides = 4)
            {
                var d = (b - a).normalized;
                var s = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var u = Vector3.Cross(s, d);
                for (int i = 0; i < sides; i++)
                {
                    float w0 = i * Mathf.PI * 2f / sides, w1 = (i + 1) * Mathf.PI * 2f / sides;
                    var d0 = s * Mathf.Cos(w0) + u * Mathf.Sin(w0);
                    var d1 = s * Mathf.Cos(w1) + u * Mathf.Sin(w1);
                    Out(a + d0 * r0, a + d1 * r0, b + d1 * r1, (d0 + d1));
                    Out(a + d0 * r0, b + d1 * r1, b + d0 * r1, (d0 + d1));
                }
            }

            /// <summary>Dreieck, das in Richtung outward zeigt.</summary>
            public void Out(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) Tri(a, b, c);
                else Tri(a, c, b);
            }

            public Mesh Save(string key)
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
                return LookDevKit.SaveMesh(key, m, true);
            }
        }

        static float Noise(float x, float y, float seed) => Mathf.PerlinNoise(x + seed * 13.7f + 50f, y + seed * 7.3f + 50f);

        /// <summary>Grate: scharfe Kanten statt weicher Hügel.</summary>
        static float Ridge(float x, float y, float seed) => 1f - Mathf.Abs(Noise(x, y, seed) * 2f - 1f);

        /// <summary>Felswand mit Gipfeln, öffnet sich um das Schachtloch. rock und snow: steile und flache Flächen getrennt.</summary>
        public static void Mountain(out Mesh rock, out Mesh snow)
        {
            const int cols = 78, rows = 30;
            const float half = 46f;
            var p = new Vector3[cols + 1, rows + 1];
            for (int i = 0; i <= cols; i++)
            for (int j = 0; j <= rows; j++)
            {
                float x = Mathf.Lerp(-half, half, i / (float)cols), k = j / (float)rows;
                float peak = 15f + 17f * Mathf.Exp(-Mathf.Pow((x - 5f) / 13f, 2f)) + 9f * Ridge(x * 0.09f, 0f, 1f) + 4f * Ridge(x * 0.31f, 0f, 2f);
                float y = -0.6f + k * peak;
                // Am Eingang glatt, sonst zerklüftet
                float free = Mathf.Clamp01((new Vector2(x, Mathf.Max(0f, y - 1.4f)).magnitude - 2.1f) / 4f);
                float z = 0.9f + y * (0.2f + 0.45f * k) - free * (2.6f * Ridge(x * 0.16f, y * 0.13f, 3f) + 1.3f * Ridge(x * 0.45f, y * 0.4f, 4f) - 0.9f);
                z -= Mathf.Pow(Mathf.Abs(x) / half, 2f) * 16f;
                float jx = free * (Noise(i * 0.9f, j * 0.9f, 5f) - 0.5f) * 1.1f;
                p[i, j] = new Vector3(x + jx, y, z);
            }
            var r = new Facets();
            var s = new Facets();
            for (int i = 0; i < cols; i++)
            for (int j = 0; j < rows; j++)
            {
                void Add(Vector3 a, Vector3 b, Vector3 c)
                {
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    (n.y > 0.52f ? s : r).Tri(a, b, c);
                }
                Add(p[i, j], p[i, j + 1], p[i + 1, j + 1]);
                Add(p[i, j], p[i + 1, j + 1], p[i + 1, j]);
            }
            rock = r.Save("Mine_MountainRock");
            snow = s.Save("Mine_MountainSnow");
        }

        /// <summary>Mitte des Matschwegs: am Eingang gerade, weiter hinten schlängelt er sich durch den Wald.</summary>
        public static float PathX(float z) => z > -17f ? 0f : 4.5f * (1f - Mathf.Cos((z + 17f) * 0.13f)) * 0.6f;

        public static float GroundHeight(float x, float z)
        {
            float off = Mathf.Clamp01((Mathf.Abs(x - PathX(z)) - 1.5f) / 2.5f);
            return off * (0.25f + 1.1f * Noise(x * 0.16f, z * 0.16f, 6f) + 0.3f * Noise(x * 0.6f, z * 0.6f, 7f)) + 0.04f * Noise(x * 1.4f, z * 1.4f, 8f);
        }

        /// <summary>Waldboden; mud = der braune Matschweg mit Fahrrinnen.</summary>
        public static Mesh Ground(out Mesh mud)
        {
            var f = new Facets();
            const float step = 0.7f;
            // Unter dem Weg liegt der Schnee tiefer, sonst schaut er durch die Fahrrinnen
            Vector3 P(float a, float b) => new Vector3(a, GroundHeight(a, b) - 0.25f * Mathf.Clamp01((1.5f - Mathf.Abs(a - PathX(b))) / 0.5f), b);
            for (float x = -38f; x < 38f; x += step)
            for (float z = -52f; z < 6f; z += step)
            {
                f.Tri(P(x, z), P(x, z + step), P(x + step, z + step));
                f.Tri(P(x, z), P(x + step, z + step), P(x + step, z));
            }
            // Streifen auf dem Weg: in der Mitte über dem Schnee, am Rand taucht er unregelmäßig darunter
            var m = new Facets();
            const int across = 22;
            const float len = 0.28f;
            Vector3 M(int i, float z)
            {
                float u = i / (float)across * 2f - 1f, d = Mathf.Abs(u) * 2.5f, x = PathX(z) + u * 2.5f;
                float edge = 1.25f + 0.75f * Noise(u > 0f ? 3f : 9f, z * 0.55f, 12f) + 0.25f * Noise(u > 0f ? 5f : 2f, z * 2.1f, 15f);
                float y = 0.06f - 0.3f * Mathf.Clamp01((d - edge) / 0.5f);
                y -= 0.075f * Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.2f, 2f));
                y += 0.07f * (Noise(x * 2.6f, z * 1.3f, 11f) - 0.5f) + 0.05f * (Noise(x * 6f, z * 5f, 16f) - 0.5f);
                return new Vector3(x, GroundHeight(x, z) + y, z);
            }
            for (float z = -51f; z < -0.9f; z += len)
            for (int i = 0; i < across; i++)
            {
                m.Tri(M(i, z), M(i, z + len), M(i + 1, z + len));
                m.Tri(M(i, z), M(i + 1, z + len), M(i + 1, z));
            }
            mud = m.Save("Mine_Mud");
            return f.Save("Mine_Ground");
        }

        /// <summary>Kohlebrocken: eingedellte Kugel mit flachen Bruchflächen, Durchmesser etwa 1.</summary>
        public static Mesh Lump(int seed)
        {
            var f = new Facets();
            const int lon = 7, lat = 5;
            Vector3 P(int i, int j)
            {
                float a = i % lon * Mathf.PI * 2f / lon, b = Mathf.PI * j / lat;
                var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                return d * (0.36f + 0.3f * Noise(d.x * 1.9f + d.y, d.z * 1.9f - d.y, 20f + seed));
            }
            for (int i = 0; i < lon; i++)
            for (int j = 0; j < lat; j++)
            {
                var c = (P(i, j) + P(i + 1, j + 1)) * 0.5f;
                f.Out(P(i, j), P(i, j + 1), P(i + 1, j + 1), c);
                if (j > 0) f.Out(P(i, j), P(i + 1, j + 1), P(i + 1, j), c);
            }
            return f.Save("Mine_Lump" + seed);
        }

        /// <summary>Wellblech, vorn leicht hochgebogen und verbeult, von beiden Seiten sichtbar.</summary>
        public static Mesh Corrugated(float width, float depth)
        {
            var f = new Facets();
            const int nx = 48, nz = 8;
            Vector3 P(int i, int j)
            {
                float u = i / (float)nx, k = j / (float)nz;
                float y = Mathf.Sin(i * Mathf.PI / 2f + 0.5f) * 0.035f + 0.12f * Noise(u * 2f, k * 2f, 13f) + 0.16f * Mathf.Pow(1f - k, 4f) * (0.4f + Noise(u * 3f, 0f, 14f));
                return new Vector3((u - 0.5f) * width, y, (k - 0.5f) * depth);
            }
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                foreach (var up in new[] { Vector3.up, Vector3.down })
                {
                    f.Out(P(i, j), P(i, j + 1), P(i + 1, j + 1), up);
                    f.Out(P(i, j), P(i + 1, j + 1), P(i + 1, j), up);
                }
            return f.Save("Mine_Corrugated");
        }

        /// <summary>Tanne mit zerfransten, hängenden Astkränzen.</summary>
        public static Mesh Spruce(int seed)
        {
            var rng = new System.Random(100 + seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var f = new Facets();
            float h = R(9f, 13f);
            f.Limb(Vector3.down * 0.4f, Vector3.up * h * 0.95f, 0.2f, 0.03f, 6);
            int tiers = 11;
            for (int i = 0; i < tiers; i++)
            {
                float k = i / (float)(tiers - 1), y = Mathf.Lerp(1.6f, h * 0.93f, k), r = Mathf.Lerp(2.1f, 0.25f, k) * R(0.8f, 1.15f);
                int n = 9;
                float turn = R(0f, 6f);
                for (int s = 0; s < n; s++)
                {
                    if (rng.NextDouble() < 0.14) continue;
                    float a = turn + s * Mathf.PI * 2f / n, w = Mathf.PI / n * 1.05f, len = r * R(0.65f, 1.2f);
                    Vector3 D(float q) => new Vector3(Mathf.Cos(q), 0f, Mathf.Sin(q));
                    var top = Vector3.up * (y + 0.5f);
                    var tip = D(a) * len + Vector3.up * (y - len * R(0.35f, 0.6f));
                    var l = D(a - w) * len * 0.55f + Vector3.up * (y - 0.05f);
                    var rr = D(a + w) * len * 0.55f + Vector3.up * (y - 0.05f);
                    foreach (var up in new[] { Vector3.up, Vector3.down })
                    {
                        f.Out(top, l, tip, up + D(a) * 0.1f);
                        f.Out(top, tip, rr, up + D(a) * 0.1f);
                    }
                }
            }
            return f.Save("Mine_Spruce" + seed);
        }

        /// <summary>Toter Baum: krummer Stamm, kahle Äste wie Finger.</summary>
        public static Mesh DeadTree(int seed)
        {
            var rng = new System.Random(200 + seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var f = new Facets();
            void Grow(Vector3 from, Vector3 dir, float len, float r, int depth)
            {
                int parts = depth == 0 ? 6 : 3;
                for (int i = 0; i < parts; i++)
                {
                    dir = (dir + new Vector3(R(-0.28f, 0.28f), R(-0.08f, 0.16f), R(-0.28f, 0.28f))).normalized;
                    var to = from + dir * len / parts;
                    float r1 = r * 0.8f;
                    f.Limb(from, to, r, r1, depth == 0 ? 6 : 3);
                    if (depth < 3 && (depth > 0 || i >= 2))
                        for (int b = 0; b < (depth == 0 ? 2 : 1); b++)
                            Grow(to, (dir * 0.5f + new Vector3(R(-1f, 1f), R(-0.1f, 0.6f), R(-1f, 1f))).normalized, len * R(0.35f, 0.5f), r1 * 0.6f, depth + 1);
                    from = to;
                    r = r1;
                }
            }
            Grow(Vector3.down * 0.3f, Vector3.up, R(7f, 9f), 0.24f, 0);
            return f.Save("Mine_DeadTree" + seed);
        }

        /// <summary>Stollen von z = -2 bis length, offen zur Kaverne. Flächen zeigen nach innen.</summary>
        public static Mesh Tunnel(float length)
        {
            const int seg = 14;
            var f = new Facets();
            int rows = Mathf.CeilToInt((length + 2f) / 0.75f);
            Vector3 P(int s, int j)
            {
                float a = s % seg * Mathf.PI * 2f / seg, z = -2f + j * (length + 2f) / rows;
                float r = 1.75f + 0.75f * (Ridge(Mathf.Cos(a) * 1.1f + z * 0.5f, Mathf.Sin(a) * 1.1f + z * 0.31f, 9f) - 0.45f);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Max(0f, 1.3f + Mathf.Sin(a) * r), z);
            }
            for (int s = 0; s < seg; s++)
            for (int j = 0; j < rows; j++)
            {
                var inward = new Vector3(0f, 1.3f, (P(s, j).z + P(s, j + 1).z) * 0.5f) - (P(s, j) + P(s + 1, j + 1)) * 0.5f;
                f.Out(P(s, j), P(s, j + 1), P(s + 1, j + 1), inward);
                f.Out(P(s, j), P(s + 1, j + 1), P(s + 1, j), inward);
            }
            return f.Save("Mine_Tunnel");
        }

        /// <summary>Kaverne als zerklüftete Halbkugel um den Ursprung, vorn offen für den Stollen.</summary>
        public static Mesh Cave(float radius)
        {
            const int lon = 30, lat = 12;
            var f = new Facets();
            Vector3 P(int i, int j)
            {
                float a = i % lon * Mathf.PI * 2f / lon, b = Mathf.Lerp(-0.12f, Mathf.PI * 0.5f, j / (float)lat);
                var d = new Vector3(Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b) * 0.75f, Mathf.Cos(b) * Mathf.Cos(a));
                float r = radius * (0.82f + 0.3f * Ridge(d.x * 2.3f + d.y, d.z * 2.3f - d.y * 1.7f, 10f));
                return d * r;
            }
            for (int i = 0; i < lon; i++)
            for (int j = 0; j < lat; j++)
            {
                var c = (P(i, j) + P(i + 1, j + 1)) * 0.5f;
                if (c.z < 0f && Mathf.Abs(c.x) < 1.9f && c.y < 3.2f) continue;
                f.Out(P(i, j), P(i, j + 1), P(i + 1, j + 1), -c);
                f.Out(P(i, j), P(i + 1, j + 1), P(i + 1, j), -c);
            }
            return f.Save("Mine_Cave");
        }
    }
}
