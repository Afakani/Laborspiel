using UnityEngine;
using M = PlanErfuellt.EditorTools.LabMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Platzhalter-Modelle der Stationen in den Proportionen des Prototyps. Vorderseite zeigt nach -Z.
    /// Kollider und Schild kommen aus StationLayout.
    /// </summary>
    public static class LabStationFactory
    {
        public static GameObject Build(StationLayout s)
        {
            var root = new GameObject("Station_" + s.id);
            var v = BlockoutKit.Group(root.transform, "Visual", Vector3.zero);

            switch (s.id)
            {
                case "clone": CloneLook(v); break;
                case "processing":
                    LookDevMachines.Processing(v);
                    var steamPs = LookDevChamberFx.Emitter(v, "ProcSteam", new Vector3(0.85f, 4.35f, 0.8f), LookDevMaterials.Steam,
                        new Color(0.82f, 0.85f, 0.8f, 0.55f), 1.6f, 2.4f, 0.8f, 1.5f, 0.22f, 0.55f, 0.2f, ParticleSystemShapeType.Cone, new Vector3(0.15f, 0.15f, 0.15f), 2f);
                    var bulbTf = v.Find("Lamp/Bulb");
                    v.gameObject.AddComponent<ProcessingFx>().Setup(
                        v.Find("RollerTop"), v.Find("RollerBot"), v.Find("Flywheel"), v.Find("FlapsPivot"),
                        v.Find("Body"), bulbTf != null ? bulbTf.GetComponent<Renderer>() : null, steamPs);
                    break;
                case "pult": Pult(v, s.z); break;
                case "beltMotor":
                    LookDevMachines.BeltMotor(v);
                    v.gameObject.AddComponent<BeltMotorFx>().Setup(v.Find("Lamp/Bulb").GetComponent<Renderer>());
                    break;
                case "mixing": Mixing(v); break;
                    break;
                case "centrifuge": LookDevMachines.Centrifuge(v); CentrifugeFx(v); break;
                case "cryo": LookDevMachines.Cryo(v); CryoFx(v); break;
                case "tasting":
                    LookDevMachines.Tasting(v);
                    v.gameObject.AddComponent<TastingFx>().Setup(v.Find("StampArm"), v.Find("Lamp/Bulb").GetComponent<Renderer>());
                    break;
                case "gramophone": LookDevMachines.Gramophone(v); GramophoneFx(v); break;
                case "rohrpost": LookDevMachines.Rohrpost(v); RohrpostFx(v); break;
                case "terminal": LookDevMachines.Terminal(v); break;
                case "storage": LookDevMachines.Storage(v); break;
                case "tv": Tv(v); break;
                case "angerScale": AngerScale(v); break;
                case "planBoard": PlanBoard(v); break;
                case "worldBoard": WorldBoard(v); break;
                case "serumBoard": SerumBoard(v); break;
                case "wardrobe": Wardrobe(v); break;
                // Nebenzimmer: Möbel baut LookDevRooms, hier nur die Interaktion
                case "canteen":
                case "coat":
                case "bed": break;
                case "desk": SpiceTin(v); break;
                default: BlockoutKit.Box(v, "Placeholder", new Vector3(0f, s.Size.y * 0.5f, 0f), s.Size, M.SteelDark); break;
            }

            // Kollider: an der Wand hängende Teile (y > 0) sind um ihren Ursprung zentriert, sonst steht der Kollider auf dem Boden
            var col = root.AddComponent<BoxCollider>();
            col.size = s.Size;
            col.center = s.y > 0f ? Vector3.zero : new Vector3(0f, s.Size.y * 0.5f, 0f);
            // Die Mischstation ist ein langer Tisch (Hebel, Kessel, Klotz-PC, Regal)
            if (s.id == "mixing")
            {
                col.size = new Vector3(6.9f, s.Size.y, s.Size.z);
                col.center = new Vector3(1.3f, s.Size.y * 0.5f, 0f);
            }

            AddInteraction(root, s.id);

            // Schilder sauber staffeln & wandgebundene Stationen nicht in Wände/Nachbarschilder drehen (D169/D200)
            if (!string.IsNullOrEmpty(s.signKey) && s.id != "mixing")
            {
                bool fixedWall = s.id == "terminal" || s.id == "storage" || s.id == "gramophone" || s.id == "processing" || s.id == "centrifuge" || s.id == "cryo" || s.id == "tasting";
                float fontSize = s.id == "clone" ? 2.5f
                    : s.id == "processing" ? 2.15f
                    : (s.id == "terminal" || s.id == "storage") ? 1.7f
                    : 1.75f;
                float signY = s.signHeight - s.y;
                if (s.id == "terminal") signY -= 0.45f;
                BlockoutKit.Sign(root.transform, "Sign", s.signKey, new Vector3(0f, signY, SignOffsetZ(s.id)), fontSize, SignColor(s.id), M.SignPlate, !fixedWall);
            }
            return root;
        }

        /// <summary>Interaktions-Komponente passend zur Station (Architektur 05: Scripts/Stations).</summary>
        static void AddInteraction(GameObject root, string id)
        {
            Interactable c;
            switch (id)
            {
                case "clone":
                    AddCloneButton(root, id, AnimalKind.Cow, "Visual/CloneConsole/DeskSlope/CowButton/Cap");
                    AddCloneButton(root, id, AnimalKind.Hen, "Visual/CloneConsole/DeskSlope/HenButton/Cap");
                    return;
                case "pult":
                    var slot = root.AddComponent<PultTankSlot>();
                    slot.SetStationId(id);
                    var liqPivotTf = root.transform.Find("Visual/Console/Tanks/TankSlot/LiquidPivot");
                    var liqTf = root.transform.Find("Visual/Console/Tanks/TankSlot/LiquidPivot/Liquid");
                    var capTf = root.transform.Find("Visual/Console/Tanks/TankSlot/TankCap");
                    var ringTf = root.transform.Find("Visual/Console/Tanks/TankSlot/StatusRing");
                    var screenTf = root.transform.Find("Visual/Console/SprayPC/TerminalText");
                    var ledTf = root.transform.Find("Visual/Console/SprayPC/PcLed");
                    var kbTf = root.transform.Find("Visual/Console/SprayPC/PcKeyboard");
                    slot.SetupVisuals(
                        liqTf != null ? liqTf.GetComponent<Renderer>() : null,
                        liqPivotTf,
                        capTf,
                        ringTf != null ? ringTf.GetComponent<Renderer>() : null,
                        screenTf != null ? screenTf.GetComponent<TMPro.TextMeshPro>() : null,
                        ledTf != null ? ledTf.GetComponent<Renderer>() : null,
                        kbTf);
                    var stopCapTf = root.transform.Find("Visual/Console/EmergencyStop/ButtonCap");
                    AddPultControl(root, id, PultControl.Kind.Stop, stopCapTf);
                    AddPultControl(root, id, PultControl.Kind.Gas, null);
                    AddPultControl(root, id, PultControl.Kind.Advance, null);
                    return;
                case "mixing":
                    c = root.AddComponent<MixingStation>();
                    // 3 Hebel, MISCHEN-Knopf, Reset
                    for (int i = 0; i < 3; i++) AddLever(root, id, MixingLever.Kind.Lever, i);
                    AddLever(root, id, MixingLever.Kind.Start, 0);
                    AddLever(root, id, MixingLever.Kind.Reset, 0);
                    root.AddComponent<MixingOutput>().SetStationId(id);
                    root.AddComponent<MixingRecipeCard>().SetStationId(id);
                    break;
                case "gramophone": c = root.AddComponent<Gramophone>(); break;
                case "tasting": c = root.AddComponent<TastingMachine>(); break;
                case "rohrpost": c = root.AddComponent<Rohrpost>(); break;
                case "beltMotor": c = root.AddComponent<BeltMotor>(); break;
                case "centrifuge": c = root.AddComponent<Centrifuge>(); break;
                case "cryo": c = root.AddComponent<CryoChamber>(); break;
                case "terminal": c = root.AddComponent<OrderTerminal>(); break;
                case "storage": c = root.AddComponent<Storage>(); break;
                case "canteen": c = root.AddComponent<CanteenCounter>(); break;
                case "coat": c = root.AddComponent<CoatRack>(); break;
                case "wardrobe":
                    var tailor = root.AddComponent<WardrobeStation>();
                    tailor.Setup(root.GetComponentInChildren<Camera>(true), root.transform.Find("Visual/Dummy"), root.GetComponentInChildren<Light>(true));
                    c = tailor;
                    break;
                case "bed": c = root.AddComponent<Bunk>(); break;
                case "desk":
                    c = root.AddComponent<DirectorDesk>();
                    root.transform.Find("Visual/SpiceTin").gameObject.AddComponent<DirectorSpice>().SetStationId(id);
                    break;
                default: return;
            }
            c.SetStationId(id);
        }

        /// <summary>Kaviardose auf dem Teller des Direktors, darin steckt schon eine Pipette (Serum im Kaviar, D242).</summary>
        public static void SpiceTin(Transform v)
        {
            var g = BlockoutKit.Group(v, "SpiceTin", new Vector3(-0.46f, 0.83f, 0.23f));
            var gold = BlockoutKit.Mat("LD_DirGold", M.Hex("#D8A437"), 0.55f, 0.62f);
            var roe = BlockoutKit.Mat("LD_DirCaviar", M.Hex("#15161C"), 0f, 0.9f);
            LookDevKit.Cyl(g, "Tin", new Vector3(0f, 0.03f, 0f), 0.095f, 0.06f, gold, null, false, 28);
            LookDevKit.Cyl(g, "Caviar", new Vector3(0f, 0.058f, 0f), 0.085f, 0.012f, roe, null, false, 28);
            for (int i = 0; i < 14; i++)
                BlockoutKit.Sphere(g, "Roe", new Vector3(Mathf.Cos(i * 2.4f) * 0.02f * Mathf.Sqrt(i), 0.066f, Mathf.Sin(i * 2.4f) * 0.02f * Mathf.Sqrt(i)), 0.012f, roe, false);
            var pip = BlockoutKit.Group(g, "Pipette", new Vector3(0.03f, 0.07f, 0f));
            pip.localEulerAngles = new Vector3(0f, 0f, -24f);
            LookDevKit.Cyl(pip, "Glass", new Vector3(0f, 0.09f, 0f), 0.013f, 0.18f, BlockoutKit.Emissive("LD_DirSerumGlow", M.Hex("#59E04A"), 0.9f, false), null, false, 12);
            BlockoutKit.Sphere(pip, "Bulb", new Vector3(0f, 0.21f, 0f), 0.028f, BlockoutKit.Mat("LD_InspRed", M.Hex("#D01A1A"), 0f, 0.3f), false);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        /// <summary>Schneiderpuppe in Direktoren-Uniform auf einem Podest, mit Vorschaukamera (D230). Vorderseite zeigt nach −Z.</summary>
        static void Wardrobe(Transform v)
        {
            LookDevKit.Cyl(v, "Podium", new Vector3(0f, 0.06f, 0f), 0.52f, 0.12f, LookDevMaterials.Wood, null, true, 24);
            LookDevKit.Cyl(v, "PodiumRim", new Vector3(0f, 0.115f, 0f), 0.535f, 0.02f, LookDevMaterials.Brass, null, false, 24);
            var dummy = BlockoutKit.Group(v, "Dummy", new Vector3(0f, 0.12f, 0f), 180f);
            dummy.localScale = Vector3.one * 0.92f;
            LookDevUpperDirector.Dummy(dummy);

            var camGo = new GameObject("PreviewCam");
            camGo.transform.SetParent(v, false);
            // Neben die Puppe zielen, damit sie links steht und rechts Platz für die Farbauswahl bleibt
            camGo.transform.localPosition = new Vector3(0f, 1.35f, -3.1f);
            camGo.transform.localRotation = Quaternion.Euler(4f, 18f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 10f;
            cam.fieldOfView = 54f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.enabled = false;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            // Lampe nur für die Vorschau, damit man die Farben erkennt
            var lampGo = new GameObject("PreviewLamp");
            lampGo.transform.SetParent(v, false);
            lampGo.transform.localPosition = new Vector3(-0.9f, 2.5f, -2.4f);
            lampGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0.9f, -1.5f, 2.4f));
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 70f;
            lamp.range = 7f;
            lamp.intensity = 11f;
            lamp.color = new Color(1f, 0.93f, 0.84f);
            lamp.enabled = false;
        }

        /// <summary>
        /// Lochkarte im linken Schlitz des Mischprüfers (D197): beige Karte, die nach vorn herausragt, mit 3 Lochreihen
        /// (A, B, C) zu je MixingControls.LampsPerLever Plätzen. Öffentlich, damit eine bestehende Szene nachgerüstet werden kann.
        /// </summary>
        public static void BuildRecipeCard(MixingTerminal terminal, float px, float pz)
        {
            var v = terminal.transform;
            var old = v.Find("RecipeCard");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var paper = BlockoutKit.Mat("RecipeCardPaper", M.Hex("#E8DDB5"), 0f, 0.35f);
            var ink = BlockoutKit.Mat("TermBlack", M.Hex("#0D0D0D"), 0f, 0.3f);
            const float W = 0.19f, D = 0.10f;
            var card = BlockoutKit.Group(v, "RecipeCard", new Vector3(px - 0.18f, 1.05f, pz - 0.255f - D * 0.5f));
            BlockoutKit.Box(card, "Paper", Vector3.zero, new Vector3(W, 0.004f, D), paper, false);
            int n = MixingControls.LampsPerLever;
            var holes = new GameObject[3 * n];
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < n; k++)
                {
                    float x = (k - (n - 1) * 0.5f) * (W - 0.03f) / (n - 1);
                    float z = -D * 0.5f + 0.022f + row * 0.025f;
                    var h = BlockoutKit.Box(card, "Hole_" + "ABC"[row] + k, new Vector3(x, 0.0025f, z), new Vector3(0.011f, 0.001f, 0.011f), ink, false);
                    h.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    holes[row * n + k] = h;
                }
            var so = new UnityEditor.SerializedObject(terminal);
            so.FindProperty("card").objectReferenceValue = card;
            var hp = so.FindProperty("holes");
            hp.arraySize = holes.Length;
            for (int i = 0; i < holes.Length; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = holes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddLever(GameObject root, string id, MixingLever.Kind kind, int index)
        {
            var l = root.AddComponent<MixingLever>();
            l.SetStationId(id);
            l.Setup(kind, index);
        }

        /// <summary>Schild vor dem Rohr der Rohrpost, damit das Rohr es nicht durchschneidet.</summary>
        static float SignOffsetZ(string id) =>
            id == "terminal" ? 0.84f :
            id == "storage" ? 0.88f :
            id == "tasting" ? 0.56f :
            id == "rohrpost" ? -0.45f : 0f;

        static Color SignColor(string id)
        {
            switch (id)
            {
                case "mixing":
                case "processing": return M.Hex("#9DFF6A");
                case "centrifuge": return M.Hex("#9FD3FF");
                case "cryo": return M.Hex("#9FE8FF");
                case "tasting": return M.Hex("#FFB0A0");
                case "beltMotor": return M.Hex("#FFB020");
                case "storage": return M.Hex("#FF6B6B");
                default: return M.Gold;
            }
        }

        // ---------- Stationen ----------

        /// <summary>Grammophon (Phase 9): Platte, Kurbel, Noten aus dem Horn.</summary>
        static void GramophoneFx(Transform v)
        {
            var noteMat = LookDevKit.Additive("LD_Note", "Note.png", new Color(1f, 0.85f, 0.4f, 1f), false);
            var notes = LookDevChamberFx.Emitter(v, "Notes", new Vector3(-0.22f, 1.85f, 0.75f), noteMat, Color.white,
                1.2f, 1.8f, 0.5f, 0.9f, 0.12f, 0.18f, -0.1f, ParticleSystemShapeType.Sphere, new Vector3(0.15f, 0f, 0f), 1.1f);
            v.gameObject.AddComponent<PlanErfuellt.GramophoneFx>().Setup(v.Find("Record"), v.Find("Crank"), notes);
        }

        /// <summary>Rohrpost (Phase 9): Kapsel, die nach dem Absenden das Rohr hochsaust.</summary>
        static void RohrpostFx(Transform v)
        {
            var cap = BlockoutKit.Group(v, "Capsule", new Vector3(0f, 1.7f, 0.05f));
            LookDevKit.Cyl(cap, "Body", Vector3.zero, 0.155f, 0.32f, LookDevMaterials.Chrome, null, false, 20);
            LookDevKit.Cyl(cap, "Band", Vector3.zero, 0.16f, 0.06f, LookDevMaterials.RedPaint, null, false, 20);
            v.gameObject.AddComponent<PlanErfuellt.RohrpostFx>().Setup(cap, 1.7f, 7.9f);
        }

        /// <summary>Zentrifuge (Phase 8): Rotor, wackelndes Gehäuse, Zonenlampe, Glassplitter und Säure bei Überdrehzahl.</summary>
        static void CentrifugeFx(Transform v)
        {
            // Nur die wackelnde Trommel-Einheit non-static lassen, damit Tisch/Rohre/Pult vom StaticMeshMerger gebündelt werden (D207)
            var drum = v.Find("DrumUnit") ?? v;
            foreach (var t in drum.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var rotor = drum.Find("Rotor") ?? v.Find("Rotor");
            var lampTf = v.Find("ControlConsole/Lamp/Bulb") ?? v.Find("ControlPanel/Lamp/Bulb");
            if (lampTf != null) lampTf.gameObject.isStatic = false;
            var shards = LookDevChamberFx.Emitter(v, "Shards", new Vector3(0.42f, 1.85f, -0.02f), LookDevMaterials.Steam, new Color(0.85f, 0.95f, 1f, 0.95f),
                0.5f, 1.0f, 2.5f, 4.5f, 0.03f, 0.07f, 1.4f, ParticleSystemShapeType.Sphere, new Vector3(0.3f, 0f, 0f), 0.6f);
            var acid = LookDevChamberFx.Emitter(v, "Acid", new Vector3(0.42f, 1.85f, -0.02f), LookDevMaterials.Slime, new Color(0.75f, 1f, 0.2f, 0.9f),
                0.5f, 0.9f, 1.5f, 3f, 0.08f, 0.16f, 1.2f, ParticleSystemShapeType.Sphere, new Vector3(0.3f, 0f, 0f), 0.5f);
            v.gameObject.AddComponent<PlanErfuellt.CentrifugeFx>().Setup(rotor, drum, lampTf != null ? lampTf.GetComponent<Renderer>() : null, shards, acid);
        }

        /// <summary>Kryokammer (Phase 8): leuchtendes Fenster, Kältenebel, blinkende Lampe, vereistes Fenster als Eisblock.</summary>
        static void CryoFx(Transform v)
        {
            var mist = LookDevChamberFx.Emitter(v, "Mist", new Vector3(0f, 0.25f, -0.62f), LookDevMaterials.Steam, new Color(0.8f, 0.92f, 1f, 0.45f),
                2f, 3.5f, 0.15f, 0.4f, 0.25f, 0.5f, 0.03f, ParticleSystemShapeType.Box, new Vector3(1.0f, 0.1f, 0.05f), 2.2f);
            var ice = LookDevKit.Cyl(v.Find("Door"), "IceBlock", new Vector3(0f, 0.18f, -0.063f), 0.29f, 0.01f, LookDevMaterials.Frost, new Vector3(90f, 0f, 0f), false, 40);
            v.gameObject.AddComponent<PlanErfuellt.CryoFx>().Setup(v.Find("Door/Inside").GetComponent<Renderer>(), v.Find("Lamp/Bulb").GetComponent<Renderer>(), mist, ice);
        }


        /// <summary>Pult im Look von Bild 08 (LookDevPult); die Kipphebel werden von PultLevers bewegt.</summary>
        static void Pult(Transform v, float chamberDistance)
        {
            var pivots = LookDevPult.Build(v, chamberDistance);
            var levers = v.gameObject.AddComponent<PultLevers>();
            var lso = new UnityEditor.SerializedObject(levers);
            var lp = lso.FindProperty("levers");
            lp.arraySize = pivots.Length;
            for (int i = 0; i < pivots.Length; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = pivots[i];
            lso.ApplyModifiedPropertiesWithoutUndo();
            AddHoseCollider(v);
        }

        /// <summary>Kollider über dem Schlauchbündel zwischen Pult und Kammer, damit der Spieler nicht hindurchläuft.</summary>
        static void AddHoseCollider(Transform v)
        {
            Bounds b = default;
            bool any = false;
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Hose") continue;
                var c = v.InverseTransformPoint(r.bounds.center);
                var e = v.InverseTransformVector(r.bounds.extents);
                var lb = new Bounds(c, new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)) * 2f);
                if (!any) { b = lb; any = true; } else b.Encapsulate(lb);
            }
            if (!any) return;
            // Nur der Teil hinter dem Pult (lokal +z); der Pult selbst hat seinen eigenen Kollider
            float zStart = 0.65f, zEnd = b.max.z + 0.1f;
            if (zEnd <= zStart + 0.05f) return;
            var col = v.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(b.center.x, 0.5f, (zStart + zEnd) * 0.5f);
            col.size = new Vector3(b.size.x + 0.2f, 1f, zEnd - zStart);
        }


        /// <summary>Mischstation im Look des Pults: breiter Stahltisch, drei Glastanks mit Hebeln direkt davor, geschlossener Stahlbehälter mit Schauglas und Schläuchen, Klotz-PC mit Mischprüfer, Serum-Regal.</summary>
        static void Mixing(Transform v)
        {
            const float TableCx = 1.3f, TableW = 6.9f;
            LookDevKit.Box(v, "Table", new Vector3(TableCx, 0.45f, -0.15f), new Vector3(TableW, 0.9f, 1.1f), LookDevMaterials.SteelPanel);
            LookDevKit.Box(v, "Top", new Vector3(TableCx, 0.93f, -0.15f), new Vector3(TableW + 0.1f, 0.06f, 1.2f), LookDevMaterials.SteelDark);
            LookDevKit.Box(v, "Kick", new Vector3(TableCx, 0.08f, -0.71f), new Vector3(TableW, 0.16f, 0.02f), LookDevMaterials.Hazard);
            LookDevKit.Bolts(v, new Vector3(-2.0f, 0.93f, -0.755f), new Vector3(4.6f, 0.93f, -0.755f), 28, Vector3.back, LookDevMaterials.Brass, 0.014f);
            foreach (float x in new[] { -0.97f, 0f, 0.97f })
                LookDevKit.Box(v, "Hatch", new Vector3(x, 0.48f, -0.705f), new Vector3(0.85f, 0.6f, 0.02f), LookDevMaterials.SteelFrame);

            var liquids = new[] { M.LiquidA, M.LiquidB, M.LiquidC };
            var icons = new[] { LookDevMaterials.IconLeaf, LookDevMaterials.IconDrop, LookDevMaterials.IconMolecule };
            string[] labels = { "ui.signs.tankA", "ui.signs.tankB", "ui.signs.tankC" };
            float[] tx = { -1.0f, -0.2f, 0.6f };
            for (int i = 0; i < 3; i++)
            {
                var t = BlockoutKit.Group(v, "Tank_" + "ABC"[i], new Vector3(tx[i], 0.96f, 0.2f));
                LookDevKit.Cyl(t, "Foot", new Vector3(0f, 0.05f, 0f), 0.33f, 0.1f, LookDevMaterials.SteelDark, null, true, 32);
                LookDevKit.BoltCircle(t, 0.29f, 0.1f, 10, LookDevMaterials.Brass, true, 0.014f);
                var glass = LookDevKit.Obj(t, "Glass", LookDevKit.Ring(0.29f, 0.31f, 1.3f, 40), new Vector3(0f, 0.75f, 0f), LookDevMaterials.GlassTank, null, true, false);
                glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                BlockoutKit.Cyl(t, "Liquid", new Vector3(0f, 0.7f, 0f), 0.27f, 1.2f, liquids[i], false);
                LookDevKit.Cyl(t, "Cap", new Vector3(0f, 1.45f, 0f), 0.33f, 0.14f, LookDevMaterials.SteelPanel, null, true, 32);
                LookDevKit.BoltCircle(t, 0.29f, 1.52f, 10, LookDevMaterials.Brass, true, 0.014f);
                foreach (float a in new[] { 45f, 135f, 225f, 315f })
                {
                    float r = a * Mathf.Deg2Rad;
                    LookDevKit.Cyl(t, "Rod", new Vector3(Mathf.Cos(r) * 0.32f, 0.75f, Mathf.Sin(r) * 0.32f), 0.015f, 1.3f, LookDevMaterials.Chrome, null, true, 8);
                }
                LookDevKit.Box(t, "LabelPlate", new Vector3(0f, 0.8f, -0.325f), new Vector3(0.36f, 0.42f, 0.01f), LookDevMaterials.CreamPlate);
                LookDevKit.Label(t, "Label", labels[i], new Vector3(0f, 0.86f, -0.333f), 0.75f, M.Hex("#111111"));
                LookDevKit.Plane(t, "Icon", new Vector3(0f, 0.68f, -0.333f), new Vector2(0.12f, 0.12f), icons[i]);
            }

            // Farbspur vom Hebel zum Tank: so ist ohne Beschriftung klar, welcher Hebel welchen Tank bedient
            var strips = new[] { M.SubstanceA, M.SubstanceB, M.SubstanceC };
            for (int i = 0; i < 3; i++)
                BlockoutKit.Box(v, "Strip_" + "ABC"[i], new Vector3(tx[i], 0.964f, -0.38f), new Vector3(0.07f, 0.006f, 0.46f), BlockoutKit.Emissive("MixStrip" + "ABC"[i], strips[i], 0.6f, false), false);

            // Geschlossener Stahlbehälter rechts neben den Tanks (Mischkessel) mit Schauglas, Manometer, Zulaufstutzen und Rührmotor
            var steel = BlockoutKit.Mat("MixVesselSteel", M.Hex("#9EA8B3"), 0.25f, 0.5f);
            var vc = new Vector3(2.05f, 0f, -0.35f);
            LookDevKit.Cyl(v, "VesselBase", vc + new Vector3(0f, 1.0f, 0f), 0.39f, 0.06f, LookDevMaterials.SteelDark, null, true, 32);
            LookDevKit.Cyl(v, "VesselBody", vc + new Vector3(0f, 1.30f, 0f), 0.34f, 0.52f, steel, null, true, 32);
            LookDevKit.Cyl(v, "VesselRingLow", vc + new Vector3(0f, 1.08f, 0f), 0.36f, 0.04f, LookDevMaterials.SteelDark, null, true, 32);
            LookDevKit.Cyl(v, "VesselRingTop", vc + new Vector3(0f, 1.54f, 0f), 0.365f, 0.05f, LookDevMaterials.SteelDark, null, true, 32);
            var dome = BlockoutKit.Sphere(v, "VesselDome", vc + new Vector3(0f, 1.56f, 0f), 0.5f, steel);
            dome.transform.localScale = new Vector3(0.68f, 0.30f, 0.68f);
            var wc = vc + new Vector3(0f, 1.30f, -0.345f);
            LookDevKit.Obj(v, "PortFrame", LookDevKit.Ring(0.125f, 0.175f, 0.05f, 40), wc, LookDevMaterials.SteelDark, new Vector3(90f, 0f, 0f), true, false);
            LookDevKit.Cyl(v, "PortBack", wc + new Vector3(0f, 0f, -0.005f), 0.13f, 0.02f, LookDevMaterials.BlackPaint, new Vector3(90f, 0f, 0f), true, 32);
            LookDevKit.Cyl(v, "GaugeFace", vc + new Vector3(0.22f, 1.46f, -0.33f), 0.055f, 0.03f, LookDevMaterials.WhitePaint, new Vector3(90f, 0f, 0f), true, 24);
            LookDevKit.Cyl(v, "GaugeNeedle", vc + new Vector3(0.22f, 1.46f, -0.348f), 0.008f, 0.04f, LookDevMaterials.BlackPaint, new Vector3(90f, 0f, 0f), true, 8);
            float[] sx = { -0.2f, 0f, 0.2f };
            for (int i = 0; i < 3; i++)
                LookDevKit.Cyl(v, "Inlet_" + "ABC"[i], vc + new Vector3(sx[i], 1.70f, 0.13f), 0.04f, 0.12f, LookDevMaterials.SteelDark, null, true, 12);
            LookDevKit.Box(v, "StirMotor", new Vector3(vc.x, 1.90f, vc.z), new Vector3(0.34f, 0.28f, 0.34f), LookDevMaterials.GreenPaint);
            // sichtbar drehender Rührantrieb oben auf dem Motor (der Rührer sitzt im geschlossenen Kessel)
            var stirrer = BlockoutKit.Group(v, "Stirrer", new Vector3(vc.x, 2.07f, vc.z));
            LookDevKit.Cyl(stirrer, "Shaft", new Vector3(0f, 0f, 0f), 0.02f, 0.1f, LookDevMaterials.Chrome, null, false, 8);
            LookDevKit.Box(stirrer, "Blade", new Vector3(0f, 0.05f, 0f), new Vector3(0.18f, 0.02f, 0.03f), LookDevMaterials.Chrome, null, false);
            // Flüssigkeit im Schauglas: flache Scheibe, die Farbe der aktuellen Mischung
            var bowlLiquid = BlockoutKit.Cyl(v, "BowlLiquid", wc + new Vector3(0f, 0f, -0.03f), 0.12f, 0.012f, M.LampGreen, false, new Vector3(90f, 0f, 0f));
            bowlLiquid.SetActive(false);

            // Auslass: große Abfüll-Kapsel (etwas kleiner als die 3 linken Vorratstanks), füllt sich beim Mischen live (D213)
            float outX = MixingControls.OutputX;
            LookDevKit.Cyl(v, "OutletPipe", new Vector3(vc.x + 0.38f, 1.48f, vc.z), 0.035f, 0.34f, LookDevMaterials.SteelDark, new Vector3(0f, 0f, 90f), true, 12);
            LookDevKit.Cyl(v, "OutletElbow", new Vector3(outX, 1.48f, vc.z), 0.04f, 0.14f, LookDevMaterials.SteelDark, null, true, 12);

            var capGroup = BlockoutKit.Group(v, "OutputCapsule", new Vector3(outX, 0.96f, vc.z));
            LookDevKit.Cyl(capGroup, "Foot", new Vector3(0f, 0.04f, 0f), 0.24f, 0.08f, LookDevMaterials.SteelDark, null, true, 28);
            LookDevKit.BoltCircle(capGroup, 0.20f, 0.08f, 8, LookDevMaterials.Brass, true, 0.012f);
            var capGlass = LookDevKit.Obj(capGroup, "Glass", LookDevKit.Ring(0.195f, 0.215f, 0.92f, 36), new Vector3(0f, 0.54f, 0f), LookDevMaterials.GlassTank, null, true, false);
            capGlass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LookDevKit.Cyl(capGroup, "Cap", new Vector3(0f, 1.05f, 0f), 0.24f, 0.10f, LookDevMaterials.SteelPanel, null, true, 28);
            LookDevKit.BoltCircle(capGroup, 0.20f, 1.10f, 8, LookDevMaterials.Brass, true, 0.012f);
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                float r = a * Mathf.Deg2Rad;
                LookDevKit.Cyl(capGroup, "Rod", new Vector3(Mathf.Cos(r) * 0.225f, 0.54f, Mathf.Sin(r) * 0.225f), 0.012f, 0.92f, LookDevMaterials.Chrome, null, true, 8);
            }
            var liqPivot = BlockoutKit.Group(capGroup, "LiquidPivot", new Vector3(0f, 0.08f, 0f));
            var capLiquid = BlockoutKit.Cyl(liqPivot, "Liquid", new Vector3(0f, 0.43f, 0f), 0.18f, 0.86f, M.LampGreen, false);
            capLiquid.SetActive(false);

            var outFx = v.gameObject.AddComponent<MixingOutputFx>();
            var oso = new UnityEditor.SerializedObject(outFx);
            oso.FindProperty("liquidPivot").objectReferenceValue = liqPivot;
            oso.FindProperty("liquidRenderer").objectReferenceValue = capLiquid.GetComponent<Renderer>();
            oso.FindProperty("steamOrigin").vector3Value = new Vector3(outX, 2.08f, vc.z);
            oso.ApplyModifiedPropertiesWithoutUndo();

            // Schläuche von den Tanks zum Kessel (fließen beim Mischen, siehe MixingHoseFlow)
            var hoseMats = new[] { LookDevMaterials.HoseGreen, LookDevMaterials.HoseBlue, LookDevMaterials.HoseYellow };
            float[] tz = { 0.62f, 0.72f, 0.82f };
            var hoses = new LineRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                float ex = vc.x + sx[i];
                var way = new[]
                {
                    new Vector3(tx[i], 1.15f, 0.45f), new Vector3(tx[i], 1.02f, 0.55f), new Vector3(tx[i], 1.0f, tz[i]),
                    new Vector3(tx[i] + 0.4f, 1.0f, tz[i]), new Vector3(ex - 0.6f, 1.0f, tz[i]),
                    new Vector3(ex, 1.1f, tz[i] - 0.05f), new Vector3(ex, 1.45f, 0.45f), new Vector3(ex, 1.78f, 0.25f), new Vector3(ex, 1.80f, 0.13f)
                };
                var pts = new System.Collections.Generic.List<Vector3>();
                for (int sIdx = 0; sIdx < way.Length - 1; sIdx++)
                {
                    var p0 = way[Mathf.Max(sIdx - 1, 0)]; var p1 = way[sIdx]; var p2 = way[sIdx + 1]; var p3 = way[Mathf.Min(sIdx + 2, way.Length - 1)];
                    for (int k = 0; k < 8; k++) pts.Add(CatmullRom(p0, p1, p2, p3, k / 8f));
                }
                pts.Add(way[way.Length - 1]);
                var hg = new GameObject("Hose_" + "ABC"[i]);
                hg.transform.SetParent(v, false);
                var lr = hg.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = pts.Count;
                lr.SetPositions(pts.ToArray());
                lr.widthMultiplier = 0.07f;
                lr.numCapVertices = 6;
                lr.numCornerVertices = 6;
                lr.sharedMaterial = hoseMats[i];
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                hoses[i] = lr;
            }

            // Klotz-PC rechts neben dem Kessel: Mischprüfer zeigt die aktuelle Mischung (bekannt: Vor-/Nachteile, sonst UNBEKANNT)
            var beige = BlockoutKit.Mat("TermBeige", M.Hex("#C2B28C"), 0f, 0.25f);
            var beigeD = BlockoutKit.Mat("TermBeigeDark", M.Hex("#998C6E"), 0f, 0.25f);
            var black = BlockoutKit.Mat("TermBlack", M.Hex("#0D0D0D"), 0f, 0.3f);
            var screenMat = BlockoutKit.Emissive("TermScreen", M.Hex("#04160A"), 0.35f, false);
            float px = MixingControls.TerminalX, pz = -0.35f;
            BlockoutKit.Box(v, "PcBase", new Vector3(px, 1.04f, pz), new Vector3(0.70f, 0.16f, 0.50f), beige);
            BlockoutKit.Box(v, "PcSlotA", new Vector3(px - 0.18f, 1.05f, pz - 0.255f), new Vector3(0.22f, 0.025f, 0.01f), black);
            BlockoutKit.Box(v, "PcSlotB", new Vector3(px + 0.06f, 1.05f, pz - 0.255f), new Vector3(0.22f, 0.025f, 0.01f), black);
            BlockoutKit.Box(v, "PcLed", new Vector3(px + 0.28f, 1.03f, pz - 0.255f), new Vector3(0.03f, 0.03f, 0.01f), M.LampGreen, false);
            BlockoutKit.Box(v, "PcMonitor", new Vector3(px, 1.45f, pz - 0.02f), new Vector3(0.74f, 0.62f, 0.38f), beige);
            BlockoutKit.Box(v, "PcTube", new Vector3(px, 1.45f, pz + 0.28f), new Vector3(0.52f, 0.46f, 0.30f), beigeD);
            BlockoutKit.Box(v, "PcBezel", new Vector3(px, 1.45f, pz - 0.215f), new Vector3(0.60f, 0.46f, 0.01f), black);
            BlockoutKit.Box(v, "PcScreen", new Vector3(px, 1.45f, pz - 0.222f), new Vector3(0.54f, 0.40f, 0.01f), screenMat, false);
            BlockoutKit.Box(v, "PcNeck", new Vector3(px, 1.12f, pz - 0.02f), new Vector3(0.40f, 0.04f, 0.28f), beigeD);
            BlockoutKit.Box(v, "PcKeyboard", new Vector3(px, 0.995f, pz - 0.50f), new Vector3(0.50f, 0.03f, 0.16f), beigeD);
            BlockoutKit.Box(v, "PcKeys", new Vector3(px, 1.015f, pz - 0.50f), new Vector3(0.46f, 0.012f, 0.12f), black);
            var textGo = new GameObject("TerminalText");
            textGo.transform.SetParent(v, false);
            textGo.transform.localPosition = new Vector3(px, 1.45f, pz - 0.235f);
            var screenText = textGo.AddComponent<TMPro.TextMeshPro>();
            screenText.font = UiFonts.Mono;
            screenText.rectTransform.sizeDelta = new Vector2(0.50f, 0.36f);
            screenText.fontSize = 0.34f;
            screenText.enableAutoSizing = true;
            screenText.fontSizeMin = 0.16f;
            screenText.fontSizeMax = 0.34f;
            screenText.alignment = TMPro.TextAlignmentOptions.TopLeft;
            screenText.textWrappingMode = TMPro.TextWrappingModes.Normal;
            screenText.overflowMode = TMPro.TextOverflowModes.Truncate;
            screenText.color = new Color(0.43f, 1f, 0.54f);
            screenText.text = "MISCHPRÜFER 1.0";
            var terminal = v.gameObject.AddComponent<MixingTerminal>();
            var tso = new UnityEditor.SerializedObject(terminal);
            tso.FindProperty("screen").objectReferenceValue = screenText;
            tso.ApplyModifiedPropertiesWithoutUndo();
            BuildRecipeCard(terminal, px, pz);

            // Serum-Regal mit 6 Plätzen (Fläschchen je nach Regal sichtbar) ganz rechts auf dem langen Tisch
            const float RackX = 3.95f;
            LookDevKit.Box(v, "Rack", new Vector3(RackX, 1.25f, -0.15f), new Vector3(0.5f, 0.05f, 0.95f), LookDevMaterials.SteelDark);
            foreach (float z in new[] { -0.6f, 0.3f })
                LookDevKit.Box(v, "RackPost", new Vector3(RackX, 1.1f, z), new Vector3(0.05f, 0.3f, 0.05f), LookDevMaterials.SteelDark);
            var vials = new Renderer[6];
            for (int i = 0; i < 6; i++)
            {
                var vial = BlockoutKit.Cyl(v, "Vial_" + i, new Vector3(RackX - 0.12f + (i % 2) * 0.24f, 1.43f, 0.18f - (i / 2) * 0.3f), 0.07f, 0.3f, M.LampGreen, false);
                vial.SetActive(false);
                vials[i] = vial.GetComponent<Renderer>();
            }

            // Plane zum Abdecken des Regals während der Kontrolle (GDD 9)
            var cover = LookDevCloth.BuildRackCover(v, new Vector3(RackX, 1.66f, -0.15f), new Vector3(0.62f, 0.68f, 1.08f));
            v.gameObject.AddComponent<RackCover>().Setup(cover);

            // Bedienelemente: 3 Hebel direkt vor ihren Tanks (+1 Dosis), roter Pilztaster MISCHEN, roter Pilztaster RESET
            var knobs = new[] { M.KnobA, M.KnobB, M.KnobC };
            string[] leverKeys = { "ui.signs.leverA", "ui.signs.leverB", "ui.signs.leverC" };
            var handles = new Transform[3];
            var lamps = new Renderer[3 * MixingControls.LampsPerLever];
            for (int i = 0; i < 3; i++)
            {
                float lx = MixingControls.LeverX[i];
                LookDevKit.Box(v, "LeverBase_" + "ABC"[i], new Vector3(lx, 0.97f, -0.6f), new Vector3(0.3f, 0.08f, 0.16f), LookDevMaterials.SteelDark);
                LookDevKit.Cyl(v, "LeverAxle_" + "ABC"[i], new Vector3(lx, 1.02f, -0.6f), 0.03f, 0.05f, LookDevMaterials.Brass, null, true, 16);
                LookDevKit.Label(v, "LeverLabel_" + "ABC"[i], leverKeys[i], new Vector3(lx, 0.975f, -0.684f), 0.7f, M.Hex("#F2E6C0"));
                var h = BlockoutKit.Group(v, "LeverHandle_" + "ABC"[i], new Vector3(lx, 1.03f, -0.6f));
                LookDevKit.Cyl(h, "Stick", new Vector3(0f, 0.1f, 0f), 0.018f, 0.2f, LookDevMaterials.Chrome, null, false, 12);
                BlockoutKit.Sphere(h, "Knob", new Vector3(0f, 0.22f, 0f), 0.05f, knobs[i], false);
                h.localRotation = Quaternion.Euler(25f, 0f, 0f);
                handles[i] = h;
                // Lampenreihe auf der Tischfront (über den Klappen), eine Lampe je Dosis, mittig unter dem Hebel
                for (int k = 0; k < MixingControls.LampsPerLever; k++)
                {
                    float lampX = lx + (k - (MixingControls.LampsPerLever - 1) * 0.5f) * 0.07f;
                    var lamp = BlockoutKit.Box(v, "Lamp_" + "ABC"[i] + k, new Vector3(lampX, 0.855f, -0.712f), new Vector3(0.05f, 0.05f, 0.02f), M.LampGreen, false);
                    lamps[i * MixingControls.LampsPerLever + k] = lamp.GetComponent<Renderer>();
                }
            }
            var btnRed = BlockoutKit.Emissive("MixButtonRed", M.Hex("#D91212"), 0.8f, false);
            var btnYellow = BlockoutKit.Mat("MixButtonRing", M.Hex("#E6BF1A"), 0.2f, 0.5f);
            var startBtn = MushroomButton(v, "Start", new Vector3(MixingControls.StartX, 0.96f, -0.52f), 0.105f, btnRed, btnYellow);
            LookDevKit.Label(v, "StartLabel", "ui.signs.leverStart", new Vector3(MixingControls.StartX, 0.975f, -0.704f), 0.55f, M.Hex("#F2E6C0"));
            MushroomButton(v, "Reset", new Vector3(MixingControls.ResetX, 0.96f, -0.52f), 0.085f, btnRed, btnYellow);
            LookDevKit.Label(v, "ResetLabel", "ui.signs.leverReset", new Vector3(MixingControls.ResetX, 0.975f, -0.704f), 0.45f, M.Hex("#F2E6C0"));

            // Eigenes gläsernes Vor-Mischgefäß direkt hinter dem MISCHEN-Knopf (D192):
            // Füllt sich live beim Ziehen der Hebel, wechselt Farbe & Helligkeit je nach Serum und blubbert!
            var pmPos = new Vector3(MixingControls.StartX, 0.96f, 0.16f);
            var pm = BlockoutKit.Group(v, "PreMixVessel", pmPos);
            LookDevKit.Cyl(pm, "Base", new Vector3(0f, 0.045f, 0f), 0.25f, 0.09f, LookDevMaterials.SteelDark, null, true, 24);
            LookDevKit.BoltCircle(pm, 0.21f, 0.092f, 8, LookDevMaterials.Brass, true, 0.012f);
            var pmGlass = LookDevKit.Obj(pm, "Glass", LookDevKit.Ring(0.195f, 0.215f, 0.72f, 32), new Vector3(0f, 0.45f, 0f), LookDevMaterials.GlassTank, null, true, false);
            pmGlass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                float r = a * Mathf.Deg2Rad;
                LookDevKit.Cyl(pm, "Rod", new Vector3(Mathf.Cos(r) * 0.225f, 0.45f, Mathf.Sin(r) * 0.225f), 0.012f, 0.76f, LookDevMaterials.Chrome, null, true, 8);
            }
            LookDevKit.Cyl(pm, "TopRim", new Vector3(0f, 0.83f, 0f), 0.24f, 0.04f, LookDevMaterials.Brass, null, true, 24);
            // Verbindungsrohr rüber zum Stahl-Mischkessel
            LookDevKit.Cyl(pm, "FeedPipe", new Vector3(0.32f, 0.24f, -0.22f), 0.032f, 0.62f, LookDevMaterials.SteelDark, new Vector3(0f, 34f, 90f), true, 10);
            var pmPivot = BlockoutKit.Group(pm, "LiquidPivot", new Vector3(0f, 0.095f, 0f));
            var pmLiquid = LookDevKit.Cyl(pmPivot, "Liquid", new Vector3(0f, 0.34f, 0f), 0.178f, 0.68f, M.LampGreen, null, false, 28);
            pmLiquid.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pmLiquid.SetActive(false);
            var pmBubbles = LookDevChamberFx.Emitter(pm, "PreMixBubbles", new Vector3(0f, 0.16f, 0f), LookDevMaterials.Slime,
                new Color(0.75f, 1f, 0.8f, 0.85f), 0.55f, 0.95f, 0.35f, 0.85f, 0.022f, 0.055f, -0.25f,
                ParticleSystemShapeType.Circle, new Vector3(0.14f, 0.14f, 0.02f), 1.15f);
            pmBubbles.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);

            var vis = v.gameObject.AddComponent<MixingStationVisuals>();
            var so = new UnityEditor.SerializedObject(vis);
            var hp = so.FindProperty("leverHandles");
            hp.arraySize = 3;
            for (int i = 0; i < 3; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = handles[i];
            var lp = so.FindProperty("doseLamps");
            lp.arraySize = lamps.Length;
            for (int i = 0; i < lamps.Length; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            so.FindProperty("startLamp").objectReferenceValue = startBtn.Find("Cap").GetComponent<Renderer>();
            so.FindProperty("stirrer").objectReferenceValue = stirrer;
            so.FindProperty("bowlLiquid").objectReferenceValue = bowlLiquid.GetComponent<Renderer>();
            var tanks = so.FindProperty("tankLiquids");
            tanks.arraySize = 3;
            for (int i = 0; i < 3; i++) tanks.GetArrayElementAtIndex(i).objectReferenceValue = v.Find("Tank_" + "ABC"[i] + "/Liquid");
            var vp = so.FindProperty("vials");
            vp.arraySize = 6;
            for (int i = 0; i < 6; i++) vp.GetArrayElementAtIndex(i).objectReferenceValue = vials[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // Schlauchfluss: Tropfen wandern beim Mischen von den benutzten Tanks zum Kessel
            var flow = v.gameObject.AddComponent<MixingHoseFlow>();
            var fso = new UnityEditor.SerializedObject(flow);
            var fh = fso.FindProperty("hoses");
            fh.arraySize = 3;
            for (int i = 0; i < 3; i++) fh.GetArrayElementAtIndex(i).objectReferenceValue = hoses[i];
            fso.ApplyModifiedPropertiesWithoutUndo();

            // Juice (MixingJuice): Dampf, Funken, Rauch, Lichter, rote Warnlampe auf dem Kessel
            var bubbles = LookDevChamberFx.Emitter(v, "JuiceBubbles", vc + new Vector3(0f, 1.8f, 0f), LookDevMaterials.Steam, new Color(1f, 1f, 1f, 0.85f),
                0.5f, 0.9f, 0.15f, 0.35f, 0.03f, 0.07f, -0.05f, ParticleSystemShapeType.Sphere, Vector3.one * 0.2f, 1.2f);
            var sparks = LookDevChamberFx.Emitter(v, "JuiceSparks", vc + new Vector3(0f, 1.85f, -0.1f), LookDevMaterials.FireAdd, new Color(1f, 0.95f, 0.6f, 1f),
                0.4f, 0.8f, 1.5f, 3.5f, 0.04f, 0.09f, 1f, ParticleSystemShapeType.Sphere, Vector3.one * 0.15f, 0.3f);
            var smoke = LookDevChamberFx.Emitter(v, "JuiceSmoke", vc + new Vector3(0f, 1.9f, 0f), LookDevMaterials.SmokeDark, new Color(1f, 1f, 1f, 0.7f),
                1f, 1.6f, 0.3f, 0.8f, 0.15f, 0.3f, -0.1f, ParticleSystemShapeType.Sphere, Vector3.one * 0.2f, 2.5f);
            var bowlLight = new GameObject("JuiceBowlLight").AddComponent<Light>();
            bowlLight.transform.SetParent(v, false);
            bowlLight.transform.localPosition = wc + new Vector3(0f, 0f, -0.2f);
            bowlLight.type = LightType.Point;
            bowlLight.range = 2.5f;
            bowlLight.shadows = LightShadows.None;
            bowlLight.intensity = 0f;
            bowlLight.lightmapBakeType = LightmapBakeType.Realtime;
            var warnLamp = BlockoutKit.Cyl(v, "JuiceWarnLamp", vc + new Vector3(0.28f, 1.78f, 0f), 0.08f, 0.1f, M.StopButton, false);
            var warnLight = new GameObject("JuiceWarnLight").AddComponent<Light>();
            warnLight.transform.SetParent(v, false);
            warnLight.transform.localPosition = vc + new Vector3(0.28f, 2.4f, -0.15f);
            warnLight.type = LightType.Point;
            warnLight.color = new Color(1f, 0.15f, 0.1f);
            warnLight.range = 5f;
            warnLight.shadows = LightShadows.None;
            warnLight.intensity = 0f;
            warnLight.lightmapBakeType = LightmapBakeType.Realtime;

            var juice = v.gameObject.AddComponent<MixingJuice>();
            var jso = new UnityEditor.SerializedObject(juice);
            var kp = jso.FindProperty("leverKnobs");
            kp.arraySize = 3;
            for (int i = 0; i < 3; i++) kp.GetArrayElementAtIndex(i).objectReferenceValue = handles[i].Find("Knob");
            jso.FindProperty("startButton").objectReferenceValue = startBtn;
            jso.FindProperty("flatLiquid").boolValue = true;
            jso.FindProperty("bubbles").objectReferenceValue = bubbles;
            jso.FindProperty("sparks").objectReferenceValue = sparks;
            jso.FindProperty("smoke").objectReferenceValue = smoke;
            jso.FindProperty("bowlLight").objectReferenceValue = bowlLight;
            jso.FindProperty("warnLight").objectReferenceValue = warnLight;
            jso.FindProperty("warnLamp").objectReferenceValue = warnLamp.GetComponent<Renderer>();
            jso.FindProperty("preMixLiquid").objectReferenceValue = pmLiquid.GetComponent<Renderer>();
            jso.FindProperty("preMixPivot").objectReferenceValue = pmPivot;
            jso.FindProperty("preMixBubbles").objectReferenceValue = pmBubbles;
            jso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Dicker roter Pilztaster mit gelbem Warnring und Metallsockel. "Cap" (rot) senkt sich beim Drücken, der Sockel bleibt stehen.</summary>
        static Transform MushroomButton(Transform v, string name, Vector3 pos, float r, Material red, Material yellow)
        {
            var steel = LookDevMaterials.SteelFrame;
            LookDevKit.Cyl(v, name + "Ring", pos + new Vector3(0f, 0.012f, 0f), r * 1.35f, 0.024f, yellow, null, true, 32);
            LookDevKit.Cyl(v, name + "Base", pos + new Vector3(0f, 0.035f, 0f), r * 1.1f, 0.05f, LookDevMaterials.SteelDark, null, true, 32);
            LookDevKit.Cyl(v, name + "Collar", pos + new Vector3(0f, 0.07f, 0f), r * 0.85f, 0.04f, steel, null, true, 32);
            var cap = BlockoutKit.Group(v, name + "Button", pos);
            LookDevKit.Cyl(cap, "Stem", new Vector3(0f, 0.10f, 0f), r * 0.725f, 0.06f, red, null, false, 32);
            var dome = BlockoutKit.Sphere(cap, "Cap", new Vector3(0f, 0.13f, 0f), 0.5f, red, false);
            dome.transform.localScale = new Vector3(r * 1.45f, 0.085f, r * 1.45f);
            return cap;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
        }


        /// <summary>Fernseher wie Bild 08: Direktor links, Parolen rechts auf blauem Feld, schwerer Rahmen mit Schrauben.</summary>
        static void Tv(Transform v)
        {
            LookDevKit.Box(v, "Frame", new Vector3(0f, 0f, 0.1f), new Vector3(5.7f, 3.6f, 0.4f), LookDevMaterials.SteelDark);
            LookDevKit.Box(v, "Bezel", new Vector3(0f, 0f, -0.11f), new Vector3(5.4f, 3.3f, 0.04f), LookDevMaterials.Rubber);
            // Direktor aus animierten Ebenen (LookDevDirector); die Körperebene ist die Bildschirmfläche
            var rig = LookDevDirector.Build(v, new Vector3(-0.85f, 0f, -0.14f), new Vector2(3.4f, 3.1f));
            rig.transform.Find("Body").name = "Screen";
            LookDevKit.Plane(v, "SloganPanel", new Vector3(1.7f, 0f, -0.14f), new Vector2(1.7f, 3.1f), LookDevMaterials.ScreenBlue);
            LookDevKit.Label(v, "Slogan", "ui.signs.tvSlogan", new Vector3(1.7f, 0f, -0.16f), 2.5f, M.Hex("#DDE8FF"));
            LookDevKit.Bolts(v, new Vector3(-2.7f, 1.68f, -0.11f), new Vector3(2.7f, 1.68f, -0.11f), 12, Vector3.back, LookDevMaterials.Brass, 0.02f);
            LookDevKit.Bolts(v, new Vector3(-2.7f, -1.68f, -0.11f), new Vector3(2.7f, -1.68f, -0.11f), 12, Vector3.back, LookDevMaterials.Brass, 0.02f);
            foreach (var x in new[] { -2.2f, 2.2f })
                LookDevKit.Cyl(v, "Hanger", new Vector3(x, 2.4f, 0.1f), 0.04f, 1.6f, LookDevMaterials.SteelDark, null, true, 8);

            var lightGo = new GameObject("TvLight");
            lightGo.transform.SetParent(v, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.2f, -1.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = M.Hex("#FF6A50");
            light.intensity = 1.5f;
            light.range = 8f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;

            // Direktor spricht über das Parolenfeld, flackert bei hoher Wut (Phase 6)
            var slogan = v.Find("Slogan").GetComponentInChildren<TMPro.TMP_Text>();
            // wackelt bei Wut (TvDirectorFx), daher nicht statisch
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            v.gameObject.AddComponent<TvDirectorFx>().Setup(rig.transform.Find("Screen").GetComponent<Renderer>(), slogan, light, rig);
        }

        static void AngerScale(Transform v)
        {
            LookDevKit.Box(v, "Back", new Vector3(0f, 0f, 0.03f), new Vector3(0.62f, 2.5f, 0.05f), LookDevMaterials.SteelDark);
            BlockoutKit.Quad(v, "Scale", new Vector3(0f, 0f, -0.01f), new Vector2(0.5f, 2.3f), LookDevMaterials.Rubber, false);
            // Füllung wächst von unten (Pivot an der Unterkante)
            var pivot = BlockoutKit.Group(v, "FillPivot", new Vector3(0f, -1.12f, -0.02f));
            var fill = LookDevKit.Plane(pivot, "Fill", new Vector3(0f, 1.12f, 0f), new Vector2(0.42f, 2.24f), FillMat(), null, false);
            pivot.localScale = new Vector3(1f, 0.001f, 1f);
            foreach (float y in new[] { -0.36f, 0.38f })
                LookDevKit.Box(v, "TierMark", new Vector3(0f, y, -0.025f), new Vector3(0.5f, 0.02f, 0.01f), LookDevMaterials.CreamPlate);
            v.gameObject.AddComponent<AngerScaleFx>().Setup(pivot, fill.GetComponent<Renderer>());
            LookDevKit.Bolts(v, new Vector3(-0.27f, 1.2f, -0.005f), new Vector3(0.27f, 1.2f, -0.005f), 2, Vector3.back, LookDevMaterials.Brass, 0.015f);
            LookDevKit.Bolts(v, new Vector3(-0.27f, -1.2f, -0.005f), new Vector3(0.27f, -1.2f, -0.005f), 2, Vector3.back, LookDevMaterials.Brass, 0.015f);
        }

        /// <summary>Plantafel wie Bild 08: drei Felder (Milch, Eier, Fleisch) mit Wachstumsbalken, rote Leiste mit Parole.</summary>
        static void PlanBoard(Transform v)
        {
            LookDevKit.Box(v, "Frame", new Vector3(0f, -0.25f, 0.05f), new Vector3(5.3f, 2.0f, 0.2f), LookDevMaterials.SteelDark);
            LookDevKit.Plane(v, "Panels", new Vector3(0f, -0.05f, -0.06f), new Vector2(5.0f, 1.45f), LookDevMaterials.PlanBoardCrop);
            var keys = new[] { "ui.signs.planBoardMilk", "ui.signs.planBoardEggs", "ui.signs.planBoardMeat" };
            for (int i = 0; i < 3; i++)
                LookDevKit.Label(v, "Title_" + i, keys[i], new Vector3((i - 1) * 1.667f, 0.5f, -0.07f), 1.5f, M.Hex("#2A2119"));
            LookDevKit.Box(v, "SloganBar", new Vector3(0f, -1.0f, -0.04f), new Vector3(5.0f, 0.36f, 0.03f), LookDevMaterials.RedPaint);
            LookDevKit.Label(v, "Slogan", "ui.signs.planSlogan", new Vector3(0f, -1.0f, -0.06f), 1.5f, M.CreamText);
            LookDevKit.Bolts(v, new Vector3(-2.55f, 0.68f, -0.055f), new Vector3(2.55f, 0.68f, -0.055f), 10, Vector3.back, LookDevMaterials.Brass, 0.016f);

            // Live-Anzeige: Ist/Soll und Balken je Ware (Phase 6)
            var values = new TMPro.TMP_Text[3];
            var fills = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.667f;
                LookDevKit.Box(v, "BarBg_" + i, new Vector3(x, -0.63f, -0.075f), new Vector3(1.4f, 0.12f, 0.01f), LookDevMaterials.Rubber);
                var pivot = BlockoutKit.Group(v, "BarPivot_" + i, new Vector3(x - 0.68f, -0.63f, -0.085f));
                LookDevKit.Plane(pivot, "Fill", new Vector3(0.68f, 0f, 0f), new Vector2(1.36f, 0.09f), FillMat(), null, false);
                pivot.localScale = new Vector3(0.001f, 1f, 1f);
                fills[i] = pivot;
                var label = LookDevKit.Label(v, "Value_" + i, "ui.signs.planBoardMilk", new Vector3(x, -0.47f, -0.08f), 1.1f, M.Hex("#2A2119"));
                values[i] = label.GetComponentInChildren<TMPro.TMP_Text>();
                Object.DestroyImmediate(label.GetComponent<StationSign>());
                values[i].text = "–";
                values[i].rectTransform.sizeDelta = new Vector2(1.5f, 0.2f);
            }
            v.gameObject.AddComponent<PlanBoardFx>().Setup(values, fills);
        }

        /// <summary>Tafel „Lage der Nation“ am Laufsteg (D157, statt Spielwerte im HUD): Nahrung, Volk, Umwelt mit Zahl und Balken.</summary>
        static void WorldBoard(Transform v)
        {
            var ink = M.Hex("#2A2119");
            LookDevKit.Box(v, "Frame", new Vector3(0f, 0f, 0.05f), new Vector3(2.9f, 2.4f, 0.2f), LookDevMaterials.SteelDark);
            LookDevKit.Plane(v, "Panel", new Vector3(0f, -0.18f, -0.06f), new Vector2(2.7f, 1.85f), LookDevMaterials.CreamPlate);
            LookDevKit.Box(v, "TitleBar", new Vector3(0f, 0.95f, -0.04f), new Vector3(2.7f, 0.4f, 0.03f), LookDevMaterials.RedPaint);
            LookDevKit.Label(v, "Title", "ui.signs.worldBoard", new Vector3(0f, 0.95f, -0.06f), 2.4f, M.CreamText);
            string[] keys = { "ui.signs.worldFood", "ui.signs.worldPop", "ui.signs.worldEnv" };
            var values = new TMPro.TMP_Text[3];
            var fills = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 0.5f - i * 0.58f;
                LookDevKit.Label(v, "Label_" + i, keys[i], new Vector3(-0.55f, y, -0.07f), 2.2f, ink);
                var label = LookDevKit.Label(v, "Value_" + i, keys[i], new Vector3(0.9f, y, -0.07f), 2.2f, ink);
                values[i] = label.GetComponentInChildren<TMPro.TMP_Text>();
                Object.DestroyImmediate(label.GetComponent<StationSign>());
                values[i].text = "–";
                values[i].rectTransform.sizeDelta = new Vector2(0.8f, 0.3f);
                LookDevKit.Box(v, "BarBg_" + i, new Vector3(0f, y - 0.24f, -0.075f), new Vector3(2.3f, 0.14f, 0.01f), LookDevMaterials.Rubber);
                var pivot = BlockoutKit.Group(v, "BarPivot_" + i, new Vector3(-1.13f, y - 0.24f, -0.085f));
                LookDevKit.Plane(pivot, "Fill", new Vector3(1.13f, 0f, 0f), new Vector2(2.26f, 0.1f), FillMat(), null, false);
                pivot.localScale = new Vector3(0.001f, 1f, 1f);
                fills[i] = pivot;
            }
            LookDevKit.Bolts(v, new Vector3(-1.38f, 1.13f, -0.055f), new Vector3(1.38f, 1.13f, -0.055f), 2, Vector3.back, LookDevMaterials.Brass, 0.016f);
            LookDevKit.Bolts(v, new Vector3(-1.38f, -1.13f, -0.055f), new Vector3(1.38f, -1.13f, -0.055f), 2, Vector3.back, LookDevMaterials.Brass, 0.016f);
            v.gameObject.AddComponent<WorldBoardFx>().Setup(values, fills);
        }

        /// <summary>Whiteboard im Lager (D157, statt Chips im HUD): Bestand je Serum mit Farbpunkt, Gegenmittel, Regal.</summary>
        static void SerumBoard(Transform v)
        {
            // Dunkle sowjetische Stahl-/Kreidetafel statt grell-weißem Whiteboard (D203)
            var textCol = M.CreamText;
            LookDevKit.Box(v, "Frame", new Vector3(0f, 0f, 0.025f), new Vector3(2.14f, 1.54f, 0.06f), LookDevMaterials.SteelDark);
            LookDevKit.Plane(v, "Board", new Vector3(0f, 0f, -0.01f), new Vector2(1.98f, 1.38f), BlockoutKit.Mat("LD_ChalkBoard", M.Hex("#18201B"), 0f, 0.18f));
            LookDevKit.Box(v, "HeaderBar", new Vector3(0f, 0.53f, -0.015f), new Vector3(1.94f, 0.24f, 0.01f), LookDevMaterials.RedPaint);
            LookDevKit.Label(v, "Title", "ui.signs.serumBoard", new Vector3(0f, 0.53f, -0.025f), 1.65f, M.Gold);
            LookDevKit.Box(v, "Tray", new Vector3(0f, -0.76f, -0.06f), new Vector3(1.96f, 0.045f, 0.11f), LookDevMaterials.SteelFrame);
            LookDevKit.Bolts(v, new Vector3(-0.98f, 0.68f, -0.012f), new Vector3(0.98f, 0.68f, -0.012f), 2, Vector3.back, LookDevMaterials.Brass, 0.02f);
            LookDevKit.Bolts(v, new Vector3(-0.98f, -0.68f, -0.012f), new Vector3(0.98f, -0.68f, -0.012f), 2, Vector3.back, LookDevMaterials.Brass, 0.02f);
            var lines = new TMPro.TMP_Text[5];
            var dots = new Renderer[3];
            for (int i = 0; i < 5; i++)
            {
                float y = 0.24f - i * 0.21f;
                var label = LookDevKit.Label(v, "Line_" + i, "ui.signs.serumBoard", new Vector3(0.12f, y, -0.02f), 1.25f, textCol);
                lines[i] = label.GetComponentInChildren<TMPro.TMP_Text>();
                Object.DestroyImmediate(label.GetComponent<StationSign>());
                lines[i].alignment = TMPro.TextAlignmentOptions.Left;
                lines[i].rectTransform.sizeDelta = new Vector2(1.5f, 0.2f);
                lines[i].text = "–";
                if (i < 3)
                    dots[i] = BlockoutKit.Sphere(v, "Dot_" + i, new Vector3(-0.78f, y, -0.03f), 0.055f, LookDevMaterials.WhitePaint, false).GetComponent<Renderer>();
            }
            v.gameObject.AddComponent<SerumBoardFx>().Setup(lines, dots);
        }

        static Material FillMat() => BlockoutKit.Emissive("LD_GaugeFill", M.Hex("#FFFFFF"), 1.2f, false);

        /// <summary>Klonanlage im Look-Material (Stahl, Messing, roter Lack) + physische Kuh-/Huhn-Knöpfe (D171).</summary>
        static void CloneLook(Transform v)
        {
            LookDevKit.Cyl(v, "Machine", new Vector3(0f, 7.4f, 0f), 1.05f, 1.7f, LookDevMaterials.SteelPanel, null, true, 32);
            LookDevKit.Cyl(v, "RedBand", new Vector3(0f, 6.5f, 0f), 1.13f, 0.28f, LookDevMaterials.RedPaint, null, true, 32);
            LookDevKit.BoltCircle(v, 1.13f, 6.5f, 24, LookDevMaterials.Brass, false, 0.02f);
            LookDevKit.Obj(v, "Tube", LookDevKit.Ring(0.58f, 0.62f, 6.0f, 48), new Vector3(0f, 3.4f, 0f), LookDevMaterials.GlassClear, null, true, false);
            LookDevKit.Cyl(v, "Foot", new Vector3(0f, 0.2f, 0f), 0.85f, 0.4f, LookDevMaterials.SteelFrame, null, true, 32);
            foreach (var y in new[] { 0.5f, 6.3f })
                BlockoutKit.MeshObj(v, "BrassRing", MeshFactory.Torus(0.64f, 0.05f), new Vector3(0f, y, 0f), LookDevMaterials.Brass);
            LookDevKit.Cyl(v, "TopPipe", new Vector3(0f, 8.4f, 0f), 0.12f, 0.6f, LookDevMaterials.SteelDark);
            var lampGo = BlockoutKit.Sphere(v, "Lamp", new Vector3(0f, 6.5f, -1.13f), 0.13f, M.LampGreen, false);
            // Doppeltes „Plate“-Schild entfernt (Station_clone trägt bereits sein Haupt-Schild, D200)

            // Animierter Klon-Energiestrahl, 3 Scan-Ringe, Klon-Licht & Dampfstoß (D188)
            var beamMat = LookDevKit.Glass("LD_CloneBeam", new Color(0.24f, 0.96f, 0.78f, 0.14f), 0.85f);
            beamMat.EnableKeyword("_EMISSION");
            beamMat.SetColor("_EmissionColor", M.Hex("#3DF5C7") * 0.45f);
            var beamGo = BlockoutKit.Cyl(v, "CloneBeam", new Vector3(0f, 3.4f, 0f), 0.44f, 5.8f, beamMat, false);
            BlockoutKit.CastShadows(beamGo, false);
            var ringMat = BlockoutKit.Emissive("LD_CloneRing", M.Hex("#52FFE0"), 2.0f, false);
            var scanRings = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var ring = BlockoutKit.MeshObj(v, "EnergyRing_" + i, MeshFactory.Torus(0.54f, 0.035f), new Vector3(0f, 1.5f + i * 2.0f, 0f), ringMat, false);
                BlockoutKit.CastShadows(ring, false);
                scanRings[i] = ring.transform;
            }
            var cLightGo = new GameObject("CloneLight");
            cLightGo.transform.SetParent(v, false);
            cLightGo.transform.localPosition = new Vector3(0f, 2.4f, -0.5f);
            var cLight = cLightGo.AddComponent<Light>();
            cLight.type = LightType.Point;
            cLight.color = M.Hex("#3DF5C7");
            cLight.intensity = 0f;
            cLight.range = 8.5f;
            cLight.shadows = LightShadows.None;
            cLight.enabled = false;
            var burst = LookDevChamberFx.Emitter(v, "CloneBurst", new Vector3(0f, 0.75f, 0f), LookDevMaterials.Steam,
                new Color(0.55f, 1f, 0.9f, 0.78f), 0.7f, 1.2f, 1.4f, 3.2f, 0.22f, 0.65f, -0.1f,
                ParticleSystemShapeType.Sphere, new Vector3(0.65f, 0.15f, 0.65f), 2.1f);
            v.gameObject.AddComponent<CloneFx>().Setup(
                beamGo.GetComponent<Renderer>(), beamGo.transform, scanRings, lampGo.GetComponent<Renderer>(), cLight, burst);

            // Physisches Klon-Bedienpult vor dem Förderband (z = -1.55) mit um 60° nach vorn gekippter Knopfplatte (D175)
            var con = BlockoutKit.Group(v, "CloneConsole", new Vector3(0f, 0f, -1.55f));
            LookDevKit.Box(con, "Pedestal", new Vector3(0f, 0.45f, 0.08f), new Vector3(1.55f, 0.9f, 0.56f), LookDevMaterials.SteelPanel);
            LookDevKit.Box(con, "Kick", new Vector3(0f, 0.06f, -0.205f), new Vector3(1.55f, 0.12f, 0.02f), LookDevMaterials.Hazard);

            // Um 60° nach vorn zum Spieler geneigte Bedienplatte (direkt lesbare Kuh-/Huhn-Knöpfe)
            var slope = BlockoutKit.Group(con, "DeskSlope", new Vector3(0f, 1.04f, -0.14f));
            slope.localEulerAngles = new Vector3(-60f, 0f, 0f);
            LookDevKit.Box(slope, "TopPlate", new Vector3(0f, 0f, 0f), new Vector3(1.64f, 0.07f, 0.72f), LookDevMaterials.SteelDark);

            // Linker Knopf: Kuh (einfaches, nicht detailliertes Kuh-Symbol)
            var cowG = BlockoutKit.Group(slope, "CowButton", new Vector3(CloneButton.CowLocalX, 0.035f, 0.04f));
            LookDevKit.Box(cowG, "Rim", new Vector3(0f, 0.03f, 0f), new Vector3(0.48f, 0.06f, 0.44f), LookDevMaterials.SteelFrame);
            var cowCap = BlockoutKit.Group(cowG, "Cap", new Vector3(0f, 0.09f, 0f));
            LookDevKit.Box(cowCap, "Pad", Vector3.zero, new Vector3(0.4f, 0.07f, 0.36f), LookDevMaterials.GreenPaint, null, false);
            LookDevKit.Box(cowCap, "IconBody", new Vector3(-0.02f, 0.042f, -0.01f), new Vector3(0.18f, 0.014f, 0.11f), LookDevMaterials.WhitePaint, null, false);
            LookDevKit.Box(cowCap, "IconSpot", new Vector3(-0.04f, 0.046f, 0.0f), new Vector3(0.065f, 0.01f, 0.06f), LookDevMaterials.Rubber, null, false);
            LookDevKit.Box(cowCap, "IconHead", new Vector3(0.1f, 0.042f, 0.02f), new Vector3(0.08f, 0.014f, 0.08f), LookDevMaterials.WhitePaint, null, false);
            LookDevKit.Box(cowCap, "IconHornL", new Vector3(0.11f, 0.042f, 0.075f), new Vector3(0.02f, 0.012f, 0.04f), LookDevMaterials.Brass, null, false);
            LookDevKit.Box(cowCap, "IconHornR", new Vector3(0.07f, 0.042f, 0.075f), new Vector3(0.02f, 0.012f, 0.04f), LookDevMaterials.Brass, null, false);
            LookDevKit.Label(slope, "CowLabel", "ui.signs.cloneCow", new Vector3(CloneButton.CowLocalX, 0.045f, -0.25f), 1.15f, M.CreamText, new Vector3(90f, 0f, 0f));

            // Rechter Knopf: Huhn (einfaches, nicht detailliertes Huhn-Symbol)
            var henG = BlockoutKit.Group(slope, "HenButton", new Vector3(CloneButton.HenLocalX, 0.035f, 0.04f));
            LookDevKit.Box(henG, "Rim", new Vector3(0f, 0.03f, 0f), new Vector3(0.48f, 0.06f, 0.44f), LookDevMaterials.SteelFrame);
            var henCap = BlockoutKit.Group(henG, "Cap", new Vector3(0f, 0.09f, 0f));
            LookDevKit.Box(henCap, "Pad", Vector3.zero, new Vector3(0.4f, 0.07f, 0.36f), LookDevMaterials.Brass, null, false);
            LookDevKit.Box(henCap, "IconBody", new Vector3(-0.02f, 0.042f, -0.02f), new Vector3(0.15f, 0.014f, 0.11f), LookDevMaterials.WhitePaint, null, false);
            LookDevKit.Box(henCap, "IconHead", new Vector3(0.075f, 0.042f, 0.035f), new Vector3(0.07f, 0.014f, 0.07f), LookDevMaterials.WhitePaint, null, false);
            LookDevKit.Box(henCap, "IconComb", new Vector3(0.07f, 0.042f, 0.082f), new Vector3(0.05f, 0.014f, 0.03f), LookDevMaterials.RedPaint, null, false);
            LookDevKit.Box(henCap, "IconBeak", new Vector3(0.125f, 0.042f, 0.035f), new Vector3(0.04f, 0.012f, 0.025f), LookDevMaterials.RailYellow, null, false);
            LookDevKit.Label(slope, "HenLabel", "ui.signs.cloneHen", new Vector3(CloneButton.HenLocalX, 0.045f, -0.25f), 1.15f, M.CreamText, new Vector3(90f, 0f, 0f));
        }

        static void AddCloneButton(GameObject root, string id, AnimalKind kind, string capPath)
        {
            var c = root.AddComponent<CloneButton>();
            c.SetStationId(id);
            c.Setup(kind, root.transform.Find(capPath));
        }

        static void AddPultControl(GameObject root, string id, PultControl.Kind kind, Transform cap = null)
        {
            var c = root.AddComponent<PultControl>();
            c.SetStationId(id);
            c.Setup(kind, cap);
        }
    }
}
