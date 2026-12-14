using UnityEngine;
using M = PlanErfuellt.EditorTools.LabMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Glaskammer B-12 mit Rahmen, Messingringen, Düsen, Gas, Kammerlicht, Förderband und Laken (GDD 3, Art Direction 1).
    /// </summary>
    public static class LabChamberBuilder
    {
        public static GameObject Build(LayoutConfig L, ChamberDoorsConfig doorsCfg, FxConfig fxCfg, float playerRadius, GameObject cowPrefab, GameObject henPrefab)
        {
            var c = L.chamber;
            float R = c.radius, H = c.height, y0 = c.baseY;
            var root = new GameObject("Chamber");

            // Rahmen, Glas, Düsen, Schleusen mit Hubtüren, Nebel, Feuer-Rig und Beschriftung im Look von Bild 08
            var parts = LookDevChamber.Build(root.transform, c, doorsCfg);
            var rings = parts.nozzleRings;

            // Gas-Zylinder + 3 Druck-Sprühstrahlen aus den Deckendüsen + wirbelnde Serum-Wolke (D188)
            var gas = BlockoutKit.Cyl(root.transform, "GasVFX", new Vector3(0f, y0 + H * 0.5f, 0f), R - 0.06f, H - 0.2f, M.Gas, false);
            BlockoutKit.CastShadows(gas, false);
            float headY = y0 + H - 0.65f;
            var nozzlePos = new[] { new Vector3(-1.1f, headY, -0.6f), new Vector3(0f, headY, 0.9f), new Vector3(1.1f, headY, -0.6f) };
            var sprayJets = new ParticleSystem[3];
            for (int i = 0; i < 3; i++)
            {
                var jet = LookDevChamberFx.Emitter(root.transform, "SprayJet_" + i, nozzlePos[i], LookDevMaterials.Steam,
                    new Color(0.43f, 1f, 0.29f, 0.8f), 0.55f, 0.85f, 3.6f, 5.2f, 0.14f, 0.42f, 0.4f,
                    ParticleSystemShapeType.Cone, new Vector3(0.18f, 0.18f, 0.18f), 2.2f);
                jet.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
                sprayJets[i] = jet;
            }
            var sprayCloud = LookDevChamberFx.Emitter(root.transform, "SprayCloud", new Vector3(0f, y0 + 1.4f, 0f), LookDevMaterials.Steam,
                new Color(0.43f, 1f, 0.29f, 0.5f), 0.9f, 1.5f, 0.6f, 1.8f, 0.45f, 1.15f, -0.15f,
                ParticleSystemShapeType.Sphere, new Vector3(1.2f, 0.7f, 1.2f), 1.8f);

            var gasFx = gas.AddComponent<ChamberGas>();
            var gso = new UnityEditor.SerializedObject(gasFx);
            gso.FindProperty("gas").objectReferenceValue = gas.GetComponent<Renderer>();
            var rp = gso.FindProperty("nozzleRings");
            rp.arraySize = rings.Count;
            for (int i = 0; i < rings.Count; i++) rp.GetArrayElementAtIndex(i).objectReferenceValue = rings[i];
            var cp = gso.FindProperty("nozzleCones");
            cp.arraySize = parts.nozzleCones.Count;
            for (int i = 0; i < parts.nozzleCones.Count; i++) cp.GetArrayElementAtIndex(i).objectReferenceValue = parts.nozzleCones[i];
            var lp = gso.FindProperty("nozzleLights");
            lp.arraySize = parts.nozzleLights.Count;
            for (int i = 0; i < parts.nozzleLights.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = parts.nozzleLights[i];
            var jp = gso.FindProperty("sprayJets");
            jp.arraySize = sprayJets.Length;
            for (int i = 0; i < sprayJets.Length; i++) jp.GetArrayElementAtIndex(i).objectReferenceValue = sprayJets[i];
            gso.FindProperty("sprayCloud").objectReferenceValue = sprayCloud;
            gso.ApplyModifiedPropertiesWithoutUndo();

            // Kammerlicht (Echtzeit, ohne Schatten)
            var lightGo = new GameObject("ChamberLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.2f, -0.6f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LabMaterials.Hex("#6DFF4A");
            light.intensity = 1.5f;
            light.range = 7f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;

            // Förderband quer durch die Kammer bis vor die abgerundete 90°-Kurve (D182)
            var b = L.belt;
            float bendX = b.xMax - b.halfWidth;
            float straightEnd = bendX - b.halfWidth;
            float straightLen = straightEnd - b.xMin;
            float straightMid = (b.xMin + straightEnd) * 0.5f;
            var belt = LookDevKit.Box(root.transform, "Belt", new Vector3(straightMid, b.height * 0.5f, 0f),
                new Vector3(straightLen, b.height, b.halfWidth * 2f), LookDevMaterials.Rubber);
            foreach (float side in new[] { -1f, 1f })
                LookDevKit.Box(root.transform, "BeltRail", new Vector3(straightMid, b.height * 0.5f + 0.05f, side * (b.halfWidth + 0.06f)),
                    new Vector3(straightLen, b.height + 0.1f, 0.12f), LookDevMaterials.SteelFrame);
            var beltCol = belt.AddComponent<BoxCollider>();
            beltCol.center = new Vector3(0f, 0.05f, 0f);
            beltCol.size = new Vector3(straightLen, b.height + 0.1f, b.halfWidth * 2f + 0.24f);
            for (float x = b.xMin + 0.5f; x < straightEnd - 0.15f; x += 1f)
                BlockoutKit.Box(belt.transform.parent, "BeltChevron", new Vector3(x, b.height + 0.005f, 0f), new Vector3(0.12f, 0.01f, b.halfWidth * 1.4f), M.Hazard, true, new Vector3(0f, 30f, 0f));

            // Abgerundete 90°-Kurve ohne trennende Querschiene (Drehpunkt innen bei (straightEnd, +halfWidth))
            var pivot = new Vector3(straightEnd, 0f, b.halfWidth);
            const int segs = 10;
            float midR = b.halfWidth;
            float outR = b.halfWidth * 2f + 0.06f;
            float segArc = (Mathf.PI * 0.5f) / segs;
            float segLenMid = midR * segArc * 1.28f;
            float segLenOut = outR * segArc * 1.15f;
            for (int i = 0; i < segs; i++)
            {
                float ang = (i + 0.5f) * segArc; // 0 = -Z (Gerade), PI/2 = +X (Auslauf nach +Z)
                float deg = -ang * Mathf.Rad2Deg;
                var dir = new Vector3(Mathf.Sin(ang), 0f, -Mathf.Cos(ang));
                var posMid = pivot + dir * midR;
                LookDevKit.Box(root.transform, "BeltCurve_" + i, new Vector3(posMid.x, b.height * 0.5f, posMid.z),
                    new Vector3(segLenMid, b.height, b.halfWidth * 2f), LookDevMaterials.Rubber, new Vector3(0f, deg, 0f));
                var posOut = pivot + dir * outR;
                LookDevKit.Box(root.transform, "BeltCurveRail_" + i, new Vector3(posOut.x, b.height * 0.5f + 0.05f, posOut.z),
                    new Vector3(segLenOut, b.height + 0.1f, 0.12f), LookDevMaterials.SteelFrame, new Vector3(0f, deg, 0f));
                if (i % 2 == 1)
                    BlockoutKit.Box(root.transform, "BeltCurveChevron_" + i, new Vector3(posMid.x, b.height + 0.005f, posMid.z),
                        new Vector3(0.12f, 0.01f, b.halfWidth * 1.35f), M.Hazard, true, new Vector3(0f, deg + 20f, 0f));
            }
            // Runder Innenpfosten an der Innenkante der Kurve
            LookDevKit.Cyl(root.transform, "BeltCurveInnerPost", new Vector3(pivot.x, b.height * 0.5f + 0.05f, pivot.z), 0.08f, b.height + 0.1f, LookDevMaterials.SteelFrame, null, true, 12);

            // Auslauf-Bandstück nach hinten (+Z) bündig bis an die geschlossene Frontwand (kein Tor, kein Loch, D183)
            float zWall = -L.room.frontWallZ;
            float zOut = zWall - 0.05f;
            float spurStart = b.halfWidth;
            float spurLen = Mathf.Max(0.5f, zOut - spurStart);
            float spurMid = (spurStart + zOut) * 0.5f;
            var spur = LookDevKit.Box(root.transform, "BeltSpur", new Vector3(bendX, b.height * 0.5f, spurMid),
                new Vector3(b.halfWidth * 2f, b.height, spurLen), LookDevMaterials.Rubber);
            foreach (float side in new[] { -1f, 1f })
                LookDevKit.Box(root.transform, "BeltSpurRail", new Vector3(bendX + side * (b.halfWidth + 0.06f), b.height * 0.5f + 0.05f, spurMid),
                    new Vector3(0.12f, b.height + 0.1f, spurLen), LookDevMaterials.SteelFrame);
            var spurCol = spur.AddComponent<BoxCollider>();
            spurCol.center = new Vector3(0f, 0.05f, 0f);
            spurCol.size = new Vector3(b.halfWidth * 2f + 0.24f, b.height + 0.1f, spurLen);
            for (float z = spurStart + 0.5f; z < zOut - 0.3f; z += 0.9f)
                BlockoutKit.Box(root.transform, "BeltSpurChevron", new Vector3(bendX, b.height + 0.005f, z),
                    new Vector3(b.halfWidth * 1.4f, 0.01f, 0.12f), M.Hazard, true, new Vector3(0f, 30f, 0f));

            // Laken (abgedeckter Zustand, standardmäßig aus): Leinen mit Falten über Glas und Kopfring, Drehpunkt oben
            float clothH = y0 + H + 0.9f;
            var cloth = LookDevCloth.Build(root.transform, R + 0.35f, R + 0.42f, clothH - 0.02f, clothH);
            // Tier: Kuh und Huhn als verschachtelte Prefabs, Schild und Glühlicht
            var animals = BlockoutKit.Group(root.transform, "Animal", Vector3.zero);
            var cow = ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(cowPrefab, animals)).GetComponent<AnimalVisuals>();
            var hen = ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(henPrefab, animals)).GetComponent<AnimalVisuals>();
            var label = BuildLabel(animals);
            var glowGo = new GameObject("AnimalGlow");
            glowGo.transform.SetParent(animals, false);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 8f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            glow.lightmapBakeType = LightmapBakeType.Realtime;
            var chamberLogic = root.AddComponent<Chamber>();
            chamberLogic.SetModels(cow, hen, label, glow);

            // Hubtüren und Feuer
            var doors = root.AddComponent<ChamberDoors>();
            doors.Setup(parts.leftDoor, parts.rightDoor, parts.leftLamp, parts.rightLamp);
            chamberLogic.SetDoors(doors);
            var exitSteam = LookDevChamberFx.Emitter(root.transform, "BeltExitSteam",
                new Vector3(bendX, 1.35f, zOut - 0.35f), LookDevMaterials.Steam,
                new Color(0.95f, 0.96f, 0.92f, 0.72f), 0.75f, 1.3f, 1.2f, 2.8f, 0.35f, 0.95f, -0.25f,
                ParticleSystemShapeType.Box, new Vector3(1.6f, 0.6f, 0.3f), 2.1f);
            chamberLogic.SetExitSteam(exitSteam);
            var fire = root.AddComponent<ChamberFire>();
            var fireLights = new System.Collections.Generic.List<Light>(parts.nozzleLights) { light };
            fire.Setup(parts.fire, parts.fireLight, fireLights.ToArray(), parts.nozzleCones.ToArray(), gasFx, parts.fog);

            // Risiken (Phase 5): Warnleuchte, Krisen am Tier, Explosion mit Flecken
            var fx = LookDevChamberFx.Build(root.transform, c, fxCfg);
            root.AddComponent<ChamberAlarm>().Setup(chamberLogic, fx.alarmRotor, fx.alarmLight, fx.alarmDome);
            fx.crisisRoot.gameObject.AddComponent<AnimalCrisisFx>().Setup(chamberLogic, fx.steam, fx.heatFire, fx.bubbles, fx.acidSpray, fx.slime);
            root.AddComponent<ExplosionFx>().Setup(fx.slimeBurst, fx.fireBurst, fx.splats, fx.scorch);

            // Kuriositäten (Phase 9): Noten, Milchtropfen, Münzen
            var funRoot = BlockoutKit.Group(root.transform, "FunFx", Vector3.zero);
            var notes = LookDevChamberFx.Emitter(funRoot, "Notes", Vector3.up * 2.4f, LookDevKit.Additive("LD_Note", "Note.png", new Color(1f, 0.85f, 0.4f, 1f), false), Color.white,
                1.4f, 2.0f, 0.4f, 0.8f, 0.18f, 0.26f, -0.08f, ParticleSystemShapeType.Sphere, new Vector3(0.4f, 0f, 0f), 1.1f);
            var milk = LookDevChamberFx.Emitter(funRoot, "MilkDrops", Vector3.up * 0.6f, LookDevMaterials.Steam, new Color(1f, 1f, 0.97f, 0.95f),
                0.5f, 0.8f, 0.2f, 0.6f, 0.05f, 0.09f, 1.2f, ParticleSystemShapeType.Sphere, new Vector3(0.15f, 0f, 0f), 0.6f);
            var coins = LookDevChamberFx.Emitter(funRoot, "Coins", Vector3.up * 0.6f, LookDevKit.Additive("LD_Coin", "Coin.png", Color.white, false), Color.white,
                0.9f, 1.2f, 1.5f, 2.2f, 0.16f, 0.2f, 1.6f, ParticleSystemShapeType.Sphere, new Vector3(0.1f, 0f, 0f), 1f);
            root.AddComponent<FunFx>().Setup(chamberLogic, notes, milk, coins);
            var clothInteraction = root.AddComponent<Cloth>();
            clothInteraction.SetStationId("cloth");
            root.AddComponent<ClothVisual>().Setup(cloth.transform, cloth.GetComponentInChildren<Renderer>(), chamberLogic);

            // Spieler-Kollision: Mittelpunkt des Spielers bleibt mindestens playerCollisionRadius (GDD 3: 3.1) entfernt
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = c.playerCollisionRadius - playerRadius;
            col.height = L.room.height;
            col.center = new Vector3(0f, L.room.height * 0.5f, 0f);
            return root;
        }

        /// <summary>Schild über dem Tier: Rahmen (einfärbbar), dunkle Platte, zwei Zeilen, Stempel.</summary>
        static AnimalLabel BuildLabel(Transform parent)
        {
            var root = BlockoutKit.Group(parent, "AnimalLabel", Vector3.zero);
            var frame = BlockoutKit.Quad(root, "Frame", new Vector3(0f, 0f, 0.01f), new Vector2(2.3f, 0.8f), M.Brass, false);
            frame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var plate = BlockoutKit.Quad(root, "Plate", new Vector3(0f, 0f, 0f), new Vector2(2.2f, 0.7f), M.SignPlate, false);
            plate.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l1 = LabelText(root, "Line1", new Vector3(0f, 0.14f, -0.02f), 3.2f);
            var l2 = LabelText(root, "Line2", new Vector3(0f, -0.17f, -0.02f), 2.4f);
            var st = LabelText(root, "Stamp", new Vector3(0.85f, 0.32f, -0.03f), 1.6f);
            st.color = LabMaterials.Hex("#D01A1A");
            st.transform.localEulerAngles = new Vector3(0f, 0f, 14f);
            st.gameObject.SetActive(false);
            var label = root.gameObject.AddComponent<AnimalLabel>();
            var so = new UnityEditor.SerializedObject(label);
            so.FindProperty("line1").objectReferenceValue = l1;
            so.FindProperty("line2").objectReferenceValue = l2;
            so.FindProperty("stamp").objectReferenceValue = st;
            so.FindProperty("frame").objectReferenceValue = frame.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return label;
        }

        static TMPro.TextMeshPro LabelText(Transform parent, string name, Vector3 pos, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.font = FontAssetCreator.Ensure($"{BlockoutKit.FontDir}/Oswald/Oswald-Bold.ttf", $"{BlockoutKit.FontDir}/Oswald/Oswald-Bold SDF.asset");
            tmp.fontSize = size;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(2.1f, 0.4f);
            tmp.richText = true;
            return tmp;
        }
    }
}
