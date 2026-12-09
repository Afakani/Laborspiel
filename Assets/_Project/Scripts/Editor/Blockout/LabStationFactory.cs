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
                case "processing": LookDevMachines.Processing(v); break;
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
                // Nebenzimmer: Möbel baut LookDevRooms, hier nur die Interaktion
                case "canteen":
                case "coat":
                case "bed":
                case "desk": break;
                default: BlockoutKit.Box(v, "Placeholder", new Vector3(0f, s.Size.y * 0.5f, 0f), s.Size, M.SteelDark); break;
            }

            // Kollider: an der Wand hängende Teile (y > 0) sind um ihren Ursprung zentriert, sonst steht der Kollider auf dem Boden
            var col = root.AddComponent<BoxCollider>();
            col.size = s.Size;
            col.center = s.y > 0f ? Vector3.zero : new Vector3(0f, s.Size.y * 0.5f, 0f);

            AddInteraction(root, s.id);

            if (!string.IsNullOrEmpty(s.signKey))
                BlockoutKit.Sign(root.transform, "Sign", s.signKey, new Vector3(0f, s.signHeight - s.y, SignOffsetZ(s.id)), 3.2f, SignColor(s.id), M.SignPlate, true);
            return root;
        }

        /// <summary>Interaktions-Komponente passend zur Station (Architektur 05: Scripts/Stations).</summary>
        static void AddInteraction(GameObject root, string id)
        {
            Interactable c;
            switch (id)
            {
                case "pult": c = root.AddComponent<ControlPanel>(); break;
                case "mixing":
                    c = root.AddComponent<MixingStation>();
                    // 3 Hebel, MISCHEN-Knopf, Reset
                    for (int i = 0; i < 3; i++) AddLever(root, id, MixingLever.Kind.Lever, i);
                    AddLever(root, id, MixingLever.Kind.Start, 0);
                    AddLever(root, id, MixingLever.Kind.Reset, 0);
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
                case "bed": c = root.AddComponent<Bunk>(); break;
                case "desk": c = root.AddComponent<DirectorDesk>(); break;
                default: return;
            }
            c.SetStationId(id);
        }

        static void AddLever(GameObject root, string id, MixingLever.Kind kind, int index)
        {
            var l = root.AddComponent<MixingLever>();
            l.SetStationId(id);
            l.Setup(kind, index);
        }

        /// <summary>Schild vor dem Rohr der Rohrpost, damit das Rohr es nicht durchschneidet.</summary>
        static float SignOffsetZ(string id) => id == "rohrpost" ? -0.45f : 0f;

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
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var shards = LookDevChamberFx.Emitter(v, "Shards", new Vector3(0f, 1.3f, 0f), LookDevMaterials.Steam, new Color(0.85f, 0.95f, 1f, 0.95f),
                0.5f, 1.0f, 2.5f, 4.5f, 0.03f, 0.07f, 1.4f, ParticleSystemShapeType.Sphere, new Vector3(0.3f, 0f, 0f), 0.6f);
            var acid = LookDevChamberFx.Emitter(v, "Acid", new Vector3(0f, 1.3f, 0f), LookDevMaterials.Slime, new Color(0.75f, 1f, 0.2f, 0.9f),
                0.5f, 0.9f, 1.5f, 3f, 0.08f, 0.16f, 1.2f, ParticleSystemShapeType.Sphere, new Vector3(0.3f, 0f, 0f), 0.5f);
            v.gameObject.AddComponent<PlanErfuellt.CentrifugeFx>().Setup(v.Find("Rotor"), v, v.Find("ControlPanel/Lamp/Bulb").GetComponent<Renderer>(), shards, acid);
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
            var col = v.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(b.center.x, 0.5f, (zStart + zEnd) * 0.5f);
            col.size = new Vector3(b.size.x + 0.2f, 1f, zEnd - zStart);
        }


        /// <summary>Mischstation im Look des Pults: Stahltisch, drei Glastanks mit Etiketten, Rührschale, Serum-Regal.</summary>
        static void Mixing(Transform v)
        {
            LookDevKit.Box(v, "Table", new Vector3(0f, 0.45f, -0.15f), new Vector3(2.9f, 0.9f, 1.1f), LookDevMaterials.SteelPanel);
            LookDevKit.Box(v, "Top", new Vector3(0f, 0.93f, -0.15f), new Vector3(3.0f, 0.06f, 1.2f), LookDevMaterials.SteelDark);
            LookDevKit.Box(v, "Kick", new Vector3(0f, 0.08f, -0.71f), new Vector3(2.9f, 0.16f, 0.02f), LookDevMaterials.Hazard);
            LookDevKit.Bolts(v, new Vector3(-1.4f, 0.93f, -0.755f), new Vector3(1.4f, 0.93f, -0.755f), 14, Vector3.back, LookDevMaterials.Brass, 0.014f);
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

            // Rührschale mit Arm und Motor
            var bowl = LookDevKit.Obj(v, "Bowl", LookDevKit.Lathe("MixBowl", new[] { new Vector2(0.12f, 0f), new Vector2(0.26f, 0.06f), new Vector2(0.32f, 0.3f), new Vector2(0.33f, 0.5f) }, 32, true),
                new Vector3(0.55f, 0.99f, -0.35f), LookDevMaterials.GlassTank, null, true, false);
            bowl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LookDevKit.Cyl(v, "BowlFoot", new Vector3(0.55f, 0.98f, -0.35f), 0.16f, 0.04f, LookDevMaterials.SteelDark, null, true, 24);
            var bowlLiquid = BlockoutKit.Cyl(v, "BowlLiquid", new Vector3(0.55f, 1.15f, -0.35f), 0.27f, 0.28f, M.LampGreen, false);
            bowlLiquid.SetActive(false);
            var stirrer = BlockoutKit.Group(v, "Stirrer", new Vector3(0.55f, 1.75f, -0.35f));
            LookDevKit.Cyl(stirrer, "Rod", new Vector3(0f, -0.35f, 0f), 0.02f, 0.8f, LookDevMaterials.Chrome, null, false, 8);
            LookDevKit.Box(stirrer, "Blade", new Vector3(0f, -0.7f, 0f), new Vector3(0.24f, 0.04f, 0.04f), LookDevMaterials.Chrome, null, false);
            LookDevKit.Box(v, "StirMotor", new Vector3(0.55f, 2.0f, -0.35f), new Vector3(0.34f, 0.28f, 0.34f), LookDevMaterials.GreenPaint);
            LookDevKit.Box(v, "StirArm", new Vector3(0.55f, 1.55f, 0.05f), new Vector3(0.08f, 0.9f, 0.08f), LookDevMaterials.SteelDark);
            LookDevKit.Box(v, "StirBeam", new Vector3(0.55f, 2.0f, -0.12f), new Vector3(0.08f, 0.08f, 0.42f), LookDevMaterials.SteelDark);

            // Serum-Regal mit 6 Plätzen (Fläschchen je nach Regal sichtbar)
            LookDevKit.Box(v, "Rack", new Vector3(1.2f, 1.25f, -0.15f), new Vector3(0.5f, 0.05f, 0.95f), LookDevMaterials.SteelDark);
            foreach (float z in new[] { -0.6f, 0.3f })
                LookDevKit.Box(v, "RackPost", new Vector3(1.2f, 1.1f, z), new Vector3(0.05f, 0.3f, 0.05f), LookDevMaterials.SteelDark);
            var vials = new Renderer[6];
            for (int i = 0; i < 6; i++)
            {
                var vial = BlockoutKit.Cyl(v, "Vial_" + i, new Vector3(1.08f + (i % 2) * 0.24f, 1.43f, 0.18f - (i / 2) * 0.3f), 0.07f, 0.3f, M.LampGreen, false);
                vial.SetActive(false);
                vials[i] = vial.GetComponent<Renderer>();
            }

            // Plane zum Abdecken des Regals während der Kontrolle (GDD 9)
            var cover = LookDevCloth.BuildRackCover(v, new Vector3(1.2f, 1.66f, -0.15f), new Vector3(0.62f, 0.68f, 1.08f));
            v.gameObject.AddComponent<RackCover>().Setup(cover);

            // Bedienelemente: 3 Hebel (+1 Dosis), Knopf MISCHEN, Reset (ersetzen das frühere Panel)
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
                // Lampenreihe auf der Tischfront (über den Klappen), eine Lampe je Dosis
                for (int k = 0; k < MixingControls.LampsPerLever; k++)
                {
                    float lampX = lx + (k - (MixingControls.LampsPerLever - 1) * 0.5f) * 0.07f;
                    var lamp = BlockoutKit.Box(v, "Lamp_" + "ABC"[i] + k, new Vector3(lampX, 0.855f, -0.712f), new Vector3(0.05f, 0.05f, 0.02f), M.LampGreen, false);
                    lamps[i * MixingControls.LampsPerLever + k] = lamp.GetComponent<Renderer>();
                }
            }
            LookDevKit.Box(v, "StartBase", new Vector3(MixingControls.StartX, 0.96f, -0.6f), new Vector3(0.3f, 0.06f, 0.2f), LookDevMaterials.SteelDark);
            var startBtn = BlockoutKit.Cyl(v, "StartButton", new Vector3(MixingControls.StartX, 1.0f, -0.6f), 0.08f, 0.04f, M.LampGreen, false);
            LookDevKit.Label(v, "StartLabel", "ui.signs.leverStart", new Vector3(MixingControls.StartX, 0.975f, -0.704f), 0.55f, M.Hex("#9DFF6A"));
            LookDevKit.Box(v, "ResetBase", new Vector3(MixingControls.ResetX, 0.96f, -0.6f), new Vector3(0.22f, 0.06f, 0.2f), LookDevMaterials.SteelDark);
            BlockoutKit.Cyl(v, "ResetButton", new Vector3(MixingControls.ResetX, 1.0f, -0.6f), 0.06f, 0.04f, M.StopButton, false);
            LookDevKit.Label(v, "ResetLabel", "ui.signs.leverReset", new Vector3(MixingControls.ResetX, 0.975f, -0.704f), 0.45f, M.Hex("#FF8A80"));

            var vis = v.gameObject.AddComponent<MixingStationVisuals>();
            var so = new UnityEditor.SerializedObject(vis);
            var hp = so.FindProperty("leverHandles");
            hp.arraySize = 3;
            for (int i = 0; i < 3; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = handles[i];
            var lp = so.FindProperty("doseLamps");
            lp.arraySize = lamps.Length;
            for (int i = 0; i < lamps.Length; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            so.FindProperty("startLamp").objectReferenceValue = startBtn.GetComponent<Renderer>();
            so.FindProperty("stirrer").objectReferenceValue = stirrer;
            so.FindProperty("bowlLiquid").objectReferenceValue = bowlLiquid.GetComponent<Renderer>();
            var tanks = so.FindProperty("tankLiquids");
            tanks.arraySize = 3;
            for (int i = 0; i < 3; i++) tanks.GetArrayElementAtIndex(i).objectReferenceValue = v.Find("Tank_" + "ABC"[i] + "/Liquid");
            var vp = so.FindProperty("vials");
            vp.arraySize = 6;
            for (int i = 0; i < 6; i++) vp.GetArrayElementAtIndex(i).objectReferenceValue = vials[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // Juice (MixingJuice): Blasen, Funken, Rauch, Lichter, rote Warnlampe auf dem Rührmotor
            var bubbles = LookDevChamberFx.Emitter(v, "JuiceBubbles", new Vector3(0.55f, 1.2f, -0.35f), LookDevMaterials.Steam, new Color(1f, 1f, 1f, 0.85f),
                0.5f, 0.9f, 0.15f, 0.35f, 0.03f, 0.07f, -0.05f, ParticleSystemShapeType.Sphere, Vector3.one * 0.2f, 1.2f);
            var sparks = LookDevChamberFx.Emitter(v, "JuiceSparks", new Vector3(0.55f, 1.35f, -0.35f), LookDevMaterials.FireAdd, new Color(1f, 0.95f, 0.6f, 1f),
                0.4f, 0.8f, 1.5f, 3.5f, 0.04f, 0.09f, 1f, ParticleSystemShapeType.Sphere, Vector3.one * 0.15f, 0.3f);
            var smoke = LookDevChamberFx.Emitter(v, "JuiceSmoke", new Vector3(0.55f, 1.3f, -0.35f), LookDevMaterials.SmokeDark, new Color(1f, 1f, 1f, 0.7f),
                1f, 1.6f, 0.3f, 0.8f, 0.15f, 0.3f, -0.1f, ParticleSystemShapeType.Sphere, Vector3.one * 0.2f, 2.5f);
            var bowlLight = new GameObject("JuiceBowlLight").AddComponent<Light>();
            bowlLight.transform.SetParent(v, false);
            bowlLight.transform.localPosition = new Vector3(0.55f, 1.3f, -0.5f);
            bowlLight.type = LightType.Point;
            bowlLight.range = 2.5f;
            bowlLight.shadows = LightShadows.None;
            bowlLight.intensity = 0f;
            bowlLight.lightmapBakeType = LightmapBakeType.Realtime;
            var warnLamp = BlockoutKit.Cyl(v, "JuiceWarnLamp", new Vector3(0.55f, 2.22f, -0.35f), 0.08f, 0.1f, M.StopButton, false);
            var warnLight = new GameObject("JuiceWarnLight").AddComponent<Light>();
            warnLight.transform.SetParent(v, false);
            warnLight.transform.localPosition = new Vector3(0.55f, 2.4f, -0.5f);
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
            jso.FindProperty("startButton").objectReferenceValue = startBtn.transform;
            jso.FindProperty("bubbles").objectReferenceValue = bubbles;
            jso.FindProperty("sparks").objectReferenceValue = sparks;
            jso.FindProperty("smoke").objectReferenceValue = smoke;
            jso.FindProperty("bowlLight").objectReferenceValue = bowlLight;
            jso.FindProperty("warnLight").objectReferenceValue = warnLight;
            jso.FindProperty("warnLamp").objectReferenceValue = warnLamp.GetComponent<Renderer>();
            jso.ApplyModifiedPropertiesWithoutUndo();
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
            var ink = M.Hex("#1F2A44");
            LookDevKit.Box(v, "Frame", new Vector3(0f, 0f, 0.02f), new Vector3(2.1f, 1.5f, 0.05f), LookDevMaterials.SteelFrame);
            LookDevKit.Plane(v, "Board", new Vector3(0f, 0f, -0.01f), new Vector2(2.0f, 1.4f), BlockoutKit.Mat("LD_Whiteboard", M.Hex("#F2F1EC"), 0f, 0.75f));
            LookDevKit.Label(v, "Title", "ui.signs.serumBoard", new Vector3(0f, 0.52f, -0.02f), 1.7f, M.Hex("#B3261E"));
            LookDevKit.Box(v, "Tray", new Vector3(0f, -0.74f, -0.05f), new Vector3(1.9f, 0.04f, 0.1f), LookDevMaterials.SteelFrame);
            var lines = new TMPro.TMP_Text[5];
            var dots = new Renderer[3];
            for (int i = 0; i < 5; i++)
            {
                float y = 0.26f - i * 0.21f;
                var label = LookDevKit.Label(v, "Line_" + i, "ui.signs.serumBoard", new Vector3(0.1f, y, -0.02f), 1.25f, ink);
                lines[i] = label.GetComponentInChildren<TMPro.TMP_Text>();
                Object.DestroyImmediate(label.GetComponent<StationSign>());
                lines[i].alignment = TMPro.TextAlignmentOptions.Left;
                lines[i].rectTransform.sizeDelta = new Vector2(1.5f, 0.2f);
                lines[i].text = "–";
                if (i < 3)
                    dots[i] = BlockoutKit.Sphere(v, "Dot_" + i, new Vector3(-0.78f, y, -0.03f), 0.05f, LookDevMaterials.WhitePaint, false).GetComponent<Renderer>();
            }
            v.gameObject.AddComponent<SerumBoardFx>().Setup(lines, dots);
        }

        static Material FillMat() => BlockoutKit.Emissive("LD_GaugeFill", M.Hex("#FFFFFF"), 1.2f, false);

        /// <summary>Klonanlage im Look-Material (Stahl, Messing, roter Lack).</summary>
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
            BlockoutKit.Sphere(v, "Lamp", new Vector3(0f, 6.5f, -1.13f), 0.13f, M.LampGreen, false);
            BlockoutKit.Sign(v, "Plate", "ui.signs.cloneUnit", new Vector3(0f, 7.6f, -1.1f), 1.6f, M.CreamText, M.SignPlate, false);
        }
    }
}
