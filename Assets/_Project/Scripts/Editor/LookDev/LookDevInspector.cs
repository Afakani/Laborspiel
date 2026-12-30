using TMPro;
using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Kommissar (GDD 9, neu modelliert in D241): dürr, bodenlanger Ledermantel, zu große Mütze, Monokel mit Riesenauge, Lupe und
    /// eine Mängelliste, die bis zum Boden reicht. Darüber Schild „KOMMISSAR“ und Verdachtsbalken. Blickrichtung +Z; Beine und Arme an Gelenk-Pivots.
    /// </summary>
    public static class LookDevInspector
    {
        public static Inspector Build(Transform parent)
        {
            var root = BlockoutKit.Group(parent, "Inspector", Vector3.zero);
            var leatherCoat = BlockoutKit.Mat("LD_KomCoat", LabMaterials.Hex("#24211F"), 0f, 0.62f);
            var trousers = BlockoutKit.Mat("LD_KomTrousers", LabMaterials.Hex("#2C3134"), 0f, 0.2f);
            var skin = BlockoutKit.Mat("LD_KomSkin", LabMaterials.Hex("#D9C3A4"), 0f, 0.38f);
            var black = BlockoutKit.Mat("LD_InspBlack", LabMaterials.Hex("#1B1B1B"), 0f, 0.55f);
            var red = BlockoutKit.Mat("LD_InspRed", LabMaterials.Hex("#D01A1A"), 0f, 0.3f);
            var cloth = BlockoutKit.Mat("LD_KomCloth", LabMaterials.Hex("#59636B"), 0f, 0.22f);
            var leather = BlockoutKit.Mat("LD_InspLeather", LabMaterials.Hex("#3B2416"), 0f, 0.5f);
            var hair = BlockoutKit.Mat("LD_KomHair", LabMaterials.Hex("#1D1815"), 0f, 0.6f);
            var gold = BlockoutKit.Mat("LD_DirGold", LabMaterials.Hex("#D8A437"), 0.55f, 0.62f);
            var white = BlockoutKit.Mat("LD_DirLens", LabMaterials.Hex("#EEF3F8"), 0f, 0.85f);
            var pupil = BlockoutKit.Mat("LD_DirPupil", LabMaterials.Hex("#111111"), 0f, 0.7f);
            var paper = BlockoutKit.Mat("LD_KomPaper", LabMaterials.Hex("#E9DFC4"), 0f, 0.1f);
            var ink = BlockoutKit.Mat("LD_KomInk", LabMaterials.Hex("#4A463E"), 0f, 0.1f);
            var lens = BlockoutKit.Transparent("LD_KomLens", new Color(0.8f, 0.93f, 1f, 0.22f), 0.95f);
            var bottleGlass = BlockoutKit.Transparent("LD_InspBottle", new Color(0.75f, 0.9f, 0.8f, 0.55f), 0.9f);
            GameObject Part(Transform p, string name, Mesh mesh, Material mat, Vector3? pos = null, Vector3? euler = null, float scale = 1f)
            {
                var go = LookDevKit.Obj(p, name, mesh, pos ?? Vector3.zero, mat, euler, false);
                go.transform.localScale = Vector3.one * scale;
                return go;
            }

            var figure = BlockoutKit.Group(root, "Figure", Vector3.zero);

            // Dürre Beine mit spitzen Stiefeln, sie schauen nur unten aus dem Mantel
            Transform Leg(string name, float x)
            {
                var p = BlockoutKit.Group(figure, name, new Vector3(x, 0.93f, 0f));
                Part(p, "Trouser", InspectorModel.LegMesh(), trousers);
                Part(p, "Boot", InspectorModel.BootMesh(), black);
                return p;
            }
            var legL = Leg("LegL", -0.1f);
            var legR = Leg("LegR", 0.1f);

            // Bodenlanger Ledermantel mit hochgeschlagenem Kragen, Koppel, Knopfleiste
            Part(figure, "Coat", InspectorModel.CoatMesh(), leatherCoat);
            Part(figure, "Belt", InspectorModel.BeltMesh(), leather);
            Part(figure, "Placket", InspectorModel.PlacketMesh(), black);
            Part(figure, "Collar", InspectorModel.CollarMesh(), leatherCoat);
            var golds = new System.Collections.Generic.List<CombineInstance>();
            var flat = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            foreach (float y in new[] { 1.5f, 1.38f, 1.26f, 0.98f, 0.84f })
                golds.Add(new CombineInstance { mesh = LookDevKit.Cylinder(0.016f, 0.014f, 12), transform = InspectorModel.OnFront(0.005f, y, 0.01f) * flat });
            golds.Add(new CombineInstance { mesh = LookDevKit.Box(new Vector3(0.09f, 0.075f, 0.014f)), transform = InspectorModel.OnFront(0f, 1.12f, 0.022f) });
            Part(figure, "GoldParts", DirectorModel.Combine("Insp_GoldParts", golds), gold);
            var medal = InspectorModel.OnFront(-0.11f, 1.45f, 0.012f);
            Part(figure, "Badge", DirectorModel.StarMesh(), red, medal.GetPosition(), medal.rotation.eulerAngles, 0.04f);

            // Arme: links Klemmbrett mit endloser Mängelliste, rechts die Lupe (beim Trinken die Wodkaflasche)
            Transform Arm(string name, float side)
            {
                var p = BlockoutKit.Group(figure, name, new Vector3(0.265f * side, 1.575f, 0f));
                Part(p, "Sleeve", InspectorModel.SleeveMesh(), leatherCoat);
                Part(p, "Hand", InspectorModel.HandMesh(side), black);
                return p;
            }
            var armL = Arm("ArmL", -1f);
            var armR = Arm("ArmR", 1f);

            var board = BlockoutKit.Group(armL, "Clipboard", new Vector3(0.05f, -0.69f, 0.13f));
            board.localEulerAngles = new Vector3(-62f, 0f, 0f);
            LookDevKit.Box(board, "Board", Vector3.zero, new Vector3(0.24f, 0.32f, 0.015f), leather, null, false);
            LookDevKit.Box(board, "Sheet", new Vector3(0f, -0.01f, 0.009f), new Vector3(0.21f, 0.3f, 0.002f), paper, null, false);
            LookDevKit.Box(board, "Clip", new Vector3(0f, 0.15f, 0.012f), new Vector3(0.08f, 0.03f, 0.012f), gold, null, false);
            // Die Liste fällt über die Brettkante bis fast auf den Boden und rollt sich unten ein
            var list = BlockoutKit.Group(armL, "EndlessList", new Vector3(0.05f, -0.75f, 0.27f));
            var papers = new System.Collections.Generic.List<CombineInstance>();
            var inks = new System.Collections.Generic.List<CombineInstance>();
            var at = Vector3.zero;
            float bend = 14f;
            for (int i = 0; i < 9; i++)
            {
                var rot = Quaternion.Euler(bend, 0f, 0f);
                papers.Add(new CombineInstance { mesh = LookDevKit.Box(new Vector3(0.2f, 0.076f, 0.003f)), transform = Matrix4x4.TRS(at + rot * new Vector3(0f, -0.036f, 0f), rot, Vector3.one) });
                foreach (float dy in new[] { -0.018f, -0.05f })
                    inks.Add(new CombineInstance { mesh = LookDevKit.Box(new Vector3(i % 3 == 0 ? 0.11f : 0.15f, 0.008f, 0.002f)), transform = Matrix4x4.TRS(at + rot * new Vector3(i % 3 == 0 ? -0.02f : 0f, dy, 0.0025f), rot, Vector3.one) });
                at += rot * new Vector3(0f, -0.072f, 0f);
                bend = i < 6 ? Mathf.Sin(i * 1.3f) * 12f : bend - 55f;
            }
            Part(list, "Paper", DirectorModel.Combine("Insp_ListPaper", papers), paper);
            Part(list, "Ink", DirectorModel.Combine("Insp_ListInk", inks), ink);

            var loupe = BlockoutKit.Group(armR, "Loupe", new Vector3(0.05f, -0.75f, 0.08f));
            LookDevKit.Cyl(loupe, "Grip", new Vector3(0f, -0.02f, 0f), 0.014f, 0.14f, leather, null, false, 12);
            Part(loupe, "Rim", LookDevKit.Ring(0.075f, 0.088f, 0.016f, 32), gold, new Vector3(0f, -0.175f, 0f), new Vector3(90f, 0f, 0f));
            LookDevKit.Cyl(loupe, "Lens", new Vector3(0f, -0.175f, 0f), 0.076f, 0.006f, lens, new Vector3(90f, 0f, 0f), false, 32);
            // Zweiter rechter Arm, angewinkelt mit der Lupe vor dem Auge
            var spy = BlockoutKit.Group(figure, "ArmSpy", new Vector3(0.265f, 1.575f, 0f));
            Part(spy, "Sleeve", InspectorModel.SpySleeveMesh(), leatherCoat);
            BlockoutKit.Sphere(spy, "Fist", new Vector3(0.005f, 0.012f, 0.275f), 0.045f, black, false).transform.localScale = new Vector3(0.08f, 0.095f, 0.085f);
            var spyLoupe = BlockoutKit.Group(spy, "Loupe", new Vector3(0f, 0.02f, 0.28f), 45f);
            LookDevKit.Cyl(spyLoupe, "Grip", new Vector3(0f, 0.03f, 0f), 0.014f, 0.16f, leather, null, false, 12);
            Part(spyLoupe, "Rim", LookDevKit.Ring(0.075f, 0.088f, 0.016f, 32), gold, new Vector3(0f, 0.195f, 0f), new Vector3(90f, 0f, 0f));
            LookDevKit.Cyl(spyLoupe, "Lens", new Vector3(0f, 0.195f, 0f), 0.076f, 0.006f, lens, new Vector3(90f, 0f, 0f), false, 32);
            spy.gameObject.SetActive(false);

            var bottle = BlockoutKit.Group(armR, "Bottle", new Vector3(0f, -0.74f, 0.07f));
            LookDevKit.Cyl(bottle, "Body", new Vector3(0f, 0.02f, 0f), 0.045f, 0.2f, bottleGlass, null, false, 16);
            LookDevKit.Cyl(bottle, "Neck", new Vector3(0f, 0.16f, 0f), 0.018f, 0.1f, bottleGlass, null, false, 12);
            LookDevKit.Box(bottle, "Label", new Vector3(0f, 0.02f, 0.046f), new Vector3(0.06f, 0.07f, 0.004f), red, null, false);
            bottle.gameObject.SetActive(false);

            // Kopf: hohle Wangen, Schnüffelnase, Lauschohren, hinter dem Monokel ein riesiges Auge
            var head = BlockoutKit.Group(figure, "Head", new Vector3(0f, 1.79f, 0.01f));
            Part(head, "Face", InspectorModel.FaceMesh(), skin);
            Part(head, "Nose", InspectorModel.NoseMesh(), skin);
            Part(head, "EarL", InspectorModel.EarMesh(-1f), skin);
            Part(head, "EarR", InspectorModel.EarMesh(1f), skin);
            Part(head, "Moustache", InspectorModel.MoustacheMesh(), hair);
            LookDevKit.Box(head, "Mouth", new Vector3(0f, 0.078f, 0.107f), new Vector3(0.05f, 0.006f, 0.012f), ink, new Vector3(0f, 0f, -5f), false);
            BlockoutKit.Sphere(head, "EyeSmall", new Vector3(-0.047f, 0.212f, 0.098f), 0.023f, white, false);
            BlockoutKit.Sphere(head, "PupilSmall", new Vector3(-0.044f, 0.206f, 0.117f), 0.0095f, pupil, false);
            Part(head, "LidSmall", DirectorModel.LidMesh(), skin, new Vector3(-0.047f, 0.212f, 0.098f), new Vector3(6f, 0f, 0f), 0.44f);
            BlockoutKit.Sphere(head, "EyeBig", new Vector3(0.056f, 0.21f, 0.104f), 0.042f, white, false);
            BlockoutKit.Sphere(head, "PupilBig", new Vector3(0.056f, 0.209f, 0.134f), 0.018f, pupil, false);
            var monocle = Part(head, "MonocleRim", LookDevKit.Ring(0.047f, 0.055f, 0.01f, 32), gold, new Vector3(0.058f, 0.21f, 0.148f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 7; i++)
                BlockoutKit.Sphere(head, "Chain", new Vector3(0.112f + Mathf.Sin(i / 6f * Mathf.PI) * 0.012f, 0.195f - i * 0.026f, 0.14f - i * 0.013f), 0.0045f, gold, false);
            Part(head, "BrowSmall", DirectorModel.BrowMesh(), hair, new Vector3(-0.05f, 0.248f, 0.118f), new Vector3(0f, 0f, -16f), 0.42f);
            Part(head, "BrowBig", DirectorModel.BrowMesh(), hair, new Vector3(0.056f, 0.276f, 0.118f), new Vector3(0f, 0f, 14f), 0.46f);

            // Viel zu große Schirmmütze, sie liegt auf den Ohren auf
            var cap = BlockoutKit.Group(head, "Cap", new Vector3(0f, 0.318f, -0.01f));
            cap.localEulerAngles = new Vector3(-6f, 0f, 3f);
            cap.localScale = new Vector3(0.56f, 0.78f, 0.6f);
            LookDevKit.Cyl(cap, "Band", new Vector3(0f, 0.015f, 0f), 0.262f, 0.09f, red, null, false, 40);
            Part(cap, "Crown", DirectorModel.CapCrownMesh(), cloth, null, new Vector3(-5f, 0f, 0f));
            Part(cap, "Piping", DirectorModel.CapPipingMesh(), red, null, new Vector3(-5f, 0f, 0f));
            Part(cap, "Visor", DirectorModel.VisorMesh(), black, new Vector3(0f, -0.02f, 0f));
            Part(cap, "Star", DirectorModel.StarMesh(), gold, new Vector3(0f, 0.07f, 0.275f), new Vector3(-14f, 0f, 0f), 0.07f);

            // Schild und Verdachtsbalken (drehen sich zur Kamera)
            var overhead = BlockoutKit.Group(root, "Overhead", new Vector3(0f, 2.75f, 0f));
            var plate = LookDevKit.Box(overhead, "Plate", Vector3.zero, new Vector3(1.0f, 0.26f, 0.02f), red, null, false);
            var label = LookDevKit.Label(overhead, "Sign", "ui.signs.inspector", new Vector3(0f, 0f, -0.015f), 1.6f, Color.white);
            Object.DestroyImmediate(label.GetComponent<StationSign>());
            var tmp = label.GetComponentInChildren<TMP_Text>();
            tmp.rectTransform.sizeDelta = new Vector2(0.95f, 0.24f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.5f;
            tmp.fontSizeMax = 1.6f;
            LookDevKit.Box(overhead, "BarBg", new Vector3(0f, -0.24f, 0f), new Vector3(0.84f, 0.1f, 0.02f), black, null, false);
            var fillPivot = BlockoutKit.Group(overhead, "BarFill", new Vector3(-0.4f, -0.24f, -0.012f));
            var fillMat = BlockoutKit.Emissive("LD_InspSuspicion", LabMaterials.Hex("#FF4A3D"), 0.7f, false);
            LookDevKit.Box(fillPivot, "Fill", new Vector3(0.4f, 0f, 0f), new Vector3(0.8f, 0.06f, 0.01f), fillMat, null, false);
            fillPivot.localScale = new Vector3(0.001f, 1f, 1f);

            // Der Rest der Mängelliste schleift hinter ihm über den Boden
            var trail = BlockoutKit.Group(figure, "ListTrail", new Vector3(-0.22f, 0.012f, 0.1f));
            LookDevKit.Box(trail, "Paper", new Vector3(0f, 0f, -0.5f), new Vector3(0.2f, 0.004f, 1f), paper, null, false);
            for (int i = 0; i < 9; i++)
                LookDevKit.Box(trail, "Ink", new Vector3(i % 3 == 0 ? -0.02f : 0f, 0.003f, -0.06f - i * 0.11f), new Vector3(i % 3 == 0 ? 0.11f : 0.15f, 0.002f, 0.02f), ink, null, false);
            trail.gameObject.SetActive(false);
            var mutation = HumanMutationModel.Build(root, figure, figure, head, armL, armR, 0.56f, leatherCoat, skin, new Vector3(0.07f, 0.4f, -0.02f));

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = r.transform.IsChildOf(overhead) ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            var ins = root.gameObject.AddComponent<Inspector>();
            ins.Setup(figure, legL, legR, armL, armR, head, bottle.gameObject, loupe.gameObject, spy.gameObject, overhead, tmp, plate.GetComponent<Renderer>(), fillPivot);
            ins.SetupActs(mutation, monocle.transform, list, trail, spyLoupe.gameObject);
            root.gameObject.AddComponent<InspectorActs>().Setup(mutation);
            return ins;
        }
    }
}
