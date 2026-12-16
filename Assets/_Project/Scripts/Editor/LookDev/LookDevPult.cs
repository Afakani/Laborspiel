using UnityEngine;
using L = PlanErfuellt.EditorTools.LookDevMaterials;
using M = PlanErfuellt.EditorTools.LabMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Kompaktes Pult im Stil der Mischstation (D186): schmalerer Stahltisch (3,1 m) mit Messing-Nieten,
    /// links animierte Serum-Tank-Aufnahme mit Pneumatik-Klemme und LED-Ring, daneben ein Retro-Klotz-PC
    /// zum Linksklicken (Serum sprühen), großer roter VERNICHTUNG-Pilzknopf und ein einzelner WEITER-Hebel rechts.
    /// Vorderseite zeigt nach -Z (zum Spieler).
    /// </summary>
    public static class LookDevPult
    {
        const float W = 3.1f, D = 1.1f, H = 0.90f;

        /// <summary>Baut das Pult und gibt die Hebel-Drehpunkte (nur noch Index 2 = WEITER) zurück.</summary>
        public static Transform[] Build(Transform v, float chamberDistance)
        {
            var root = BlockoutKit.Group(v, "Console", Vector3.zero);

            // ---------- Korpus im Stil des Mischtischs ----------
            LookDevKit.Box(root, "Table", new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, D), L.SteelPanel);
            LookDevKit.Box(root, "Top", new Vector3(0f, H + 0.03f, 0f), new Vector3(W + 0.1f, 0.06f, D + 0.1f), L.SteelDark);
            LookDevKit.Box(root, "Kick", new Vector3(0f, 0.08f, -D * 0.5f - 0.01f), new Vector3(W, 0.16f, 0.02f), L.Hazard);
            LookDevKit.Bolts(root, new Vector3(-W * 0.5f + 0.1f, H + 0.03f, -D * 0.5f - 0.055f),
                new Vector3(W * 0.5f - 0.1f, H + 0.03f, -D * 0.5f - 0.055f), 14, Vector3.back, L.Brass, 0.014f);
            foreach (float x in new[] { -0.98f, 0f, 0.98f })
                LookDevKit.Box(root, "Hatch", new Vector3(x, 0.48f, -D * 0.5f - 0.006f), new Vector3(0.84f, 0.58f, 0.02f), L.SteelFrame);

            BuildTankDock(root, chamberDistance);
            BuildSprayPC(root);
            BuildEmergencyStop(root);
            return BuildAdvanceLever(root);
        }

        // ---------- Animierte Serum-Tank-Aufnahme (links, Taste F) ----------
        static void BuildTankDock(Transform root, float chamberDistance)
        {
            float sx = PultTankSlot.SlotLocalX;
            var g = BlockoutKit.Group(root, "Tanks", new Vector3(sx, H + 0.06f, 0.08f));
            LookDevKit.Box(g, "Shelf", new Vector3(0f, 0.035f, 0f), new Vector3(0.76f, 0.07f, 0.72f), L.SteelDark);
            LookDevKit.Box(g, "HazardRim", new Vector3(0f, 0.035f, -0.365f), new Vector3(0.76f, 0.07f, 0.015f), L.Hazard);

            var t = BlockoutKit.Group(g, "TankSlot", new Vector3(0f, 0.07f, 0f));
            // Sockel + leuchtender Status-LED-Ring + Messing-Schrauben
            LookDevKit.Cyl(t, "Foot", new Vector3(0f, 0.06f, 0f), 0.27f, 0.12f, L.SteelDark, null, true, 28);
            var ringMat = BlockoutKit.Emissive("LD_TankDockRing", M.Hex("#E09B20"), 1.2f, false);
            LookDevKit.Cyl(t, "StatusRing", new Vector3(0f, 0.125f, 0f), 0.255f, 0.028f, ringMat, null, false, 28);
            LookDevKit.BoltCircle(t, 0.23f, 0.138f, 8, L.Brass, true, 0.013f);

            // Glas-Kammer + 3 Messing-Führungsstangen + oberer Rahmenring
            var glass = LookDevKit.Cyl(t, "Glass", new Vector3(0f, 0.46f, 0f), 0.22f, 0.64f, L.GlassTank, null, true, 32);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (float a in new[] { 30f, 150f, 270f })
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                LookDevKit.Cyl(t, "Rod", dir * 0.25f + new Vector3(0f, 0.52f, 0f), 0.016f, 0.80f, L.Brass, null, true, 10);
            }
            // Pneumatik-Trägerbrücke oben über den Stangen
            LookDevKit.Cyl(t, "TopBridge", new Vector3(0f, 0.94f, 0f), 0.27f, 0.05f, L.SteelDark, null, true, 24);
            LookDevKit.Cyl(t, "PistonRod", new Vector3(0f, 1.06f, 0f), 0.045f, 0.24f, L.Chrome, null, true, 14);

            // Dynamische Flüssigkeit (Pivot am Boden bei y = 0.14, damit sie sauber hoch/runter skaliert!)
            var liqPivot = BlockoutKit.Group(t, "LiquidPivot", new Vector3(0f, 0.14f, 0f));
            var liquid = LookDevKit.Cyl(liqPivot, "Liquid", new Vector3(0f, 0.29f, 0f), 0.195f, 0.58f, M.LiquidA, null, false, 32);
            liquid.GetComponent<MeshRenderer>().enabled = false;

            // Durchscheinende Tank-Silhouette (Schlüssel-im-Schloss-Affordance, wenn Tank im Inventar bereit, D210)
            var ghostMat = LookDevKit.Glass("LD_GhostTank", new Color(0.4f, 1f, 0.6f, 0.26f), 0.85f);
            var ghost = LookDevKit.Cyl(t, "GhostTank", new Vector3(0f, 0.45f, 0f), 0.185f, 0.56f, ghostMat, null, false, 24);
            ghost.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghost.GetComponent<MeshRenderer>().enabled = false;

            // Animierte Pneumatik-Klemme / Tank-Deckel (fährt beim Einsetzen runter auf den Tank)
            var cap = BlockoutKit.Group(t, "TankCap", new Vector3(0f, 0.22f, 0f));
            LookDevKit.Cyl(cap, "CapBody", new Vector3(0f, 0.78f, 0f), 0.235f, 0.11f, L.SteelPanel, null, false, 24);
            LookDevKit.BoltCircle(cap, 0.19f, 0.84f, 8, L.Brass, true, 0.012f);
            LookDevKit.Cyl(cap, "Valve", new Vector3(0f, 0.89f, 0f), 0.06f, 0.10f, L.Brass, null, false, 14);

            // Schild vorn am Tisch
            LookDevKit.Box(root, "TankPlate", new Vector3(sx, H - 0.11f, -D * 0.5f - 0.05f), new Vector3(0.62f, 0.12f, 0.02f), L.SteelDark);
            LookDevKit.Label(root, "TankLabel", "ui.signs.pultTankSlot", new Vector3(sx, H - 0.11f, -D * 0.5f - 0.062f), 0.6f, M.CreamText);

            // Schlauchleitung zum Spray-PC und bodennaher Kabelkanal zur Kammer B-12
            var start = new Vector3(0f, 0.18f, 0.24f);
            var end = new Vector3(0f, 0.18f, 0.36f);
            LookDevKit.Obj(t, "Hose", LookDevKit.Tube("PultSlotHose", start, start + new Vector3(0f, 0f, 0.06f), end - new Vector3(0f, 0f, 0.04f), end, 0.04f, 12, 10), Vector3.zero, L.SteelFrame);
            LookDevKit.Cyl(g, "Manifold", new Vector3(0f, 0.24f, 0.36f), 0.065f, 0.6f, L.SteelDark, new Vector3(0f, 0f, 90f));
            LookDevKit.Cyl(g, "DropPipe", new Vector3(0f, -0.36f, 0.36f), 0.05f, 1.18f, L.SteelFrame);
            float conduitLen = Mathf.Max(0.5f, chamberDistance - 2.65f);
            LookDevKit.Box(g, "FloorConduit", new Vector3(0f, -H - 0.02f, 0.36f + conduitLen * 0.5f), new Vector3(0.30f, 0.08f, conduitLen), L.SteelDark);
            LookDevKit.Cyl(g, "FloorPipeL", new Vector3(-0.075f, -H + 0.03f, 0.36f + conduitLen * 0.5f), 0.032f, conduitLen, L.Brass, new Vector3(90f, 0f, 0f), true, 10);
            LookDevKit.Cyl(g, "FloorPipeR", new Vector3(0.075f, -H + 0.03f, 0.36f + conduitLen * 0.5f), 0.032f, conduitLen, L.SteelPanel, new Vector3(90f, 0f, 0f), true, 10);
            // Leuchtender Farbimpuls durch das Bodenrohr Richtung Kammer B-12 (D210)
            var pulseMat = BlockoutKit.Emissive("LD_PipePulse", M.Hex("#46D14F"), 2.4f, false);
            var pulse = BlockoutKit.Sphere(g, "PipePulse", new Vector3(0f, -H + 0.055f, 0.36f), 0.095f, pulseMat, false);
            pulse.transform.localScale = new Vector3(0.18f, 0.11f, 0.34f);
            pulse.GetComponent<MeshRenderer>().enabled = false;
        }

        // ---------- Retro-Klotz-PC im Mischstations-Stil (Linksklick -> Serum sprühen, D186) ----------
        static void BuildSprayPC(Transform root)
        {
            float px = PultControl.GasLocalX;
            var g = BlockoutKit.Group(root, "SprayPC", new Vector3(px, H + 0.06f, 0.04f));
            var beige = BlockoutKit.Mat("TermBeige", M.Hex("#C2B28C"), 0f, 0.25f);
            var beigeD = BlockoutKit.Mat("TermBeigeDark", M.Hex("#998C6E"), 0f, 0.25f);
            var black = BlockoutKit.Mat("TermBlack", M.Hex("#0D0D0D"), 0f, 0.3f);
            var screenMat = BlockoutKit.Emissive("PultPcScreen", M.Hex("#04160A"), 0.4f, false);

            // Rechner-Gehäuse, Disketten-Schächte & Status-LED
            BlockoutKit.Box(g, "PcBase", new Vector3(0f, 0.08f, 0f), new Vector3(0.68f, 0.16f, 0.48f), beige);
            BlockoutKit.Box(g, "PcSlotA", new Vector3(-0.17f, 0.09f, -0.245f), new Vector3(0.20f, 0.024f, 0.01f), black);
            BlockoutKit.Box(g, "PcSlotB", new Vector3(0.06f, 0.09f, -0.245f), new Vector3(0.20f, 0.024f, 0.01f), black);
            var ledMat = BlockoutKit.Emissive("PultPcLed", M.Hex("#E09B20"), 1.6f, false);
            BlockoutKit.Box(g, "PcLed", new Vector3(0.26f, 0.07f, -0.245f), new Vector3(0.035f, 0.035f, 0.012f), ledMat, false);

            // Röhrenmonitor (CRT) mit leichtem Blick zum Spieler
            BlockoutKit.Box(g, "PcNeck", new Vector3(0f, 0.16f, -0.02f), new Vector3(0.38f, 0.04f, 0.26f), beigeD);
            BlockoutKit.Box(g, "PcMonitor", new Vector3(0f, 0.48f, -0.02f), new Vector3(0.72f, 0.60f, 0.36f), beige);
            BlockoutKit.Box(g, "PcTube", new Vector3(0f, 0.48f, 0.26f), new Vector3(0.50f, 0.44f, 0.28f), beigeD);
            BlockoutKit.Box(g, "PcBezel", new Vector3(0f, 0.48f, -0.205f), new Vector3(0.58f, 0.44f, 0.01f), black);
            BlockoutKit.Box(g, "PcScreen", new Vector3(0f, 0.48f, -0.212f), new Vector3(0.52f, 0.38f, 0.01f), screenMat, false);

            // Tastatur (federt beim Linksklick kurz ein)
            var kb = BlockoutKit.Group(g, "PcKeyboard", new Vector3(0f, 0.025f, -0.42f));
            BlockoutKit.Box(kb, "Board", Vector3.zero, new Vector3(0.52f, 0.032f, 0.17f), beigeD, false);
            BlockoutKit.Box(kb, "Keys", new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.014f, 0.12f), black, false);

            // Live-CRT-Text
            var textGo = new GameObject("TerminalText");
            textGo.transform.SetParent(g, false);
            textGo.transform.localPosition = new Vector3(0f, 0.48f, -0.224f);
            var screenText = textGo.AddComponent<TMPro.TextMeshPro>();
            screenText.font = FontAssetCreator.Ensure($"{BlockoutKit.FontDir}/JetBrainsMono/JetBrainsMono-Regular.ttf", $"{BlockoutKit.FontDir}/JetBrainsMono/JetBrainsMono-Regular SDF.asset");
            screenText.rectTransform.sizeDelta = new Vector2(0.48f, 0.34f);
            screenText.fontSize = 0.32f;
            screenText.enableAutoSizing = true;
            screenText.fontSizeMin = 0.16f;
            screenText.fontSizeMax = 0.32f;
            screenText.alignment = TMPro.TextAlignmentOptions.TopLeft;
            screenText.textWrappingMode = TMPro.TextWrappingModes.Normal;
            screenText.overflowMode = TMPro.TextOverflowModes.Truncate;
            screenText.color = new Color(0.43f, 1f, 0.54f);
            screenText.text = "INJEKTOR B-12\nTANK FEHLT\n[LMB] EINSETZEN";

            // Schild vorn am Tisch
            LookDevKit.Box(root, "PcPlate", new Vector3(px, H - 0.11f, -D * 0.5f - 0.05f), new Vector3(0.52f, 0.12f, 0.02f), L.SteelDark);
            LookDevKit.Label(root, "PcLabel", "ui.signs.leverGas", new Vector3(px, H - 0.11f, -D * 0.5f - 0.062f), 0.6f, M.CreamText);
        }

        // ---------- Großer roter VERNICHTUNG-Knopf im Mischstations-Stil ----------
        static void BuildEmergencyStop(Transform root)
        {
            float bx = PultControl.StopLocalX;
            var g = BlockoutKit.Group(root, "EmergencyStop", new Vector3(bx, H + 0.06f, -0.06f));
            LookDevKit.Box(g, "Base", new Vector3(0f, 0.045f, 0f), new Vector3(0.46f, 0.09f, 0.46f), L.SteelDark);
            LookDevKit.Box(g, "Stripes", new Vector3(0f, 0.092f, 0f), new Vector3(0.42f, 0.005f, 0.42f), L.Hazard);
            LookDevKit.Bolts(g, new Vector3(-0.19f, 0.098f, -0.19f), new Vector3(0.19f, 0.098f, -0.19f), 2, Vector3.up, L.Brass, 0.012f);
            LookDevKit.Bolts(g, new Vector3(-0.19f, 0.098f, 0.19f), new Vector3(0.19f, 0.098f, 0.19f), 2, Vector3.up, L.Brass, 0.012f);
            LookDevKit.Cyl(g, "Collar", new Vector3(0f, 0.125f, 0f), 0.155f, 0.065f, L.SteelPanel, null, true, 28);

            // Beweglicher Pilzknopf (drückt sich beim Linksklick spürbar ein)
            var cap = BlockoutKit.Group(g, "ButtonCap", Vector3.zero);
            LookDevKit.Cyl(cap, "Stem", new Vector3(0f, 0.185f, 0f), 0.135f, 0.075f, M.StopButton, null, false, 28);
            var dome = BlockoutKit.Sphere(cap, "Dome", new Vector3(0f, 0.215f, 0f), 0.145f, M.StopButton, false);
            dome.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);

            // Schild VERNICHTUNG vorn
            LookDevKit.Box(root, "StopPlate", new Vector3(bx, H - 0.11f, -D * 0.5f - 0.05f), new Vector3(0.50f, 0.12f, 0.02f), L.RedPaint);
            LookDevKit.Label(root, "StopLabel", "ui.signs.notStop", new Vector3(bx, H - 0.11f, -D * 0.5f - 0.062f), 0.62f, M.CreamText);
        }

        // ---------- Einzelner WEITER-Hebel (rechts, Linksklick) ----------
        static Transform[] BuildAdvanceLever(Transform root)
        {
            float lx = PultControl.AdvanceLocalX;
            var g = BlockoutKit.Group(root, "LeverBank", new Vector3(lx, H + 0.06f, 0.02f));
            LookDevKit.Box(g, "Housing", new Vector3(0f, 0.11f, 0f), new Vector3(0.50f, 0.22f, 0.66f), L.SteelPanel);
            LookDevKit.Box(g, "Slot", new Vector3(0f, 0.223f, -0.02f), new Vector3(0.09f, 0.01f, 0.36f), L.Rubber);
            LookDevKit.Box(g, "Plate", new Vector3(0f, 0.224f, -0.02f), new Vector3(0.26f, 0.006f, 0.44f), L.SteelDark);
            LookDevKit.Bolts(g, new Vector3(-0.10f, 0.23f, -0.21f), new Vector3(0.10f, 0.23f, -0.21f), 2, Vector3.up, L.Brass, 0.011f);
            LookDevKit.Bolts(g, new Vector3(-0.10f, 0.23f, 0.17f), new Vector3(0.10f, 0.23f, 0.17f), 2, Vector3.up, L.Brass, 0.011f);

            // Schild WEITER vorn unten an der Tischfront wie bei MISCHEN/RESET/VERNICHTUNG (D207)
            LookDevKit.Box(root, "AdvancePlate", new Vector3(lx, H - 0.11f, -D * 0.5f - 0.05f), new Vector3(0.46f, 0.12f, 0.02f), L.GreenPaint);
            LookDevKit.Label(root, "AdvanceLabel", "ui.signs.leverAdvance", new Vector3(lx, H - 0.11f, -D * 0.5f - 0.062f), 0.6f, M.CreamText);

            var piv = BlockoutKit.Group(g, "Lever_Advance", new Vector3(0f, 0.23f, -0.02f));
            piv.localEulerAngles = new Vector3(20f, 0f, 0f);
            LookDevKit.Box(piv, "Stick", new Vector3(0f, 0.18f, 0f), new Vector3(0.05f, 0.36f, 0.05f), L.Chrome, null, false);
            LookDevKit.Box(piv, "Handle", new Vector3(0f, 0.38f, 0f), new Vector3(0.14f, 0.11f, 0.11f), M.LampGreen, null, false);

            // Schild WEITER vorn
            LookDevKit.Box(root, "AdvPlate", new Vector3(lx, H - 0.11f, -D * 0.5f - 0.05f), new Vector3(0.46f, 0.12f, 0.02f), L.SteelDark);
            LookDevKit.Label(root, "AdvLabel", "ui.signs.leverAdvance", new Vector3(lx, H - 0.11f, -D * 0.5f - 0.062f), 0.62f, M.CreamText);

            var pivots = new Transform[3];
            pivots[2] = piv;
            return pivots;
        }
    }
}
