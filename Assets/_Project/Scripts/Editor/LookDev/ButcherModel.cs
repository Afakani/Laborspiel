using System.Collections.Generic;
using UnityEngine;
using S = PlanErfuellt.EditorTools.SdfMesher;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Formen des Schlächters (D256, D258) als weiche Abstandsfelder: ein Stasi-Mann wie aus der Verhaftung, aber größer und breiter.
    /// Langer Ledermantel, Schlachterschürze, hoher Kragen, eingefallenes Gesicht. Blick +Z. Oberarm, Unterarm und Faust sind
    /// einzelne Teile (entlang +Z), ButcherRoom setzt sie an den Axtstiel.
    /// </summary>
    public static class ButcherModel
    {
        const string Dir = "Assets/_Project/Art/Models/Butcher";
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Bake(string name, S.Field f, Vector3 center, Vector3 size, float cell)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            return Cache[name] = S.Save(S.Build(name, f, new Bounds(center, size), cell, Vector3.zero), $"{Dir}/{name}.asset");
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Cut(float a, float b, float k) => -S.SMin(-a, -b, k);
        static Vector3 MirrorX(Vector3 p) => new Vector3(Mathf.Abs(p.x), p.y, p.z);

        // ---------- Rumpf ----------

        /// <summary>Breite Brust, schmale Hüfte, hochgezogene Schultern.</summary>
        static float Torso(Vector3 p)
        {
            float d = S.SMin(S.Ellipsoid(p, V(0f, 1.4f, 0.02f), V(0.4f, 0.28f, 0.27f)), S.Ellipsoid(p, V(0f, 1.05f, 0.01f), V(0.29f, 0.3f, 0.21f)), 0.1f);
            d = S.SMin(d, S.Capsule(p, V(-0.35f, 1.55f, 0f), V(0.35f, 1.55f, 0f), 0.14f, 0.14f), 0.08f);
            d = S.SMin(d, S.Ellipsoid(p, V(0f, 1.62f, -0.06f), V(0.24f, 0.16f, 0.17f)), 0.08f);
            return S.SMin(d, S.Ellipsoid(p, V(0f, 0.84f, 0f), V(0.29f, 0.18f, 0.22f)), 0.08f);
        }

        /// <summary>Ledermantel bis über die Stiefel: enge Taille, unten weit mit schweren Falten.</summary>
        static float Coat(Vector3 p)
        {
            float a = Mathf.Atan2(p.x, p.z);
            float down = Mathf.InverseLerp(1.02f, 0.26f, p.y);
            float fold = (Mathf.Sin(a * 8f + 0.5f) * 0.014f + Mathf.Sin(a * 13f) * 0.006f) * down;
            float skirt = (new Vector2(p.x * 0.88f, p.z * 1.14f).magnitude - Mathf.Lerp(0.235f, 0.37f, down) - fold) * 0.8f;
            skirt = Cut(skirt, Mathf.Max(0.26f - p.y, p.y - 1.06f), 0.02f);
            return S.SMin(Torso(p), skirt, 0.05f) - 0.012f;
        }

        public static Mesh CoatMesh() => Bake("But_Coat", Coat, V(0f, 1.02f, 0f), V(1.14f, 1.66f, 0.9f), 0.025f);

        /// <summary>Hochgeschlagener Mantelkragen, hinten bis zum Ohr, vorn offen.</summary>
        public static Mesh CollarMesh() => Bake("But_Collar", p =>
        {
            float a = Mathf.Abs(Mathf.Atan2(p.x, p.z));
            float t = Mathf.InverseLerp(1.6f, 1.88f, p.y);
            float top = Mathf.Lerp(1.76f, 1.9f, Mathf.InverseLerp(0.5f, 2.2f, a));
            float shell = Mathf.Abs(new Vector2(p.x, p.z + 0.01f).magnitude - Mathf.Lerp(0.165f, 0.215f, t * t)) - 0.013f;
            float open = (Mathf.Lerp(0.12f, 0.75f, t) - a) * 0.17f;
            return Cut(shell, Mathf.Max(Mathf.Max(p.y - top, 1.58f - p.y), open), 0.02f);
        }, V(0f, 1.74f, 0f), V(0.52f, 0.42f, 0.52f), 0.0105f);

        static float ApronBase(Vector3 p) => Coat(p) - 0.016f;

        /// <summary>Lederschürze mit schmalem Latz, hängt bis unter die Knie.</summary>
        public static Mesh ApronMesh() => Bake("But_Apron", p =>
        {
            float half = Mathf.Lerp(0.31f, 0.18f, Mathf.InverseLerp(1.15f, 1.45f, p.y));
            float fold = Mathf.Sin(p.x * 34f) * 0.01f * Mathf.InverseLerp(0.95f, 0.45f, p.y);
            float bib = Cut(Cut(ApronBase(p) - fold, Mathf.Max(Mathf.Abs(p.x) - half, 0.1f - p.z), 0.02f), Mathf.Max(0.3f + Mathf.Sin(p.x * 23f) * 0.025f - p.y, p.y - 1.5f), 0.02f);
            // Träger über die Schultern
            float strap = Cut(ApronBase(p), Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - 0.15f) - 0.022f, Mathf.Max(1.44f - p.y, -p.z)), 0.008f);
            return Mathf.Min(bib, strap);
        }, V(0f, 1.02f, 0.22f), V(0.7f, 1.56f, 0.54f), 0.021f);

        /// <summary>Alte, dunkle Flecken auf der Schürze.</summary>
        public static Mesh StainMesh() => Bake("But_Stain", p =>
        {
            float n = Mathf.PerlinNoise(p.x * 9f + 3.1f, p.y * 5f + 7.7f) * 0.65f + Mathf.PerlinNoise(p.x * 27f, p.y * 13f + 1.3f) * 0.35f;
            float patch = (0.6f - n) * 0.12f + Mathf.Abs(p.y - 0.85f) * 0.03f;
            float half = Mathf.Lerp(0.27f, 0.14f, Mathf.InverseLerp(1.15f, 1.45f, p.y));
            return Cut(ApronBase(p) - Mathf.Sin(p.x * 34f) * 0.01f * Mathf.InverseLerp(0.95f, 0.45f, p.y) - 0.005f, Mathf.Max(patch, Mathf.Max(Mathf.Abs(p.x) - half, Mathf.Max(0.36f - p.y, p.y - 1.44f))), 0.004f);
        }, V(0f, 0.9f, 0.26f), V(0.62f, 1.16f, 0.48f), 0.0165f);

        /// <summary>Breiter Ledergürtel über der Schürze.</summary>
        public static Mesh BeltMesh() => Bake("But_Belt", p => Cut(ApronBase(p) - 0.016f, Mathf.Abs(p.y - 1.0f) - 0.05f, 0.012f),
            V(0f, 1f, 0.02f), V(0.86f, 0.18f, 0.84f), 0.0165f);

        /// <summary>Punkt vorn auf der Schürze.</summary>
        public static Vector3 OnApron(float x, float y, float lift)
        {
            var p = V(x, y, 0.6f);
            for (int i = 0; i < 300 && ApronBase(p) > 0.001f; i++) p.z -= Mathf.Max(ApronBase(p) * 0.6f, 0.001f);
            return p + Vector3.forward * lift;
        }

        /// <summary>Beine in dunkler Hose.</summary>
        public static Mesh LegsMesh() => Bake("But_Legs", p =>
        {
            var q = MirrorX(p);
            return S.SMin(S.Capsule(q, V(0.15f, 0.84f, 0f), V(0.18f, 0.55f, 0f), 0.15f, 0.15f), S.Capsule(q, V(0.18f, 0.55f, 0f), V(0.18f, 0.38f, 0f), 0.15f, 0.1f), 0.03f);
        }, V(0f, 0.63f, 0f), V(0.78f, 0.8f, 0.4f), 0.024f);

        public static Mesh BootsMesh() => Bake("But_Boots", p =>
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Capsule(q, V(0.18f, 0.42f, 0f), V(0.18f, 0.1f, 0f), 0.115f, 0.095f), S.Capsule(q, V(0.18f, 0.08f, 0f), V(0.21f, 0.07f, 0.2f), 0.095f, 0.09f), 0.04f);
            return Cut(Cut(d, q.y - 0.43f, 0.015f), -q.y, 0.015f);
        }, V(0f, 0.22f, 0.08f), V(0.7f, 0.5f, 0.52f), 0.019f);

        // ---------- Kopf (Drehpunkt am Hals) ----------

        /// <summary>Fahler, ausgezehrter Schädel: Brauenwulst, tiefe Augenhöhlen, hohle Wangen, langes Kinn, schmale Nase.</summary>
        static float Face(Vector3 p)
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Ellipsoid(p, V(0f, 0.225f, -0.01f), V(0.118f, 0.15f, 0.14f)), S.Capsule(p, V(0f, 0.1f, 0.05f), V(0f, 0.05f, 0.075f), 0.072f, 0.048f), 0.06f);
            d = S.SMin(d, S.Capsule(p, V(0f, 0.1f, -0.02f), V(0f, -0.08f, -0.03f), 0.07f, 0.075f), 0.03f);
            d = S.SMin(d, S.Sphere(q, V(0.078f, 0.165f, 0.072f), 0.028f), 0.025f);
            d = S.SMin(d, S.Capsule(q, V(0.015f, 0.235f, 0.122f), V(0.085f, 0.248f, 0.085f), 0.02f, 0.016f), 0.018f);
            d = S.SSub(d, S.Ellipsoid(q, V(0.046f, 0.2f, 0.138f), V(0.034f, 0.026f, 0.04f)), 0.014f);
            d = S.SSub(d, S.Ellipsoid(q, V(0.09f, 0.108f, 0.075f), V(0.03f, 0.045f, 0.035f)), 0.02f);
            d = S.SMin(d, S.Capsule(p, V(0f, 0.222f, 0.122f), V(0f, 0.145f, 0.158f), 0.011f, 0.017f), 0.014f);
            d = S.SSub(d, S.Capsule(q, V(0f, 0.094f, 0.13f), V(0.042f, 0.086f, 0.108f), 0.005f, 0.003f), 0.006f);
            return S.SMin(d, S.Ellipsoid(q, V(0.118f, 0.175f, -0.01f), V(0.014f, 0.036f, 0.024f)), 0.01f);
        }

        public static Mesh FaceMesh() => Bake("But_Face", Face, V(0f, 0.13f, 0.01f), V(0.34f, 0.56f, 0.44f), 0.0085f);

        /// <summary>Schwarzer Schatten der Mütze über der Augenpartie, läuft an den Seiten in die hohlen Wangen.</summary>
        public static Mesh ShadeMesh() => Bake("But_Shade", p =>
        {
            float x = Mathf.Abs(p.x);
            float edge = Mathf.Lerp(0.172f, 0.035f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.052f, 0.086f, x))) + Mathf.Sin(p.x * 70f) * 0.003f;
            return Cut(Face(p) - 0.0035f, Mathf.Max(edge - p.y, -0.03f - p.z), 0.006f);
        }, V(0f, 0.2f, 0.06f), V(0.32f, 0.42f, 0.3f), 0.0065f);

        /// <summary>Mund als gerader, kalter Strich.</summary>
        public static Mesh MouthMesh() => Bake("But_Mouth", p =>
            Cut(Face(p) - 0.0025f, Mathf.Max(Mathf.Max(Mathf.Abs(p.y - 0.09f + p.x * 0.05f) - 0.0022f, Mathf.Abs(p.x) - 0.036f), 0.05f - p.z), 0.002f), V(0f, 0.085f, 0.11f), V(0.13f, 0.06f, 0.1f), 0.0035f);

        // ---------- Arme (je entlang +Z, Ursprung am oberen Gelenk) ----------

        public const float ArmLength = 0.4f;

        /// <summary>Oberarm im Mantelärmel.</summary>
        public static Mesh UpperArmMesh() => Bake("But_UpperArm", p =>
            S.SMin(S.Capsule(p, Vector3.zero, V(0f, 0f, ArmLength), 0.15f, 0.108f), S.Ellipsoid(p, V(0f, 0.03f, 0.18f), V(0.135f, 0.14f, 0.16f)), 0.05f),
            V(0f, 0f, 0.19f), V(0.36f, 0.38f, 0.74f), 0.02f);

        /// <summary>Unterarm im Mantelärmel.</summary>
        public static Mesh ForearmMesh() => Bake("But_Forearm", p =>
            S.SMin(S.Capsule(p, Vector3.zero, V(0f, 0f, ArmLength), 0.088f, 0.052f), S.Ellipsoid(p, V(0f, 0.018f, 0.13f), V(0.1f, 0.095f, 0.15f)), 0.04f),
            V(0f, 0f, 0.19f), V(0.28f, 0.28f, 0.66f), 0.016f);

        /// <summary>Stulpe des langen Gummihandschuhs.</summary>
        public static Mesh CuffMesh() => Bake("But_Cuff", p =>
            Cut(S.Capsule(p, V(0f, 0f, 0.1f), V(0f, 0f, ArmLength), 0.118f, 0.068f), Mathf.Abs(p.z - 0.3f) - 0.1f, 0.012f), V(0f, 0f, 0.3f), V(0.3f, 0.3f, 0.26f), 0.015f);

        /// <summary>Faust im Lederhandschuh, der Stiel läuft entlang Z hindurch.</summary>
        public static Mesh FistMesh() => Bake("But_Fist", p =>
        {
            float d = S.Ellipsoid(p, Vector3.zero, V(0.078f, 0.074f, 0.082f));
            for (int i = 0; i < 4; i++) d = S.SMin(d, S.Capsule(p, V(-0.05f, 0.05f, -0.06f + i * 0.04f), V(0.05f, 0.056f, -0.06f + i * 0.04f), 0.025f, 0.025f), 0.01f);
            return d;
        }, Vector3.zero, V(0.24f, 0.24f, 0.24f), 0.0125f);

        // ---------- Axt (Stiel entlang +Z) ----------

        const float HeadZ = 1.5f;

        /// <summary>Riesiges schwarzes Axtblatt, ausgestellt wie bei einer Henkersaxt; Schneide zeigt nach −Y.</summary>
        static float Blade(Vector3 p)
        {
            float z = p.z - HeadZ, y = -p.y;
            float d = new Vector2(y - 0.02f, z * 0.92f).magnitude - 0.5f;
            d = Mathf.Max(d, 0.02f - y);
            d = -Mathf.Min(-d, new Vector2(y - 0.1f, Mathf.Abs(z) - 0.47f).magnitude - 0.33f);
            float thick = Mathf.Lerp(0.045f, 0.006f, Mathf.InverseLerp(0.05f, 0.5f, y));
            return Mathf.Max(d, Mathf.Abs(p.x) - thick);
        }

        public static Mesh BladeMesh() => Bake("But_Blade", p =>
        {
            float block = Mathf.Max(Mathf.Abs(p.x) - 0.05f, Mathf.Max(Mathf.Abs(p.y + 0.02f) - 0.1f, Mathf.Abs(p.z - HeadZ) - 0.085f));
            float spike = S.Capsule(p, V(0f, 0.06f, HeadZ), V(0f, 0.27f, HeadZ), 0.045f, 0.006f);
            return Mathf.Min(S.SMin(Blade(p), block, 0.02f), spike);
        }, V(0f, -0.13f, HeadZ), V(0.16f, 0.9f, 1.16f), 0.013f);

        /// <summary>Blank geschliffene Schneide.</summary>
        public static Mesh EdgeMesh() => Bake("But_Edge", p =>
            Mathf.Max(Blade(p) - 0.005f, 0.455f - new Vector2(-p.y - 0.02f, (p.z - HeadZ) * 0.92f).magnitude), V(0f, -0.3f, HeadZ), V(0.08f, 0.6f, 1.16f), 0.011f);
    }
}
