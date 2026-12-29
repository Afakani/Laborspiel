using UnityEngine;
using L = PlanErfuellt.EditorTools.LookDevMaterials;
using M = PlanErfuellt.EditorTools.LabMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Baut den lustig-ernsten 3D-Direktor / Sowjet-Diktator oben auf dem Laufsteg und im Büro (D176/D183/D185):
    /// Große sowjetische Schirmmütze mit rotem Band und Goldstern, strammer Uniform-Mantel mit goldener Knopfleiste,
    /// Orden und Epauletten, runder Bauch, grimmige Augenbrauen, schmale Brille mit ernsten Augen, buschiger
    /// Diktator-Schnauzbart, beweglicher Mund, pulsierende Wut-Ader und Dampf aus den Ohren.
    /// </summary>
    public static class LookDevUpperDirector
    {
        public static void Build(Transform systems)
        {
            var old = systems.Find("UpperDirector");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("UpperDirector").transform;
            root.SetParent(systems, false);
            root.position = new Vector3(-5.5f, 3.63f, 4.0f);
            root.rotation = Quaternion.Euler(0f, 180f, 0f);
            root.localScale = Vector3.one * 1.18f;
            Figure(root, false);
        }

        /// <summary>Teile der Puppe, die nur zum lebenden Direktor gehören (der Schnauzbart bleibt).</summary>
        static readonly string[] LivingParts = { "Nose", "DoubleChin", "Bridge", "GlassRim", "Lens", "Pupil", "Eyelid", "BrowL", "BrowR", "Mouth", "AngerVein", "AngerSteam", "EarL", "EarR" };

        /// <summary>Schneiderpuppe in voller Uniform für die Umkleide (D230): Holzkopf ohne Gesicht, aber mit Schnauzbart.</summary>
        public static void Dummy(Transform root) => Figure(root, true);

        static void Figure(Transform root, bool dummy)
        {
            var uniform = BlockoutKit.Mat("LD_DirUniform", M.Hex("#36402B"), 0f, 0.24f);
            var coatDark = BlockoutKit.Mat("LD_DirCoatDark", M.Hex("#242B1E"), 0f, 0.22f);
            var capGreen = BlockoutKit.Mat("LD_DirCapGreen", M.Hex("#2F3A26"), 0f, 0.28f);
            var pants = BlockoutKit.Mat("LD_DirPants", M.Hex("#1E221A"), 0f, 0.18f);
            var face = dummy ? L.Wood : BlockoutKit.Mat("LD_DirFace", M.Hex("#ECC298"), 0f, 0.28f);
            var hair = BlockoutKit.Mat("LD_DirHairDark", M.Hex("#47443F"), 0f, 0.2f);
            var pupil = BlockoutKit.Mat("LD_DirPupil", M.Hex("#111111"), 0f, 0.7f);
            var lensMat = BlockoutKit.Mat("LD_DirLens", M.Hex("#EEF3F8"), 0f, 0.85f);
            var mouthDark = BlockoutKit.Mat("LD_DirMouthDark", M.Hex("#4A0D0D"), 0f, 0.2f);
            var veinMat = BlockoutKit.Emissive("LD_DirVein", M.Hex("#E01818"), 1.3f, false);

            var body = BlockoutKit.Group(root, "Body", Vector3.zero);

            // Beine & schwarze Marschstiefel
            var legL = BlockoutKit.Group(body, "LegL", new Vector3(-0.19f, 0.74f, 0f));
            LookDevKit.Cyl(legL, "Thigh", new Vector3(0f, -0.22f, 0f), 0.125f, 0.44f, pants, null, false, 12);
            LookDevKit.Cyl(legL, "Boot", new Vector3(0f, -0.56f, 0f), 0.12f, 0.34f, L.Rubber, null, false, 12);
            LookDevKit.Box(legL, "Foot", new Vector3(0f, -0.69f, 0.08f), new Vector3(0.21f, 0.1f, 0.32f), L.Rubber, null, false);

            var legR = BlockoutKit.Group(body, "LegR", new Vector3(0.19f, 0.74f, 0f));
            LookDevKit.Cyl(legR, "Thigh", new Vector3(0f, -0.22f, 0f), 0.125f, 0.44f, pants, null, false, 12);
            LookDevKit.Cyl(legR, "Boot", new Vector3(0f, -0.56f, 0f), 0.12f, 0.34f, L.Rubber, null, false, 12);
            LookDevKit.Box(legR, "Foot", new Vector3(0f, -0.69f, 0.08f), new Vector3(0.21f, 0.1f, 0.32f), L.Rubber, null, false);

            // Stattlicher, stolzer Uniform-Mantel mit rundem Bauch & langem Mantelrock
            var belly = BlockoutKit.Sphere(body, "Belly", new Vector3(0f, 1.12f, 0.08f), 0.46f, uniform, false);
            belly.transform.localScale = new Vector3(0.94f, 0.90f, 0.86f);
            LookDevKit.Cyl(body, "Chest", new Vector3(0f, 1.38f, 0.02f), 0.43f, 0.48f, uniform, null, false, 16);
            LookDevKit.Cyl(body, "CoatSkirt", new Vector3(0f, 0.76f, 0.02f), 0.44f, 0.32f, coatDark, null, false, 16);

            // Breiter Gürtel + Messingschnalle
            LookDevKit.Cyl(body, "Belt", new Vector3(0f, 0.90f, 0.05f), 0.46f, 0.10f, L.Rubber, null, false, 18);
            LookDevKit.Box(body, "Buckle", new Vector3(0f, 0.90f, 0.50f), new Vector3(0.16f, 0.11f, 0.04f), L.Brass, null, false);

            // Strammer Stehkragen mit roten Kragenspiegeln, Hemd, Krawatte, Doppel-Knopfleiste & Orden
            LookDevKit.Cyl(body, "Collar", new Vector3(0f, 1.63f, 0.03f), 0.25f, 0.09f, coatDark, null, false, 16);
            foreach (float cx in new[] { -0.14f, 0.14f })
                LookDevKit.Box(body, "CollarTab", new Vector3(cx, 1.63f, 0.25f), new Vector3(0.10f, 0.05f, 0.03f), L.RedPaint, new Vector3(0f, cx * -90f, 0f), false);
            LookDevKit.Box(body, "Shirt", new Vector3(0f, 1.52f, 0.39f), new Vector3(0.18f, 0.17f, 0.12f), lensMat, null, false);
            LookDevKit.Box(body, "Tie", new Vector3(0f, 1.42f, 0.46f), new Vector3(0.075f, 0.25f, 0.03f), L.RedPaint, null, false);
            for (int row = 0; row < 3; row++)
            foreach (float bx in new[] { -0.11f, 0.11f })
                LookDevKit.Cyl(body, $"Btn_{row}", new Vector3(bx, 1.32f - row * 0.13f, 0.47f + (row == 1 ? 0.03f : 0f)),
                    0.022f, 0.018f, L.Brass, new Vector3(90f, 0f, 0f), false, 8);
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 4; i++)
            {
                var mat = (i + row) % 2 == 0 ? L.Brass : L.RedPaint;
                LookDevKit.Cyl(body, $"Medal_{row}_{i}", new Vector3(-0.15f - i * 0.065f, 1.47f - row * 0.075f, 0.42f - i * 0.02f),
                    0.026f, 0.02f, mat, new Vector3(90f, 0f, 0f), false, 8);
            }

            // Große gold-rote Offiziers-Epauletten
            foreach (float sx in new[] { -0.45f, 0.45f })
            {
                LookDevKit.Box(body, "Epaulette", new Vector3(sx, 1.62f, 0.02f), new Vector3(0.22f, 0.055f, 0.15f), L.RedPaint, null, false);
                LookDevKit.Box(body, "EpauletteTrim", new Vector3(sx, 1.65f, 0.02f), new Vector3(0.18f, 0.018f, 0.11f), L.Brass, null, false);
            }

            // Kräftige Arme mit abgerundeten Schultern & roten Manschetten
            var armL = BlockoutKit.Group(body, "ArmL", new Vector3(-0.53f, 1.54f, 0.02f));
            BlockoutKit.Sphere(armL, "Shoulder", Vector3.zero, 0.125f, uniform, false);
            LookDevKit.Cyl(armL, "Sleeve", new Vector3(0f, -0.28f, 0f), 0.115f, 0.56f, uniform, null, false, 12);
            LookDevKit.Cyl(armL, "Cuff", new Vector3(0f, -0.54f, 0f), 0.12f, 0.07f, L.RedPaint, null, false, 12);
            var handL = BlockoutKit.Sphere(armL, "Hand", new Vector3(0f, -0.62f, 0f), 0.092f, face, false);

            var armR = BlockoutKit.Group(body, "ArmR", new Vector3(0.53f, 1.54f, 0.02f));
            BlockoutKit.Sphere(armR, "Shoulder", Vector3.zero, 0.125f, uniform, false);
            LookDevKit.Cyl(armR, "Sleeve", new Vector3(0f, -0.28f, 0f), 0.115f, 0.56f, uniform, null, false, 12);
            LookDevKit.Cyl(armR, "Cuff", new Vector3(0f, -0.54f, 0f), 0.12f, 0.07f, L.RedPaint, null, false, 12);
            var handR = BlockoutKit.Sphere(armR, "Hand", new Vector3(0f, -0.62f, 0f), 0.092f, face, false);

            // Kopf: markantes, lustig-ernstes Diktator-Gesicht mit großer sowjetischer Schirmmütze
            var head = BlockoutKit.Group(body, "Head", new Vector3(0f, 1.84f, 0.04f));
            var faceGo = BlockoutKit.Sphere(head, "Face", Vector3.zero, 0.27f, face, false);
            faceGo.transform.localScale = new Vector3(0.55f, 0.56f, 0.52f);
            var chinGo = BlockoutKit.Sphere(head, "DoubleChin", new Vector3(0f, -0.19f, 0.06f), 0.18f, face, false);
            chinGo.transform.localScale = new Vector3(0.42f, 0.22f, 0.34f);
            var noseGo = BlockoutKit.Sphere(head, "Nose", new Vector3(0f, -0.02f, 0.26f), 0.058f, face, false);
            var earL = BlockoutKit.Sphere(head, "EarL", new Vector3(-0.265f, -0.01f, 0f), 0.058f, face, false);
            var earR = BlockoutKit.Sphere(head, "EarR", new Vector3(0.265f, -0.01f, 0f), 0.058f, face, false);

            // Große sowjetische Schirmmütze (Teller, rotes Band, schwarzer Schirm, Goldstern & Kordel)
            var cap = BlockoutKit.Group(head, "OfficerCap", new Vector3(0f, 0.19f, 0.01f));
            cap.localEulerAngles = new Vector3(-8f, 0f, 0f);
            LookDevKit.Cyl(cap, "CapBand", new Vector3(0f, 0.02f, 0f), 0.265f, 0.085f, L.RedPaint, null, false, 18);
            LookDevKit.Cyl(cap, "CapCrown", new Vector3(0f, 0.11f, -0.01f), 0.34f, 0.11f, capGreen, null, false, 18);
            LookDevKit.Cyl(cap, "CapPiping", new Vector3(0f, 0.165f, -0.01f), 0.345f, 0.016f, L.RedPaint, null, false, 18);
            LookDevKit.Box(cap, "CapVisor", new Vector3(0f, -0.025f, 0.25f), new Vector3(0.32f, 0.024f, 0.18f), L.Rubber, new Vector3(14f, 0f, 0f), false);
            LookDevKit.Box(cap, "CapCord", new Vector3(0f, -0.005f, 0.26f), new Vector3(0.28f, 0.018f, 0.02f), L.Brass, null, false);
            LookDevKit.Box(cap, "CapStar", new Vector3(0f, 0.075f, 0.28f), new Vector3(0.08f, 0.08f, 0.025f), L.Brass, new Vector3(0f, 0f, 45f), false);

            // Mächtiger, buschiger Diktator-Schnauzbart (dunkelgrau, ernst nach unten geschwungen)
            LookDevKit.Box(head, "MustacheCenter", new Vector3(0f, -0.075f, 0.255f), new Vector3(0.12f, 0.055f, 0.05f), hair, null, false);
            LookDevKit.Box(head, "MustacheL", new Vector3(-0.085f, -0.09f, 0.245f), new Vector3(0.13f, 0.052f, 0.048f), hair, new Vector3(0f, -12f, 18f), false);
            LookDevKit.Box(head, "MustacheR", new Vector3(0.085f, -0.09f, 0.245f), new Vector3(0.13f, 0.052f, 0.048f), hair, new Vector3(0f, 12f, -18f), false);

            // Schmale, ernste Autoritäts-Brille + zusammengekniffene Augen mit oberen Lidern
            LookDevKit.Box(head, "Bridge", new Vector3(0f, 0.045f, 0.255f), new Vector3(0.06f, 0.018f, 0.02f), L.SteelDark, null, false);
            foreach (float ex in new[] { -0.095f, 0.095f })
            {
                LookDevKit.Box(head, "GlassRim", new Vector3(ex, 0.042f, 0.252f), new Vector3(0.125f, 0.078f, 0.022f), L.SteelDark, null, false);
                LookDevKit.Box(head, "Lens", new Vector3(ex, 0.042f, 0.258f), new Vector3(0.105f, 0.058f, 0.014f), lensMat, null, false);
                LookDevKit.Cyl(head, "Pupil", new Vector3(ex, 0.034f, 0.266f), 0.019f, 0.01f, pupil, new Vector3(90f, 0f, 0f), false, 10);
                // Halbes Oberlid für strengen, wachsamen Blick
                LookDevKit.Box(head, "Eyelid", new Vector3(ex, 0.063f, 0.264f), new Vector3(0.108f, 0.022f, 0.015f), face, null, false);
            }

            // Dicke, tief sitzende grimmige Augenbrauen (kippen bei Wut extrem steil nach innen)
            var browL = BlockoutKit.Group(head, "BrowL", new Vector3(-0.095f, 0.105f, 0.262f));
            LookDevKit.Box(browL, "Bar", Vector3.zero, new Vector3(0.135f, 0.04f, 0.04f), hair, null, false);
            var browR = BlockoutKit.Group(head, "BrowR", new Vector3(0.095f, 0.105f, 0.262f));
            LookDevKit.Box(browR, "Bar", Vector3.zero, new Vector3(0.135f, 0.04f, 0.04f), hair, null, false);

            // Strenger Mund (schmal im Normalzustand, reißt beim Knurren/Brüllen weit auf)
            var mouth = BlockoutKit.Group(head, "Mouth", new Vector3(0f, -0.145f, 0.245f));
            LookDevKit.Box(mouth, "Open", Vector3.zero, new Vector3(0.12f, 0.028f, 0.03f), mouthDark, null, false);

            // Pulsierende rote Wut-Ader an der Schläfe (sichtbar ab Wut > 35 %)
            var vein = BlockoutKit.Group(head, "AngerVein", new Vector3(0.145f, 0.125f, 0.23f));
            LookDevKit.Box(vein, "V1", Vector3.zero, new Vector3(0.055f, 0.016f, 0.015f), veinMat, new Vector3(0f, 0f, 45f), false);
            LookDevKit.Box(vein, "V2", Vector3.zero, new Vector3(0.055f, 0.016f, 0.015f), veinMat, new Vector3(0f, 0f, -45f), false);
            vein.gameObject.SetActive(false);

            // Dampf aus den Ohren bei hoher Wut
            var steam = LookDevChamberFx.Emitter(head, "AngerSteam", new Vector3(0f, 0.02f, 0f), L.Steam,
                new Color(1f, 0.92f, 0.9f, 0.7f), 0.7f, 1.2f, 0.45f, 0.95f, 0.1f, 0.24f, 0.15f, ParticleSystemShapeType.Box, new Vector3(0.6f, 0.05f, 0.05f), 0f);

            Outfit(root, uniform, coatDark, capGreen, pants);
            if (dummy)
            {
                foreach (var t in head.GetComponentsInChildren<Transform>(true))
                    if (t != null && System.Array.IndexOf(LivingParts, t.name) >= 0) Object.DestroyImmediate(t.gameObject);
                return;
            }

            var skinRenderers = new[]
            {
                faceGo.GetComponent<Renderer>(), chinGo.GetComponent<Renderer>(), noseGo.GetComponent<Renderer>(),
                earL.GetComponent<Renderer>(), earR.GetComponent<Renderer>(),
                handL.GetComponent<Renderer>(), handR.GetComponent<Renderer>()
            };

            root.gameObject.AddComponent<UpperDirectorController>().Setup(
                body, head, armL, armR, legL, legR, browL, browR, mouth, vein.gameObject, steam, skinRenderers);
            root.gameObject.AddComponent<DirectorPoke>();
        }

        /// <summary>Ordnet alle Stoffteile über ihr Material den Kleidungsstücken zu (sideRooms.wardrobe).</summary>
        static void Outfit(Transform root, Material uniform, Material coatDark, Material cap, Material pants)
        {
            var pieces = new System.Collections.Generic.List<DirectorOutfit.Piece>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                string part = m == uniform || m == coatDark ? "coat" : m == cap ? "cap" : m == pants ? "pants" : m == L.RedPaint ? "trim" : null;
                if (part != null) pieces.Add(new DirectorOutfit.Piece { part = part, shade = m == coatDark ? 0.68f : 1f, renderer = r, original = m });
            }
            root.gameObject.AddComponent<DirectorOutfit>().Setup(uniform, pieces.ToArray());
        }
    }
}
