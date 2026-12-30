using System;
using System.Collections.Generic;
using UnityEngine;
using S = PlanErfuellt.EditorTools.SdfMesher;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Formen des Direktors als weiche Abstandsfelder (D240): Gesicht mit Hängebacken, Schnauzbart, Mantel, Hände, Stiefel.
    /// Koordinaten: Rumpf im Raum von Body, Kopfteile um den Kopf-Drehpunkt, Arme und Beine um Schulter und Hüfte.
    /// </summary>
    public static class DirectorModel
    {
        const string Dir = "Assets/_Project/Art/Models/Director";
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Bake(string name, S.Field f, Vector3 center, Vector3 size, float cell, Func<Vector3, bool> keep = null)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            return Cache[name] = S.Save(S.Build(name, f, new Bounds(center, size), cell, Vector3.zero, keep), $"{Dir}/{name}.asset");
        }

        /// <summary>Mehrere Kleinteile eines Materials zu einem Mesh (Orden, Knöpfe, Fransen).</summary>
        public static Mesh Combine(string name, List<CombineInstance> parts)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            return Cache[name] = S.Save(mesh, $"{Dir}/{name}.asset");
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>Weicher Schnitt: gerundete statt ausgefranster Kanten.</summary>
        static float Cut(float a, float b, float k) => -S.SMin(-a, -b, k);
        static Vector3 MirrorX(Vector3 p) => new Vector3(Mathf.Abs(p.x), p.y, p.z);

        // ---------- Rumpf ----------

        /// <summary>Uniformrock: breite Schultern, gewölbte Brust, Bauch, der über den Gürtel hängt.</summary>
        public static float Coat(Vector3 p)
        {
            float d = S.SMin(S.Ellipsoid(p, V(0f, 1.13f, 0.1f), V(0.43f, 0.4f, 0.4f)), S.Ellipsoid(p, V(0f, 1.42f, 0f), V(0.4f, 0.3f, 0.29f)), 0.12f);
            d = S.SMin(d, S.Capsule(p, V(-0.34f, 1.56f, 0f), V(0.34f, 1.56f, 0f), 0.13f, 0.13f), 0.1f);
            return Mathf.Max(d, 0.86f - p.y);
        }

        /// <summary>Mantelschoß mit Falten, nach unten ausgestellt.</summary>
        static float Skirt(Vector3 p)
        {
            float t = Mathf.InverseLerp(0.95f, 0.57f, p.y), z = p.z - 0.04f;
            float fold = Mathf.Sin(Mathf.Atan2(p.x, z) * 13f) * 0.014f * t;
            return Cut((new Vector2(p.x, z).magnitude - Mathf.Lerp(0.4f, 0.475f, t) - fold) * 0.9f, Mathf.Abs(p.y - 0.76f) - 0.19f, 0.03f);
        }

        static float Torso(Vector3 p) => Mathf.Min(Coat(p), Skirt(p));

        /// <summary>Punkt vorn auf dem Rumpf bei (x, y) und Drehung, deren Z-Achse von der Oberfläche weg zeigt.</summary>
        public static Matrix4x4 OnFront(float x, float y, float lift, float roll = 0f, float scale = 1f)
        {
            var p = V(x, y, 0.9f);
            for (int i = 0; i < 200 && Torso(p) > 0.001f; i++) p.z -= Mathf.Max(Torso(p) * 0.7f, 0.001f);
            const float h = 0.02f;
            var n = V(Torso(p + Vector3.right * h) - Torso(p - Vector3.right * h), Torso(p + Vector3.up * h) - Torso(p - Vector3.up * h), Torso(p + Vector3.forward * h) - Torso(p - Vector3.forward * h)).normalized;
            return Matrix4x4.TRS(p + n * lift, Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0f, 0f, roll), Vector3.one * scale);
        }

        /// <summary>Flächen im Inneren des Rumpfs sieht niemand, sie werden weggelassen.</summary>
        static bool Visible(Vector3 p) => Torso(p) > -0.012f;

        public static Mesh CoatMesh() => Bake("Dir_Coat", Coat, V(0f, 1.27f, 0.08f), V(1.04f, 0.94f, 0.96f), 0.028f);
        public static Mesh SkirtMesh() => Bake("Dir_Skirt", Skirt, V(0f, 0.76f, 0.04f), V(1.06f, 0.44f, 1.06f), 0.026f);
        public static Mesh BeltMesh() => Bake("Dir_Belt", p => Cut(Torso(p) - 0.024f, Mathf.Abs(p.y - 0.91f) - 0.047f, 0.02f), V(0f, 0.91f, 0.06f), V(0.96f, 0.14f, 0.98f), 0.0175f, Visible);

        /// <summary>Schulterriemen von der Schulter schräg zur Hüfte, liegt vorn und hinten auf.</summary>
        public static Mesh StrapMesh()
        {
            var n = V(0.735f, -0.678f, 0f);
            return Bake("Dir_Strap", p => Mathf.Max(Cut(Coat(p) - 0.022f, Mathf.Abs(Vector3.Dot(p - V(-0.05f, 1.275f, 0f), n)) - 0.034f, 0.024f), 0.92f - p.y), V(0f, 1.3f, 0.07f), V(1f, 0.86f, 0.98f), 0.0175f, Visible);
        }

        /// <summary>Rote Paspel der Knopfleiste, folgt dem Bauch.</summary>
        public static Mesh PipingMesh() => Bake("Dir_Piping", p => Mathf.Max(Cut(Coat(p) - 0.013f, Mathf.Abs(p.x) - 0.013f, 0.012f), Mathf.Max(0.95f - p.y, 0.1f - p.z)), V(0f, 1.28f, 0.32f), V(0.06f, 0.76f, 0.5f), 0.0105f, Visible);

        /// <summary>Niedriger Stehkragen, über den das Doppelkinn quillt.</summary>
        public static Mesh CollarMesh() => Bake("Dir_Collar", p =>
        {
            float d = new Vector2(p.x, p.z - 0.03f).magnitude - Mathf.Lerp(0.245f, 0.27f, Mathf.InverseLerp(1.62f, 1.75f, p.y));
            return Cut(Mathf.Abs(d + 0.017f) - 0.017f, Mathf.Abs(p.y - 1.68f) - 0.065f, 0.016f);
        }, V(0f, 1.68f, 0.03f), V(0.6f, 0.18f, 0.6f), 0.0135f);

        // ---------- Kopf ----------

        /// <summary>Gesicht: Hängebacken, Kinn mit Doppelkinn, Brauenwulst, Augenhöhlen und Tränensäcke.</summary>
        static float Face(Vector3 p)
        {
            var q = MirrorX(p);
            float d = S.Ellipsoid(p, V(0f, 0.03f, 0f), V(0.235f, 0.25f, 0.235f));
            d = S.SMin(d, S.Ellipsoid(q, V(0.125f, -0.12f, 0.07f), V(0.135f, 0.125f, 0.14f)), 0.05f);
            d = S.SMin(d, S.Ellipsoid(p, V(0f, -0.17f, 0.1f), V(0.12f, 0.09f, 0.135f)), 0.04f);
            d = S.SMin(d, S.Ellipsoid(p, V(0f, -0.255f, 0.05f), V(0.215f, 0.075f, 0.185f)), 0.025f);
            d = S.SMin(d, S.Capsule(q, V(0f, 0.115f, 0.205f), V(0.12f, 0.12f, 0.17f), 0.04f, 0.035f), 0.04f);
            d = S.SSub(d, S.Sphere(q, V(0.092f, 0.05f, 0.245f), 0.05f), 0.03f);
            return S.SMin(d, S.Capsule(q, V(0.06f, -0.008f, 0.21f), V(0.125f, -0.004f, 0.19f), 0.016f, 0.014f), 0.02f);
        }

        public static Mesh FaceMesh() => Bake("Dir_Face", Face, V(0f, -0.03f, 0.03f), V(0.58f, 0.66f, 0.56f), 0.0135f);

        /// <summary>Knollennase mit Nasenflügeln.</summary>
        public static Mesh NoseMesh() => Bake("Dir_Nose", p =>
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Capsule(p, V(0f, 0.075f, 0.205f), V(0f, -0.01f, 0.265f), 0.026f, 0.042f), S.Sphere(p, V(0f, -0.028f, 0.29f), 0.058f), 0.03f);
            d = S.SMin(d, S.Sphere(q, V(0.045f, -0.042f, 0.262f), 0.034f), 0.02f);
            return S.SSub(d, S.Sphere(q, V(0.026f, -0.084f, 0.285f), 0.015f), 0.012f);
        }, V(0f, -0.01f, 0.25f), V(0.2f, 0.26f, 0.24f), 0.0075f);

        /// <summary>Ohr mit Muschel (side −1 links, +1 rechts).</summary>
        public static Mesh EarMesh(float side) => Bake(side < 0f ? "Dir_EarL" : "Dir_EarR", p =>
        {
            p.x *= side;
            float d = S.Ellipsoid(p, V(0.247f, 0f, -0.01f), V(0.04f, 0.078f, 0.058f));
            return S.SSub(d, S.Ellipsoid(p, V(0.29f, 0.005f, 0.008f), V(0.03f, 0.05f, 0.034f)), 0.012f);
        }, V(0.25f * side, 0f, -0.01f), V(0.12f, 0.2f, 0.16f), 0.0075f);

        /// <summary>Augenlid: halbe Schale um den Augapfel, Drehpunkt in dessen Mitte.</summary>
        public static Mesh LidMesh() => Bake("Dir_Lid", p => Cut(p.magnitude - 0.059f, -0.004f - p.y, 0.009f), V(0f, 0.025f, 0f), V(0.13f, 0.09f, 0.13f), 0.0065f);

        /// <summary>Buschiger Schnauzbart mit Strähnen und hochgezwirbelten Spitzen.</summary>
        public static Mesh MoustacheMesh() => Bake("Dir_Moustache", p =>
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Capsule(q, V(0.012f, -0.078f, 0.262f), V(0.085f, -0.095f, 0.25f), 0.036f, 0.044f), S.Capsule(q, V(0.085f, -0.095f, 0.25f), V(0.155f, -0.14f, 0.215f), 0.044f, 0.028f), 0.02f);
            d = S.SMin(d, S.Capsule(q, V(0.155f, -0.14f, 0.215f), V(0.215f, -0.105f, 0.19f), 0.026f, 0.01f), 0.02f);
            return d + Mathf.Sin(q.x * 75f + (q.y + q.z) * 160f) * 0.0045f;
        }, V(0f, -0.105f, 0.23f), V(0.5f, 0.2f, 0.2f), 0.0075f);

        /// <summary>Buschige Braue, liegt quer um ihren Drehpunkt.</summary>
        public static Mesh BrowMesh() => Bake("Dir_Brow", p =>
        {
            float d = S.SMin(S.Capsule(p, V(-0.07f, -0.006f, -0.012f), V(0f, 0.008f, 0f), 0.017f, 0.027f), S.Capsule(p, V(0f, 0.008f, 0f), V(0.07f, -0.006f, -0.012f), 0.027f, 0.017f), 0.015f);
            return d + Mathf.Sin(p.x * 130f + p.y * 90f) * 0.004f;
        }, Vector3.zero, V(0.21f, 0.1f, 0.1f), 0.0065f);

        // ---------- Mütze ----------

        public static Mesh CapCrownMesh() => LookDevKit.Lathe("DirCapCrown", new[]
        {
            new Vector2(0.258f, 0.055f), new Vector2(0.285f, 0.09f), new Vector2(0.345f, 0.135f), new Vector2(0.385f, 0.165f),
            new Vector2(0.375f, 0.19f), new Vector2(0.3f, 0.21f), new Vector2(0.15f, 0.222f), new Vector2(0f, 0.225f)
        }, 40);

        public static Mesh CapPipingMesh()
        {
            var ring = new Vector2[9];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = -Mathf.PI / 2f + i * Mathf.PI / 4f;
                ring[i] = new Vector2(0.384f + Mathf.Cos(a) * 0.009f, 0.168f + Mathf.Sin(a) * 0.009f);
            }
            return LookDevKit.Lathe("DirCapPiping", ring, 40);
        }

        /// <summary>Gebogener Lackschirm, zieht sich vorn über die Stirn.</summary>
        public static Mesh VisorMesh() => Bake("Dir_Visor", p =>
        {
            float outer = (new Vector2(p.x / 0.25f, (p.z - 0.17f) / 0.205f).magnitude - 1f) * 0.2f;
            float bend = p.y + 0.42f * (p.z - 0.25f) + 1.1f * p.x * p.x;
            return Cut(Mathf.Max(outer, 0.235f - new Vector2(p.x, p.z).magnitude), Mathf.Abs(bend) * 0.85f - 0.013f, 0.018f);
        }, V(0f, -0.02f, 0.25f), V(0.54f, 0.22f, 0.32f), 0.009f);

        /// <summary>Fünfzackiger Stern mit Außenradius 1 in der XY-Ebene, zur Mitte hin gewölbt.</summary>
        public static Mesh StarMesh()
        {
            const string name = "Dir_Star";
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                // Umlaufsinn nach außen (vom Mittelpunkt weg) wählen
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                foreach (var v in new[] { a, b, c }) { tris.Add(verts.Count); verts.Add(v); }
            }
            Vector3 P(int i, float z)
            {
                float a = i * Mathf.PI / 5f, rad = i % 2 == 0 ? 1f : 0.42f;
                return V(Mathf.Sin(a) * rad, Mathf.Cos(a) * rad, z);
            }
            for (int i = 0; i < 10; i++)
            {
                Tri(V(0f, 0f, 0.3f), P(i, 0.1f), P(i + 1, 0.1f));
                Tri(P(i, 0.1f), P(i + 1, 0.1f), P(i, -0.1f));
                Tri(P(i + 1, 0.1f), P(i + 1, -0.1f), P(i, -0.1f));
                Tri(V(0f, 0f, -0.1f), P(i, -0.1f), P(i + 1, -0.1f));
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return Cache[name] = S.Save(mesh, $"{Dir}/{name}.asset");
        }

        /// <summary>Spiegelei am Band: Orden „Held der Eierproduktion“.</summary>
        public static Mesh EggWhiteMesh() => Bake("Dir_EggWhite", p =>
        {
            float a = Mathf.Atan2(p.y, p.x);
            return S.Ellipsoid(p, Vector3.zero, V(0.062f, 0.052f, 0.012f)) * 0.8f + (Mathf.Sin(a * 3f + 0.6f) + Mathf.Sin(a * 5f)) * 0.0035f;
        }, Vector3.zero, V(0.16f, 0.15f, 0.04f), 0.005f);

        // ---------- Nach dem Serum im Kaviar (D242) ----------

        /// <summary>Kuheuter mit vier Zitzen, hängt unter dem Bauch hervor.</summary>
        public static Mesh UdderMesh() => Bake("Dir_Udder", p =>
        {
            float d = S.Ellipsoid(p, V(0f, 0f, 0f), V(0.2f, 0.16f, 0.17f));
            foreach (float x in new[] { -0.085f, 0.085f })
            foreach (float z in new[] { -0.02f, 0.1f })
                d = S.SMin(d, S.Capsule(p, V(x, -0.1f, z), V(x * 1.2f, -0.23f, z + 0.03f), 0.034f, 0.022f), 0.03f);
            return d;
        }, V(0f, -0.05f, 0.02f), V(0.5f, 0.5f, 0.46f), 0.015f);

        /// <summary>Kuhhorn seitlich an der Mütze, nach oben gebogen (Koordinaten um den Kopf-Drehpunkt).</summary>
        public static Mesh HornMesh(float side) => Bake(side < 0f ? "Dir_HornL" : "Dir_HornR", p =>
        {
            p.x *= side;
            return S.SMin(S.Capsule(p, V(0.24f, 0.2f, 0f), V(0.42f, 0.25f, 0.02f), 0.055f, 0.042f), S.Capsule(p, V(0.42f, 0.25f, 0.02f), V(0.5f, 0.46f, 0.05f), 0.042f, 0.01f), 0.03f);
        }, V(0.37f * side, 0.32f, 0.02f), V(0.42f, 0.44f, 0.18f), 0.0125f);

        /// <summary>Großer Hühnerschnabel über Nase und Mund.</summary>
        public static Mesh BeakMesh() => Bake("Dir_Beak", p =>
        {
            float up = S.Capsule(p, V(0f, 0.03f, 0f), V(0f, -0.05f, 0.24f), 0.105f, 0.012f);
            float low = S.Capsule(p, V(0f, -0.09f, 0f), V(0f, -0.115f, 0.15f), 0.062f, 0.012f);
            return S.SSub(Mathf.Min(up, low), S.Capsule(p, V(-0.2f, -0.062f, 0.1f), V(0.2f, -0.062f, 0.1f), 0.006f, 0.006f), 0.01f);
        }, V(0f, -0.03f, 0.08f), V(0.28f, 0.34f, 0.42f), 0.01f);

        // ---------- Arme und Beine ----------

        /// <summary>Ärmel mit Falten am Ellbogen.</summary>
        public static Mesh SleeveMesh() => Bake("Dir_Sleeve", p =>
        {
            float d = S.SMin(S.Capsule(p, Vector3.zero, V(0f, -0.27f, 0.01f), 0.138f, 0.115f), S.Capsule(p, V(0f, -0.27f, 0.01f), V(0f, -0.47f, 0.03f), 0.115f, 0.095f), 0.03f);
            float e = (p.y + 0.27f) / 0.09f;
            return d + Mathf.Sin(p.y * 95f + p.z * 25f) * 0.006f * Mathf.Exp(-e * e);
        }, V(0f, -0.21f, 0.01f), V(0.32f, 0.76f, 0.32f), 0.02f);

        /// <summary>Hand mit vier Fingern und Daumen (side −1 links, +1 rechts), Handfläche zum Körper.</summary>
        public static Mesh HandMesh(float side) => Bake(side < 0f ? "Dir_HandL" : "Dir_HandR", p =>
        {
            p.x *= side;
            float d = S.Ellipsoid(p, V(0f, -0.61f, 0.035f), V(0.046f, 0.07f, 0.068f));
            for (int i = 0; i < 4; i++)
            {
                float z = -0.012f + i * 0.033f, len = i == 0 ? 0.045f : i == 3 ? 0.05f : 0.062f;
                var knuckle = V(0f, -0.665f, z);
                var mid = knuckle + V(-0.006f, -len * 0.6f, 0f);
                d = S.SMin(d, Mathf.Min(S.Capsule(p, knuckle, mid, 0.0205f, 0.019f), S.Capsule(p, mid, mid + V(-0.028f, -len * 0.45f, 0f), 0.019f, 0.016f)), 0.007f);
            }
            return S.SMin(d, S.Capsule(p, V(-0.01f, -0.6f, 0.085f), V(-0.035f, -0.665f, 0.12f), 0.024f, 0.018f), 0.015f);
        }, V(-0.015f * side, -0.65f, 0.045f), V(0.17f, 0.27f, 0.24f), 0.0085f);

        /// <summary>Reithose: oben weit ausgestellt, am Knie eng.</summary>
        static float Breeches(Vector3 p, float side)
        {
            p.x *= side;
            float d = S.SMin(S.Capsule(p, V(0f, 0f, 0f), V(0f, -0.38f, 0f), 0.14f, 0.095f), S.Ellipsoid(p, V(0.05f, -0.15f, 0f), V(0.15f, 0.17f, 0.13f)), 0.06f);
            return d;
        }

        public static Mesh BreechesMesh(float side) => Bake(side < 0f ? "Dir_BreechesL" : "Dir_BreechesR", p => Breeches(p, side), V(0.03f * side, -0.17f, 0f), V(0.42f, 0.66f, 0.34f), 0.024f);

        /// <summary>Generalsstreifen außen an der Hose.</summary>
        public static Mesh StripeMesh(float side) => Bake(side < 0f ? "Dir_StripeL" : "Dir_StripeR", p =>
            Mathf.Max(Breeches(p, side) - 0.008f, Mathf.Max(Mathf.Abs(p.z) - 0.022f, 0.03f - p.x * side)), V(0.12f * side, -0.17f, 0f), V(0.24f, 0.66f, 0.07f), 0.011f);

        /// <summary>Marschstiefel mit Schaft, Kappe und Absatz.</summary>
        public static Mesh BootMesh() => Bake("Dir_Boot", p =>
        {
            float d = S.SMin(S.Capsule(p, V(0f, -0.38f, 0f), V(0f, -0.62f, -0.005f), 0.112f, 0.085f), S.Capsule(p, V(0f, -0.655f, 0.01f), V(0f, -0.665f, 0.17f), 0.085f, 0.092f), 0.05f);
            d = Cut(d, p.y + 0.31f, 0.02f);
            float e = (p.y + 0.57f) / 0.05f;
            d += Mathf.Sin(p.y * 120f) * 0.004f * Mathf.Exp(-e * e);
            return Cut(d, -0.735f - p.y, 0.02f);
        }, V(0f, -0.53f, 0.07f), V(0.27f, 0.48f, 0.42f), 0.018f);
    }
}
