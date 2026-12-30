using System;
using System.Collections.Generic;
using UnityEngine;
using S = PlanErfuellt.EditorTools.SdfMesher;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Formen des Kommissars (D241) als weiche Abstandsfelder: das Gegenteil des Direktors – lang, dürr, eingefallene Wangen,
    /// spitze Schnüffelnase, bodenlanger Ledermantel. Rumpf im Raum von Figure, Kopfteile um den Kopf-Drehpunkt,
    /// Arme und Beine um Schulter und Hüfte.
    /// </summary>
    public static class InspectorModel
    {
        const string Dir = "Assets/_Project/Art/Models/Inspector";
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Bake(string name, S.Field f, Vector3 center, Vector3 size, float cell)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            return Cache[name] = S.Save(S.Build(name, f, new Bounds(center, size), cell, Vector3.zero), $"{Dir}/{name}.asset");
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Cut(float a, float b, float k) => -S.SMin(-a, -b, k);
        static Vector3 MirrorX(Vector3 p) => new Vector3(Mathf.Abs(p.x), p.y, p.z);

        // ---------- Mantel ----------

        static float CoatRadius(float y)
        {
            if (y > 1.5f) return Mathf.Lerp(0.2f, 0.09f, Mathf.InverseLerp(1.5f, 1.74f, y));
            if (y > 1.12f) return Mathf.Lerp(0.155f, 0.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.12f, 1.5f, y)));
            return Mathf.Lerp(0.155f, 0.31f, Mathf.Pow(Mathf.InverseLerp(1.12f, 0.36f, y), 0.8f));
        }

        /// <summary>Ledermantel: schmale Schultern, enge Taille, unten weit mit Falten.</summary>
        public static float Coat(Vector3 p)
        {
            float t = Mathf.InverseLerp(1.05f, 0.36f, p.y);
            float fold = Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9f) * 0.016f * t;
            float d = (new Vector2(p.x, p.z * 1.2f).magnitude - CoatRadius(p.y) - fold) * 0.72f;
            d = Cut(d, Mathf.Abs(p.y - 1.05f) - 0.69f, 0.03f);
            return S.SMin(d, S.Capsule(p, V(-0.2f, 1.585f, 0f), V(0.2f, 1.585f, 0f), 0.082f, 0.082f), 0.06f);
        }

        public static Mesh CoatMesh() => Bake("Insp_Coat", Coat, V(0f, 1.04f, 0f), V(0.78f, 1.5f, 0.72f), 0.021f);
        public static Mesh BeltMesh() => Bake("Insp_Belt", p => Cut(Coat(p) - 0.014f, Mathf.Abs(p.y - 1.12f) - 0.034f, 0.014f), V(0f, 1.12f, 0f), V(0.44f, 0.12f, 0.4f), 0.0115f);

        /// <summary>Knopfleiste, die sich um den Mantel legt.</summary>
        public static Mesh PlacketMesh() => Bake("Insp_Placket", p =>
            Mathf.Max(Cut(Coat(p) - 0.009f, Mathf.Abs(p.x - 0.05f) - 0.01f, 0.01f), Mathf.Max(Mathf.Abs(p.y - 1f) - 0.6f, 0.05f - p.z)), V(0.05f, 1f, 0.17f), V(0.06f, 1.26f, 0.26f), 0.0095f);

        /// <summary>Hochgeschlagener Kragen, hinten hoch, vorn offen: Er versteckt sich halb darin.</summary>
        public static Mesh CollarMesh() => Bake("Insp_Collar", p =>
        {
            float back = Mathf.InverseLerp(0.14f, -0.1f, p.z);
            float d = Mathf.Abs(new Vector2(p.x, p.z * 1.05f).magnitude - Mathf.Lerp(0.115f, 0.165f, Mathf.InverseLerp(1.64f, 1.86f, p.y))) - 0.011f;
            d = Cut(d, Mathf.Max(1.63f - p.y, p.y - Mathf.Lerp(1.72f, 1.86f, back)), 0.012f);
            return Cut(d, 0.05f + (p.y - 1.63f) * 0.35f - Mathf.Abs(p.x) - Mathf.Max(0f, -p.z) * 3f, 0.012f);
        }, V(0f, 1.75f, 0f), V(0.42f, 0.32f, 0.42f), 0.011f);

        /// <summary>Punkt vorn auf dem Mantel und Drehung nach außen.</summary>
        public static Matrix4x4 OnFront(float x, float y, float lift, float scale = 1f)
        {
            var p = V(x, y, 0.6f);
            for (int i = 0; i < 300 && Coat(p) > 0.001f; i++) p.z -= Mathf.Max(Coat(p) * 0.7f, 0.001f);
            const float h = 0.015f;
            var n = V(Coat(p + Vector3.right * h) - Coat(p - Vector3.right * h), Coat(p + Vector3.up * h) - Coat(p - Vector3.up * h), Coat(p + Vector3.forward * h) - Coat(p - Vector3.forward * h)).normalized;
            return Matrix4x4.TRS(p + n * lift, Quaternion.LookRotation(n, Vector3.up), Vector3.one * scale);
        }

        // ---------- Kopf ----------

        /// <summary>Schmaler Schädel mit hohen Wangenknochen, hohlen Wangen, Augenhöhlen und spitzem Kinn.</summary>
        public static Mesh FaceMesh() => Bake("Insp_Face", p =>
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Ellipsoid(p, V(0f, 0.21f, -0.01f), V(0.115f, 0.15f, 0.13f)), S.Capsule(p, V(0f, 0.12f, 0.03f), V(0f, 0.03f, 0.065f), 0.075f, 0.04f), 0.05f);
            d = S.SMin(d, S.Capsule(q, V(0.055f, 0.165f, 0.095f), V(0.1f, 0.18f, 0.04f), 0.024f, 0.022f), 0.025f);
            d = S.SSub(d, S.Sphere(q, V(0.1f, 0.1f, 0.075f), 0.036f), 0.035f);
            d = S.SSub(d, S.Sphere(q, V(0.05f, 0.212f, 0.135f), 0.028f), 0.018f);
            d = S.SMin(d, S.Capsule(q, V(0.012f, 0.248f, 0.115f), V(0.075f, 0.254f, 0.09f), 0.017f, 0.014f), 0.02f);
            return S.SMin(d, S.Capsule(p, V(0f, -0.09f, -0.01f), V(0f, 0.08f, 0f), 0.05f, 0.055f), 0.03f);
        }, V(0f, 0.13f, 0.01f), V(0.32f, 0.54f, 0.36f), 0.0085f);

        /// <summary>Lange spitze Nase mit hängender Spitze, damit schnüffelt er überall herum.</summary>
        public static Mesh NoseMesh() => Bake("Insp_Nose", p =>
        {
            var q = MirrorX(p);
            float d = S.SMin(S.Capsule(p, V(0f, 0.23f, 0.115f), V(0f, 0.18f, 0.21f), 0.016f, 0.021f), S.Capsule(p, V(0f, 0.18f, 0.21f), V(0f, 0.138f, 0.262f), 0.021f, 0.013f), 0.015f);
            d = S.SMin(d, S.Sphere(q, V(0.02f, 0.15f, 0.15f), 0.017f), 0.015f);
            return S.SMin(d, S.Capsule(p, V(0f, 0.2f, 0.12f), V(0f, 0.15f, 0.13f), 0.02f, 0.022f), 0.02f);
        }, V(0f, 0.185f, 0.18f), V(0.11f, 0.17f, 0.23f), 0.0055f);

        /// <summary>Weit abstehendes Lauschohr (side −1 links, +1 rechts).</summary>
        public static Mesh EarMesh(float side) => Bake(side < 0f ? "Insp_EarL" : "Insp_EarR", p =>
        {
            p.x *= side;
            float d = S.Ellipsoid(p, V(0.142f, 0.195f, -0.02f), V(0.04f, 0.062f, 0.022f));
            return S.SSub(d, S.Ellipsoid(p, V(0.147f, 0.198f, 0.004f), V(0.026f, 0.042f, 0.014f)), 0.008f);
        }, V(0.14f * side, 0.195f, -0.015f), V(0.12f, 0.16f, 0.08f), 0.0055f);

        /// <summary>Dünner, spitz gewichster Schnurrbart.</summary>
        public static Mesh MoustacheMesh() => Bake("Insp_Moustache", p =>
        {
            var q = MirrorX(p);
            return S.SMin(S.Capsule(q, V(0.004f, 0.112f, 0.122f), V(0.05f, 0.1f, 0.118f), 0.0105f, 0.009f), S.Capsule(q, V(0.05f, 0.1f, 0.118f), V(0.108f, 0.142f, 0.108f), 0.009f, 0.004f), 0.01f);
        }, V(0f, 0.12f, 0.115f), V(0.26f, 0.09f, 0.06f), 0.0045f);

        // ---------- Arme und Beine ----------

        public static Mesh SleeveMesh() => Bake("Insp_Sleeve", p =>
        {
            float d = S.SMin(S.Capsule(p, Vector3.zero, V(0f, -0.3f, -0.01f), 0.078f, 0.062f), S.Capsule(p, V(0f, -0.3f, -0.01f), V(0f, -0.56f, 0.02f), 0.062f, 0.068f), 0.02f);
            float e = (p.y + 0.3f) / 0.07f;
            return d + Mathf.Sin(p.y * 130f + p.z * 30f) * 0.004f * Mathf.Exp(-e * e);
        }, V(0f, -0.27f, 0f), V(0.2f, 0.76f, 0.2f), 0.0145f);

        /// <summary>Angewinkelter Arm: Ellbogen außen, Unterarm hoch vor das Gesicht (Lupe am Auge).</summary>
        public static Mesh SpySleeveMesh() => Bake("Insp_SpySleeve", p =>
            S.SMin(S.Capsule(p, Vector3.zero, V(0.14f, -0.26f, 0.1f), 0.078f, 0.062f), S.Capsule(p, V(0.14f, -0.26f, 0.1f), V(0.02f, -0.04f, 0.25f), 0.062f, 0.066f), 0.02f)
                + Mathf.Sin(p.y * 130f + p.z * 30f) * 0.002f, V(0.07f, -0.12f, 0.12f), V(0.42f, 0.5f, 0.46f), 0.0145f);

        /// <summary>Knochige Hand im schwarzen Handschuh, lange Finger.</summary>
        public static Mesh HandMesh(float side) => Bake(side < 0f ? "Insp_HandL" : "Insp_HandR", p =>
        {
            p.x *= side;
            float d = S.Ellipsoid(p, V(0f, -0.67f, 0.025f), V(0.026f, 0.052f, 0.042f));
            for (int i = 0; i < 4; i++)
            {
                float z = -0.006f + i * 0.021f, len = i == 0 || i == 3 ? 0.06f : 0.075f;
                var a = V(0f, -0.71f, z);
                var b = a + V(-0.004f, -len * 0.55f, 0f);
                d = S.SMin(d, Mathf.Min(S.Capsule(p, a, b, 0.0115f, 0.0105f), S.Capsule(p, b, b + V(-0.022f, -len * 0.5f, 0f), 0.0105f, 0.0085f)), 0.005f);
            }
            return S.SMin(d, S.Capsule(p, V(-0.005f, -0.665f, 0.055f), V(-0.025f, -0.72f, 0.08f), 0.013f, 0.01f), 0.01f);
        }, V(-0.01f * side, -0.7f, 0.03f), V(0.1f, 0.22f, 0.16f), 0.0058f);

        public static Mesh LegMesh() => Bake("Insp_Leg", p => S.Capsule(p, V(0f, -0.2f, 0f), V(0f, -0.62f, 0f), 0.068f, 0.058f), V(0f, -0.41f, 0f), V(0.18f, 0.6f, 0.18f), 0.016f);

        /// <summary>Schmaler, spitzer Stiefel.</summary>
        public static Mesh BootMesh() => Bake("Insp_Boot", p =>
        {
            float d = S.SMin(S.Capsule(p, V(0f, -0.56f, 0f), V(0f, -0.84f, -0.01f), 0.076f, 0.055f), S.Capsule(p, V(0f, -0.875f, 0f), V(0f, -0.9f, 0.2f), 0.056f, 0.028f), 0.04f);
            return Cut(Cut(d, p.y + 0.55f, 0.012f), -0.93f - p.y, 0.012f);
        }, V(0f, -0.74f, 0.07f), V(0.2f, 0.44f, 0.4f), 0.0125f);
    }
}
