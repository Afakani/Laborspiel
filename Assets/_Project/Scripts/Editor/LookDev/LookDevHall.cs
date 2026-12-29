using UnityEngine;
using UnityEngine.Rendering;
using L = PlanErfuellt.EditorTools.LookDevMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Hallenhintergrund nach Bild 08 an der Wand hinter der Kammer: Laufstege mit gelbem Geländer,
    /// Rohrbündel mit Flanschen, hohe rote Banner mit Emblem, Wandschild, warme Wandlampen.
    /// Hinter dem Band begehbar: Stützen der Laufstege haben Kollider, der Rest ist Deko ohne Kollider.
    /// </summary>
    public static class LookDevHall
    {
        public static void Build(Transform root, LayoutConfig layout)
        {
            var r = layout.room;
            float zWall = -r.frontWallZ;           // Innenseite der Wand hinter der Kammer (Unity-z)
            float xMax = r.sideWallX, h = r.height;
            var hall = BlockoutKit.Group(root, "LookDevHall", Vector3.zero);

            // Laufstege links und rechts der Kammer (Kammer und TV bleiben frei)
            Catwalk(hall, -xMax + 0.1f, xMax - 0.1f, 3.6f, zWall, 1.85f, -xMax + 1.85f, xMax - 2.15f);
            // (Front-Laufsteg ist jetzt durchgehend hinter der Kammer, D180)
            // (Brücke entfällt, da Front-Laufsteg durchgehend 1,85 m breit ist)
            BuildLeftCatwalkAndOffice(hall, xMax, 3.6f, zWall, -r.backWallZ);
            BuildCatwalkStairs(hall, xMax, 3.6f, zWall);

            BuildPipes(hall, xMax, h, zWall);

            // Hohe Banner mit Emblem
            // (Banner hinter der Mischstation entfernt, Entwurf Mischpult 2026-12-09)
            TallBanner(hall, new Vector3(-xMax + 2.4f, 5.2f, zWall - 0.12f), "ui.signs.bannerScienceTall");

            // Aufgemaltes Schild zwischen Kammer und Planungstafel
            var stable = BlockoutKit.Group(hall, "WallStable", new Vector3(3.3f, 2.9f, zWall - 0.03f));
            LookDevKit.Box(stable, "Plate", new Vector3(0f, 0f, 0.01f), new Vector3(1.55f, 1.1f, 0.03f), L.WallPanel);
            LookDevKit.Label(stable, "Text", "ui.signs.wallStable", new Vector3(0f, 0f, -0.01f), 1.7f, new Color(0.78f, 0.74f, 0.64f));
            LookDevKit.Bolts(stable, new Vector3(-0.7f, 0.48f, -0.006f), new Vector3(0.7f, 0.48f, -0.006f), 2, Vector3.back, L.Brass, 0.014f);
            LookDevKit.Bolts(stable, new Vector3(-0.7f, -0.48f, -0.006f), new Vector3(0.7f, -0.48f, -0.006f), 2, Vector3.back, L.Brass, 0.014f);

            // Warme Wandlampen über den Laufstegen und an der Wand
            BuildHaze(hall, xMax, zWall);

            foreach (var x in new[] { -xMax + 2.2f, -9.2f, -6.4f, 10.6f, xMax - 1.4f })
                WallLamp(hall, new Vector3(x, 5.6f, zWall), true);
            foreach (var x in new[] { -11.0f, -7.8f, 11.4f })
                WallLamp(hall, new Vector3(x, 2.6f, zWall), false);

            BuildBackWall(hall, xMax, -r.backWallZ, h);
            BuildFloorGuides(hall, -r.backWallZ);
        }

        /// <summary>Rückwand hinter dem Spieler: hohe Banner zwischen den Türen, Parolentafel über der Mitteltür, Wandlampen, Rohre.
        /// Türrahmen und Zimmerschilder kommen aus LabWingBuilder.</summary>
        static void BuildFloorGuides(Transform parent, float zBack)
        {
            var g = BlockoutKit.Group(parent, "FloorGuides", Vector3.zero);
            var workMat = BlockoutKit.Mat("LD_GuideWork", LabMaterials.Hex("#8E7332"), 0f, 0.25f);
            var storMat = BlockoutKit.Mat("LD_GuideStorage", LabMaterials.Hex("#4B5F6B"), 0f, 0.25f);

            void Strip(string name, Vector3 a, Vector3 b, Material mat, float width = 0.14f)
            {
                var d = b - a;
                float len = d.magnitude;
                if (len < 0.05f) return;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                var box = BlockoutKit.Box(g, name, (a + b) * 0.5f + Vector3.up * 0.006f, new Vector3(width, 0.01f, len), mat, false, new Vector3(0f, yaw, 0f));
                BlockoutKit.CastShadows(box, false);
            }

            // Arbeitslinie: Klon-Konsole (-11.4) -> Mischstation (-7.5, -3.2) -> Pult (0, -4.9)
            Strip("Work_CloneToMix", new Vector3(-11.4f, 0f, -2.5f), new Vector3(-7.5f, 0f, -4.6f), workMat);
            Strip("Work_MixToPult", new Vector3(-7.5f, 0f, -4.6f), new Vector3(-1.75f, 0f, -6.3f), workMat);
            Strip("Work_PultFront", new Vector3(-1.75f, 0f, -6.3f), new Vector3(2.15f, 0f, -6.3f), workMat);

            // Weg zum Lager (gedecktes Blau-Grau)
            Strip("Storage_PathA", new Vector3(-1.75f, 0f, -6.5f), new Vector3(-8.2f, 0f, -10.4f), storMat, 0.11f);
            Strip("Storage_PathB", new Vector3(-8.2f, 0f, -10.4f), new Vector3(-8.2f, 0f, zBack + 0.35f), storMat, 0.11f);
        }

        static void BuildBackWall(Transform parent, float xMax, float zBack, float h)
        {
            var g = BlockoutKit.Group(parent, "BackWall", Vector3.zero);
            float z = zBack + 0.12f;
            TallBanner(g, new Vector3(-5.85f, 4.85f, z), "ui.signs.bannerGenetics", 180f);
            TallBanner(g, new Vector3(6.6f, 5.15f, z), "ui.signs.bannerScienceTall", 180f);
            var plate = BlockoutKit.Group(g, "Slogan", new Vector3(-0.25f, 5.3f, zBack + 0.04f), 180f);
            LookDevKit.Box(plate, "Plate", new Vector3(0f, 0f, 0.01f), new Vector3(3.9f, 0.78f, 0.04f), L.RedPaint);
            LookDevKit.Label(plate, "Text", "ui.signs.wallSlogan", new Vector3(0f, 0f, -0.02f), 2.25f, LabMaterials.CreamText);
            LookDevKit.Bolts(plate, new Vector3(-1.85f, 0.3f, -0.01f), new Vector3(1.85f, 0.3f, -0.01f), 6, Vector3.back, L.Brass, 0.02f);
            LookDevKit.Bolts(plate, new Vector3(-1.85f, -0.3f, -0.01f), new Vector3(1.85f, -0.3f, -0.01f), 6, Vector3.back, L.Brass, 0.02f);
            LookDevKit.Cyl(g, "Pipe", new Vector3(0f, h - 1.3f, zBack + 0.35f), 0.18f, 2f * xMax, L.SteelDark, new Vector3(0f, 0f, 90f), true, 16);
            foreach (var x in new[] { -xMax + 1.4f, 4.9f, xMax - 1.4f })
                WallLamp(g, new Vector3(x, 3.4f, zBack), true, 180f);
            // Plan-Tafel über dem Verkostungs-Automaten, dem Pult gegenüber (D228); ihre Lampe ersetzt die Wandlampe
            BuildPlanBoard(g, new Vector3(-0.25f, 3.68f, zBack + 0.06f), 180f);
        }

        /// <summary>Warmer Hallendunst: wenige große, sehr transparente Partikel, die langsam treiben.</summary>
        static void BuildHaze(Transform parent, float xMax, float zWall)
        {
            var go = new GameObject("HazeWarm");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 4.2f, zWall - 2.2f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 20f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(16f, 24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(4f, 7.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.8f, 0.55f, 0.5f);
            main.maxParticles = 40;
            var em = ps.emission;
            em.rateOverTime = 2f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2f * xMax - 2f, 6f, 3.5f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = L.HazeWarm;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Laufsteg an der Wand: Gitterrost, Randträger, Stützen, gelbes Geländer.</summary>
        /// <summary>Seiten-Laufsteg an der linken Wand + erhöhtes Direktor-Büro (Glaskanzel) über TOR 3 (D175).</summary>
        static void BuildLeftCatwalkAndOffice(Transform parent, float xMax, float y, float zWall, float zBack)
        {
            var g = BlockoutKit.Group(parent, "DirectorUpperOffice", Vector3.zero);
            const float catW = 1.85f;
            float zStart = zWall - 1.85f, zOfficeFront = -8.0f, zOfficeBack = zBack;
            float catLen = zStart - zOfficeFront;
            float xCat = -xMax + catW * 0.5f;

            // Seiten-Laufsteg entlang der linken Wand (verbindet Front-Laufsteg mit dem Büro oben links)
            var grate = LookDevKit.Box(g, "SideGrate", new Vector3(xCat, y, (zStart + zOfficeFront) * 0.5f), new Vector3(catW, 0.06f, catLen), L.Grate);
            grate.AddComponent<BoxCollider>().size = new Vector3(catW, 0.06f, catLen);
            LookDevKit.Box(g, "SideBeam", new Vector3(-xMax + catW - 0.06f, y - 0.12f, (zStart + zOfficeFront) * 0.5f), new Vector3(0.12f, 0.24f, catLen), L.SteelFrame);
            // Gelbes Geländer zur Halle hin
            float xRail = -xMax + catW - 0.06f;
            foreach (float ry in new[] { 1.05f, 0.55f })
                LookDevKit.Cyl(g, "SideRail", new Vector3(xRail, y + ry, (zStart + zOfficeFront) * 0.5f), 0.035f, catLen, L.RailYellow, new Vector3(90f, 0f, 0f), true, 10);
            // Fester Zaun-Kollider entlang des Seiten-Geländers (D180)
            var sideFence = new GameObject("SideRailCollider");
            sideFence.transform.SetParent(g, false);
            sideFence.transform.localPosition = new Vector3(xRail, y + 0.6f, (zStart + zOfficeFront) * 0.5f);
            sideFence.AddComponent<BoxCollider>().size = new Vector3(0.14f, 1.2f, catLen);
            int posts = Mathf.Max(2, Mathf.RoundToInt(catLen / 1.8f) + 1);
            for (int i = 0; i < posts; i++)
                LookDevKit.Cyl(g, "SidePost", new Vector3(xRail, y + 0.53f, Mathf.Lerp(zOfficeFront + 0.15f, zStart - 0.15f, i / (float)(posts - 1))), 0.028f, 1.06f, L.RailYellow, null, true, 10);

            // Erweitertes Direktor-Büro (Glaskanzel) über TOR 3 bis bündig an die Rückwand (D187: 4,2 × 8,0 m)
            const float ow = 4.2f, oh = 3.0f;
            float od = zOfficeFront - zOfficeBack;
            float ox = -xMax + ow * 0.5f, oz = (zOfficeFront + zOfficeBack) * 0.5f;
            var floor = LookDevKit.Box(g, "OfficeFloor", new Vector3(ox, y, oz), new Vector3(ow, 0.14f, od), L.SteelPanel);
            floor.AddComponent<BoxCollider>().size = new Vector3(ow, 0.14f, od);
            LookDevKit.Box(g, "OfficeRoof", new Vector3(ox, y + oh, oz), new Vector3(ow + 0.12f, 0.14f, od + 0.12f), L.SteelDark);
            // Rückwand der Kanzel bündig an der Hallen-Rückwand
            LookDevKit.Box(g, "OfficeBack", new Vector3(ox, y + oh * 0.5f, zOfficeBack + 0.07f), new Vector3(ow, oh, 0.14f), L.WallPanel);
            // Hallenseitige Brüstung + große Beobachtungsscheibe zur Halle (+X)
            float xFront = -xMax + ow;
            LookDevKit.Box(g, "OfficeSill", new Vector3(xFront, y + 0.52f, oz), new Vector3(0.14f, 1.04f, od), L.SteelPanel);
            LookDevKit.Box(g, "OfficeHeader", new Vector3(xFront, y + oh - 0.25f, oz), new Vector3(0.14f, 0.5f, od), L.SteelDark);
            var officeGlass = LookDevKit.Box(g, "OfficeGlass", new Vector3(xFront, y + 1.72f, oz), new Vector3(0.03f, 1.48f, od - 0.2f), L.GlassClear, null, true);
            BlockoutKit.CastShadows(officeGlass, false);
            foreach (float dz in new[] { -od * 0.5f + 0.08f, -od * 0.17f, od * 0.17f, od * 0.5f - 0.08f })
                LookDevKit.Box(g, "OfficePost", new Vector3(xFront, y + oh * 0.5f, oz + dz), new Vector3(0.16f, oh, 0.14f), L.SteelFrame);
            // Zugangs-Kante vorn (+Z): halbhohe Brüstung rechts neben dem Laufsteg-Eingang (damit man nicht abstürzt)
            float frontWallW = ow - catW;
            if (frontWallW > 0.2f)
            {
                float fwX = -xMax + catW + frontWallW * 0.5f;
                var fw = LookDevKit.Box(g, "OfficeFrontRailWall", new Vector3(fwX, y + 0.52f, zOfficeFront), new Vector3(frontWallW, 1.04f, 0.14f), L.SteelPanel);
                fw.AddComponent<BoxCollider>().size = new Vector3(frontWallW, 1.2f, 0.16f);
                var fg = LookDevKit.Box(g, "OfficeFrontGlass", new Vector3(fwX, y + 1.72f, zOfficeFront), new Vector3(frontWallW - 0.12f, 1.48f, 0.03f), L.GlassClear, null, true);
                BlockoutKit.CastShadows(fg, false);
                LookDevKit.Box(g, "OfficeFrontHeader", new Vector3(fwX, y + oh - 0.25f, zOfficeFront), new Vector3(frontWallW, 0.5f, 0.14f), L.SteelDark);
            }
            // 2 massive Stahl-Tragesäulen bis zum Boden (seitlich von TOR 3, lassen das Tor komplett frei, D187)
            foreach (float cz in new[] { zOfficeFront - 0.22f, zOfficeBack + 0.22f })
            {
                float cxCol = xFront - 0.16f;
                var col = LookDevKit.Box(g, "OfficeSupportColumn", new Vector3(cxCol, (y - 0.07f) * 0.5f, cz), new Vector3(0.26f, y - 0.07f, 0.26f), L.SteelFrame);
                col.AddComponent<BoxCollider>().size = new Vector3(0.26f, y - 0.07f, 0.26f);
                LookDevKit.Box(g, "ColumnPlinth", new Vector3(cxCol, 0.12f, cz), new Vector3(0.40f, 0.24f, 0.40f), L.SteelDark);
                LookDevKit.Box(g, "ColumnHazard", new Vector3(cxCol, 0.25f, cz), new Vector3(0.32f, 0.12f, 0.32f), L.Hazard);
                LookDevKit.Box(g, "ColumnBrace", new Vector3(cxCol - 0.48f, y - 0.52f, cz), new Vector3(1.1f, 0.12f, 0.12f), L.SteelDark, new Vector3(0f, 0f, 36f));
            }
            // Komplette Direktorbüro-Einrichtung oben am Geländer (D184/D187)
            LookDevRooms.BuildUpperDirectorOffice(g, ox, y + 0.07f, oz, ow, od);
            foreach (float lz in new[] { oz - 1.8f, oz + 1.8f })
                LookDevKit.Cyl(g, "OfficeLamp", new Vector3(ox, y + oh - 0.22f, lz), 0.16f, 0.12f, L.LampBulb, null, false, 10);
            var oLightGo = new GameObject("OfficeLight");
            oLightGo.transform.SetParent(g, false);
            oLightGo.transform.localPosition = new Vector3(ox, y + oh - 0.5f, oz);
            var oLight = oLightGo.AddComponent<Light>();
            oLight.type = LightType.Point; oLight.lightmapBakeType = LightmapBakeType.Baked; oLight.shadows = LightShadows.None;
            oLight.color = new Color(1f, 0.86f, 0.65f); oLight.intensity = 6.5f; oLight.range = 9.5f;
            LookDevKit.Box(g, "OfficeBanner", new Vector3(xFront + 0.09f, y + 0.52f, oz), new Vector3(0.02f, 0.58f, 3.6f), L.RedPaint);
            LookDevKit.Label(g, "OfficeSign", "ui.rooms.director", new Vector3(xFront + 0.11f, y + 0.52f, oz), 2.4f, LabMaterials.CreamText, new Vector3(0f, -90f, 0f));
        }

        /// <summary>Begehbare, breite Industrie-Treppe rechts an der Wand hoch zum Laufsteg (D175/D179).</summary>
        static void BuildCatwalkStairs(Transform parent, float xMax, float yTop, float zWall)
        {
            var g = BlockoutKit.Group(parent, "CatwalkStairs", Vector3.zero);
            const float w = 1.9f, run = 5.4f;
            float x = xMax - w * 0.5f - 0.12f;
            float zTop = zWall - 1.85f, zBot = zTop - run;
            const int steps = 16;
            float stepH = yTop / steps, stepD = run / steps;
            for (int i = 0; i < steps; i++)
            {
                float sy = (i + 0.5f) * stepH;
                float sz = zBot + (i + 0.5f) * stepD;
                LookDevKit.Box(g, "Step_" + i, new Vector3(x, sy, sz), new Vector3(w, stepH, stepD + 0.05f), L.Grate);
            }
            // Seitenwangen und gelbes Geländer (links frei begehbar bis zum offenen Laufsteg-Durchgang)
            float slopeLen = Mathf.Sqrt(run * run + yTop * yTop);
            float pitch = -Mathf.Atan2(yTop, run) * Mathf.Rad2Deg;
            // Durchgehende, unsichtbare Rampen-Kollision für absolut flüssiges Hoch- und Runterlaufen (D184)
            var ramp = new GameObject("StairRampCollider");
            ramp.transform.SetParent(g, false);
            ramp.transform.localPosition = new Vector3(x, yTop * 0.5f + 0.02f, (zBot + zTop) * 0.5f);
            ramp.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
            ramp.AddComponent<BoxCollider>().size = new Vector3(w, 0.12f, slopeLen + 0.25f);
            foreach (float side in new[] { -1f, 1f })
                LookDevKit.Box(g, "Stringer", new Vector3(x + side * (w * 0.5f + 0.04f), yTop * 0.5f - 0.1f, (zBot + zTop) * 0.5f),
                    new Vector3(0.08f, 0.26f, slopeLen), L.SteelFrame, new Vector3(pitch, 0f, 0f));
            LookDevKit.Cyl(g, "Handrail", new Vector3(x - w * 0.5f - 0.04f, yTop * 0.5f + 0.95f, (zBot + zTop) * 0.5f),
                0.036f, slopeLen, L.RailYellow, new Vector3(90f + pitch, 0f, 0f), true, 10);
            // Fester Zaun-Kollider entlang des Treppen-Geländers (D180)
            var stairFence = new GameObject("StairRailCollider");
            stairFence.transform.SetParent(g, false);
            stairFence.transform.localPosition = new Vector3(x - w * 0.5f - 0.04f, yTop * 0.5f + 0.55f, (zBot + zTop) * 0.5f);
            stairFence.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
            stairFence.AddComponent<BoxCollider>().size = new Vector3(0.14f, 1.15f, slopeLen);
            for (int i = 0; i <= 4; i++)
            {
                float t = i / 4f;
                LookDevKit.Cyl(g, "RailPost", new Vector3(x - w * 0.5f - 0.04f, t * yTop + 0.48f, Mathf.Lerp(zBot, zTop, t)), 0.03f, 0.98f, L.RailYellow, null, true, 10);
            }
        }

        static void Catwalk(Transform parent, float x0, float x1, float y, float zWall, float depth = 1.85f, float railStartX = float.NegativeInfinity, float railEndX = float.PositiveInfinity)
        {
            // depth kommt aus Parameter
            float len = x1 - x0, cx = (x0 + x1) * 0.5f, zc = zWall - depth * 0.5f, zEdge = zWall - depth;
            var c = BlockoutKit.Group(parent, "Catwalk", Vector3.zero);
            var grate = LookDevKit.Box(c, "Grate", new Vector3(cx, y, zc), new Vector3(len, 0.06f, depth), L.Grate);
            grate.AddComponent<BoxCollider>().size = new Vector3(len, 0.06f, depth);
            LookDevKit.Box(c, "EdgeBeam", new Vector3(cx, y - 0.12f, zEdge + 0.06f), new Vector3(len, 0.24f, 0.12f), L.SteelFrame);
            LookDevKit.Box(c, "WallBeam", new Vector3(cx, y - 0.12f, zWall - 0.06f), new Vector3(len, 0.24f, 0.12f), L.SteelFrame);

            // Stützen bis zum Boden mit Kopfstrebe
            int columns = Mathf.Max(2, Mathf.RoundToInt(len / 4.2f) + 1);
            for (int i = 0; i < columns; i++)
            {
                float x = Mathf.Lerp(x0 + 0.3f, x1 - 0.3f, i / (float)(columns - 1));
                if (x > 4.6f && x < 7.9f) continue;
                var column = LookDevKit.Box(c, "Column", new Vector3(x, (y - 0.24f) * 0.5f, zEdge + 0.1f), new Vector3(0.16f, y - 0.24f, 0.16f), L.SteelFrame);
                column.AddComponent<BoxCollider>().size = new Vector3(0.16f, y - 0.24f, 0.16f);
                LookDevKit.Box(c, "Brace", new Vector3(x, y - 0.55f, zc + 0.05f), new Vector3(0.08f, 0.08f, 1.25f), L.SteelDark, new Vector3(-28f, 0f, 0f));
                LookDevKit.Bolts(c, new Vector3(x - 0.05f, y - 0.12f, zEdge - 0.002f), new Vector3(x + 0.05f, y - 0.12f, zEdge - 0.002f), 2, Vector3.back, L.Brass, 0.012f);
            }

            // Geländer: Pfosten, Hand- und Knieleiste
            float rx0 = Mathf.Max(x0, railStartX); float rx1 = Mathf.Min(x1, railEndX); float rLen = rx1 - rx0; float rCx = (rx0 + rx1) * 0.5f;
            int posts = Mathf.Max(2, Mathf.RoundToInt(rLen / 1.5f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(rx0 + 0.1f, rx1 - 0.1f, i / (float)(posts - 1));
                LookDevKit.Cyl(c, "RailPost", new Vector3(x, y + 0.53f, zEdge + 0.08f), 0.028f, 1.06f, L.RailYellow, null, true, 10);
            }
            foreach (var ry in new[] { 1.05f, 0.55f })
                LookDevKit.Cyl(c, "Rail", new Vector3(rCx, y + ry, zEdge + 0.08f), 0.035f, rLen, L.RailYellow, new Vector3(0f, 0f, 90f), true, 10);
            LookDevKit.Box(c, "ToeBoard", new Vector3(rCx, y + 0.08f, zEdge + 0.08f), new Vector3(rLen, 0.12f, 0.02f), L.Hazard);
            // Fester Zaun-Kollider entlang des Front-Geländers (D180)
            var frontFence = new GameObject("RailCollider");
            frontFence.transform.SetParent(c, false);
            frontFence.transform.localPosition = new Vector3(rCx, y + 0.6f, zEdge + 0.08f);
            frontFence.AddComponent<BoxCollider>().size = new Vector3(rLen, 1.2f, 0.14f);
        }

        /// <summary>Rohrbündel unter der Decke und senkrechte Fallrohre an der Wand, mit Flanschen.</summary>
        static void BuildPipes(Transform parent, float xMax, float h, float zWall)
        {
            var p = BlockoutKit.Group(parent, "Pipes", Vector3.zero);
            var run = new[]
            {
                (y: h - 1.05f, z: zWall - 0.35f, r: 0.22f, m: L.SteelDark),
                (y: h - 1.55f, z: zWall - 0.3f, r: 0.15f, m: L.GreenPaint),
                (y: h - 1.9f, z: zWall - 0.25f, r: 0.1f, m: L.SteelPanel),
                (y: h - 0.75f, z: zWall - 1.2f, r: 0.18f, m: L.SteelFrame),
            };
            foreach (var s in run)
            {
                LookDevKit.Cyl(p, "Pipe", new Vector3(0f, s.y, s.z), s.r, 2f * xMax, s.m, new Vector3(0f, 0f, 90f), true, 16);
                for (float x = -xMax + 1.5f; x < xMax; x += 3f)
                    LookDevKit.Cyl(p, "Flange", new Vector3(x, s.y, s.z), s.r + 0.05f, 0.1f, L.SteelDark, new Vector3(0f, 0f, 90f), true, 16);
                for (float x = -xMax + 3f; x < xMax; x += 4.5f)
                    LookDevKit.Box(p, "Clamp", new Vector3(x, s.y + s.r + 0.08f, (s.z + zWall) * 0.5f), new Vector3(0.08f, 0.08f, zWall - s.z + 0.05f), L.SteelDark);
            }

            // Fallrohre (seitlich von Kammer und Tafeln)
            foreach (var x in new[] { -3.2f, 2.9f, 10.45f, -12.4f })
            {
                float top = h - 1.05f, bottom = 0.4f;
                LookDevKit.Cyl(p, "DownPipe", new Vector3(x, (top + bottom) * 0.5f, zWall - 0.25f), 0.13f, top - bottom, L.SteelPanel, null, true, 16);
                for (float y = bottom + 0.6f; y < top; y += 2.2f)
                    LookDevKit.Cyl(p, "Flange", new Vector3(x, y, zWall - 0.25f), 0.18f, 0.08f, L.SteelDark, null, true, 16);
                LookDevKit.Cyl(p, "Valve", new Vector3(x, 1.4f, zWall - 0.45f), 0.16f, 0.04f, L.RedPaint, new Vector3(90f, 0f, 0f), true, 16);
            }
        }

        /// <summary>Große Plan-Tafel (D227/D228): Kopfband, drei Zeilen mit Balken, Fußzeile, Lampe oben.</summary>
        public static GameObject BuildPlanBoard(Transform parent, Vector3 pos, float yaw)
        {
            const float w = 3.2f, h = 1.9f, headH = 0.36f, rowH = 0.42f, pad = 0.14f;
            var g = BlockoutKit.Group(parent, "HallPlanBoard", pos, yaw);
            var slate = BlockoutKit.Mat("LD_HallPlanSlate", LabMaterials.Hex("#141914"), 0f, 0.25f);
            var track = BlockoutKit.Mat("LD_HallPlanTrack", LabMaterials.Hex("#3A3D36"), 0f, 0.2f);
            var open = BlockoutKit.Emissive("LD_HallPlanFill", LabMaterials.Hex("#C9A24A"), 0.8f, false);
            var met = BlockoutKit.Emissive("LD_HallPlanFillMet", LabMaterials.Hex("#6FBF4F"), 0.8f, false);
            LookDevKit.Box(g, "Frame", new Vector3(0f, 0f, 0.02f), new Vector3(w + 0.14f, h + 0.14f, 0.06f), L.SteelFrame);
            LookDevKit.Box(g, "Slate", new Vector3(0f, -headH * 0.5f, -0.005f), new Vector3(w, h - headH, 0.02f), slate);
            LookDevKit.Box(g, "HeaderBand", new Vector3(0f, (h - headH) * 0.5f, -0.008f), new Vector3(w, headH, 0.025f), L.RedPaint);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Bolts(g, new Vector3(-w * 0.48f, s * (h * 0.5f + 0.035f), -0.015f), new Vector3(w * 0.48f, s * (h * 0.5f + 0.035f), -0.015f), 5, Vector3.back, L.Brass, 0.016f);
            LookDevKit.Box(g, "LampHood", new Vector3(0f, h * 0.5f + 0.12f, -0.18f), new Vector3(1.4f, 0.07f, 0.22f), L.SteelDark, new Vector3(20f, 0f, 0f));
            LookDevKit.Box(g, "LampStrip", new Vector3(0f, h * 0.5f + 0.09f, -0.20f), new Vector3(1.26f, 0.025f, 0.06f), L.LampBulb);

            const float inner = w - 2f * pad;
            var head = BoardText(g, "HeaderText", new Vector3(0f, (h - headH) * 0.5f, -0.026f), new Vector2(inner, headH), 2.7f, UiFonts.Bold, TMPro.TextAlignmentOptions.Center);
            var rows = new GameObject[3];
            var names = new TMPro.TMP_Text[3];
            var values = new TMPro.TMP_Text[3];
            var tracks = new Transform[3];
            var fills = new Transform[3];
            var rends = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var row = BlockoutKit.Group(g, "Row_" + i, new Vector3(0f, h * 0.5f - headH - 0.07f - rowH * (i + 0.5f), -0.02f));
                names[i] = BoardText(row, "Name", new Vector3(-inner * 0.29f, 0.05f, 0f), new Vector2(inner * 0.42f, 0.3f), 2.9f, UiFonts.Bold, TMPro.TextAlignmentOptions.Left);
                values[i] = BoardText(row, "Value", new Vector3(inner * 0.24f, 0.05f, 0f), new Vector2(inner * 0.52f, 0.3f), 2.9f, UiFonts.Mono, TMPro.TextAlignmentOptions.Right);
                tracks[i] = LookDevKit.Box(row, "Track", new Vector3(0f, -0.145f, 0.004f), new Vector3(inner, 0.07f, 0.01f), track, null, false).transform;
                var pivot = BlockoutKit.Group(row, "FillPivot", new Vector3(-inner * 0.5f, -0.145f, -0.002f));
                rends[i] = LookDevKit.Box(pivot, "Fill", new Vector3(inner * 0.5f, 0f, 0f), new Vector3(inner, 0.07f, 0.01f), open, null, false).GetComponent<Renderer>();
                fills[i] = pivot;
                rows[i] = row.gameObject;
            }
            var foot = BoardText(g, "FooterText", new Vector3(0f, -h * 0.5f + 0.11f, -0.02f), new Vector2(inner, 0.18f), 1.5f, UiFonts.Body, TMPro.TextAlignmentOptions.Center);
            foot.color = new Color(0.78f, 0.7f, 0.54f);
            g.gameObject.AddComponent<HallPlanBoard>().Setup(head, foot, rows, names, values, tracks, fills, rends, open, met);
            return g.gameObject;
        }

        static TMPro.TMP_Text BoardText(Transform parent, string name, Vector3 pos, Vector2 size, float maxSize, TMPro.TMP_FontAsset font, TMPro.TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TMPro.TextMeshPro>();
            t.rectTransform.sizeDelta = size;
            t.font = font;
            t.alignment = align;
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.6f;
            t.fontSizeMax = maxSize;
            t.color = LabMaterials.CreamText;
            t.text = "";
            return t;
        }

        /// <summary>Hohes Stoffbanner mit Emblem, Leiste oben und unten – weht dezent in der Hallenluft (D227).</summary>
        static void TallBanner(Transform parent, Vector3 pos, string key, float yaw = 0f)
        {
            const float w = 2.1f, hgt = 5.4f;
            var g = BlockoutKit.Group(parent, "TallBanner", pos, yaw);
            LookDevKit.Cyl(g, "TopBar", new Vector3(0f, hgt * 0.5f + 0.05f, -0.02f), 0.05f, w + 0.3f, L.Brass, new Vector3(0f, 0f, 90f), true, 12);
            var pivot = BlockoutKit.Group(g, "SwayPivot", new Vector3(0f, hgt * 0.5f, 0f));
            pivot.gameObject.AddComponent<BannerSway>();
            LookDevKit.Box(pivot, "Cloth", new Vector3(0f, -hgt * 0.5f, 0f), new Vector3(w, hgt, 0.02f), L.BannerRed, null, false);
            LookDevKit.Cyl(pivot, "BottomBar", new Vector3(0f, -hgt - 0.03f, -0.02f), 0.04f, w + 0.1f, L.SteelDark, new Vector3(0f, 0f, 90f), false, 12);
            var emb = LookDevKit.Plane(pivot, "Emblem", new Vector3(0f, -0.95f, -0.015f), new Vector2(1.35f, 1.35f), L.EmblemCream);
            BlockoutKit.SetStatic(emb, false);
            LookDevKit.Label(pivot, "Text", key, new Vector3(0f, -hgt * 0.5f - 0.55f, -0.015f), 4.6f, LabMaterials.CreamText);
        }

        /// <summary>Käfiglampe an der Wand mit warm leuchtendem Kolben und gebackenem Licht.</summary>
        static void WallLamp(Transform parent, Vector3 pos, bool withLight, float yaw = 0f)
        {
            var g = BlockoutKit.Group(parent, "WallLamp", pos, yaw);
            LookDevKit.Box(g, "Mount", new Vector3(0f, 0f, -0.04f), new Vector3(0.22f, 0.3f, 0.08f), L.SteelDark);
            LookDevKit.Cyl(g, "Arm", new Vector3(0f, 0.05f, -0.22f), 0.025f, 0.36f, L.SteelDark, new Vector3(90f, 0f, 0f), true, 8);
            BlockoutKit.MeshObj(g, "Shade", MeshFactory.Cone(0.22f, 0.18f), new Vector3(0f, 0.06f, -0.42f), L.SteelDark);
            var bulb = BlockoutKit.Sphere(g, "Bulb", new Vector3(0f, 0.0f, -0.42f), 0.08f, L.LampBulb);
            bulb.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (!withLight) return;

            var lightGo = new GameObject("WallLamp_Baked");
            lightGo.transform.SetParent(g, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.15f, -0.6f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.color = LabMaterials.Hex("#FFC27A");
            l.intensity = 4f;
            l.range = 5.5f;
            l.shadows = LightShadows.Soft;
            lightGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
        }
    }
}
