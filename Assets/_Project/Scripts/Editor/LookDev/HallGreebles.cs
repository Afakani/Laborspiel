using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using L = PlanErfuellt.EditorTools.LookDevMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Wenige Technik-Details an Hallenwänden und Decke (D254): Augen im Lüftungsgitter, verknotetes Rohr, Lüfter mit
    /// Brett als Flügel, defekte Heizkörper, Lüftungskanal. Die Gags stehen für sich, ohne Erklärschilder.
    /// Alles sitzt über Kopfhöhe oder flach an der Wand, ohne Kollider.
    /// Je Wand: Ursprung am Boden, x nach rechts, Raum in Richtung -Z.
    /// </summary>
    public static class HallGreebles
    {
        const string RootName = "HallGreebles";
        static int count;

        [MenuItem("Plan erfüllt/Labor: Wanddetails und Lichtstrahlen setzen")]
        public static void Patch()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Json/Texte_de.json");
            BlockoutKit.Begin(new TextDatabase(json.text, cfg.anger.tiers));
            LabMaterials.Init();
            LookDevKit.Begin();
            LookDevMaterials.Init();
            var env = GameObject.Find("--- Environment").transform;
            Build(env, cfg.layout);
            HallLightShafts.Build(env, cfg.layout);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == "Radiator") BedroomSticker(t);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(env.gameObject.scene);
        }

        public static void Build(Transform env, LayoutConfig layout)
        {
            var old = env.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = BlockoutKit.Group(env, RootName, Vector3.zero);
            GreebleBatch.BeginAsset();
            count = 0;
            var r = layout.room;
            Front(BlockoutKit.Group(root, "Front", new Vector3(0f, 0f, -r.frontWallZ)));
            Back(BlockoutKit.Group(root, "Back", new Vector3(0f, 0f, -r.backWallZ), 180f));
            Left(BlockoutKit.Group(root, "Left", new Vector3(-r.sideWallX, 0f, 0f), -90f));
            Right(BlockoutKit.Group(root, "Right", new Vector3(r.sideWallX, 0f, 0f), 90f));
            Duct(BlockoutKit.Group(root, "Duct", new Vector3(0f, 7.72f, -5.3f)), r.sideWallX);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Aufkleber am Heizkörper im Schlafraum (steht andersherum).</summary>
        public static void BedroomSticker(Transform radiator) => DefectSticker(radiator, new Vector3(0.08f, 0.55f, 0.07f), 7f, 180f);

        // ---------- Wände ----------

        // Bewusst wenig (Nutzerwunsch): je Wand höchstens ein, zwei Dinge, der Rest bleibt kahl.

        static void Front(Transform w)
        {
            Fuses(w, -10.4f, 5.1f);
            Vent(w, 9.2f, 5.4f, 1.4f, 0.85f);
        }

        static void Back(Transform w)
        {
            EyeVent(w, -3.5f, 5.95f, 1.9f, 0.95f);
            Knot(w, 3.35f, 6.15f);
            foreach (float x in new[] { -3.5f, 3.35f }) Spotter(w, x, 5.8f);
        }

        static void Left(Transform w)
        {
            Fan(w, -3.05f, 5.22f, 0.68f);
            Spotter(w, -3.05f, 5.4f);
        }

        static void Right(Transform w)
        {
            Radiator(w, 4.3f, -9f);
            Radiator(w, 10.2f, 13f);
        }

        // ---------- Bausteine ----------

        /// <summary>Lüftungsgitter: Rahmen, dunkler Schacht, schräge Lamellen.</summary>
        static void Vent(Transform w, float x, float y, float vw, float vh, float gap = 0.13f)
        {
            var b = new GreebleBatch();
            VentFrame(b, x, y, vw, vh);
            for (float v = -vh * 0.5f + 0.1f; v <= vh * 0.5f - 0.06f; v += gap)
                b.Box(new Vector3(x, y + v, -0.08f), new Vector3(vw - 0.1f, 0.1f, 0.018f), L.SteelPanel, new Vector3(-38f, 0f, 0f));
            b.Flush(w, "Vent_" + count++);
        }

        static void VentFrame(GreebleBatch b, float x, float y, float vw, float vh)
        {
            b.Box(new Vector3(x, y, -0.01f), new Vector3(vw, vh, 0.02f), LabMaterials.Black);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Box(new Vector3(x + s * vw * 0.5f, y, -0.07f), new Vector3(0.1f, vh + 0.1f, 0.14f), L.SteelFrame);
                b.Box(new Vector3(x, y + s * vh * 0.5f, -0.07f), new Vector3(vw - 0.1f, 0.1f, 0.14f), L.SteelFrame);
                for (int i = 0; i < 4; i++) b.Bolt(new Vector3(x + (i / 3f - 0.5f) * vw, y + s * vh * 0.5f, -0.15f), L.Brass);
            }
        }

        /// <summary>Gitter mit zwei Augen dahinter, die dem Spieler nachschauen.</summary>
        static void EyeVent(Transform w, float x, float y, float vw, float vh)
        {
            var b = new GreebleBatch();
            VentFrame(b, x, y, vw, vh);
            // Nur senkrechte Stäbe und Mittelspalt, damit man die Augen sieht
            for (int i = 1; i < 9; i++)
                b.Cyl(new Vector3(x - vw * 0.5f + vw * i / 9f, y, -0.13f), 0.014f, vh - 0.1f, L.SteelPanel, default, 8);
            var g = b.Flush(w, "EyeVent");
            var eyes = BlockoutKit.Group(g, "Eyes", new Vector3(x, y, -0.03f));
            var white = BlockoutKit.Emissive("LD_VentEye", LabMaterials.Hex("#F4E9B8"), 1.1f, false);
            var pupils = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var c = new Vector3(i == 0 ? -0.2f : 0.2f, 0f, 0f);
                LookDevKit.Cyl(eyes, "White", c, 0.135f, 0.012f, white, new Vector3(90f, 0f, 0f), false);
                pupils[i] = LookDevKit.Cyl(eyes, "Pupil", c + new Vector3(0f, 0f, -0.012f), 0.052f, 0.01f, LabMaterials.Black, new Vector3(90f, 0f, 0f), false).transform;
            }
            NoShadow(eyes);
            g.gameObject.AddComponent<VentEyes>().Setup(eyes, pupils);
        }

        static void Fuses(Transform w, float x, float y)
        {
            var b = new GreebleBatch();
            b.Box(new Vector3(x, y, -0.09f), new Vector3(0.8f, 1.05f, 0.18f), L.SteelPanel);
            b.Box(new Vector3(x, y, -0.19f), new Vector3(0.7f, 0.95f, 0.025f), L.GreenPaint);
            b.Box(new Vector3(x + 0.27f, y, -0.22f), new Vector3(0.035f, 0.18f, 0.04f), L.Brass);
            for (int i = 0; i < 3; i++) b.Cyl(new Vector3(x - 0.2f + i * 0.16f, y + 0.33f, -0.21f), 0.035f, 0.03f, i == 1 ? L.BarYellow : i == 0 ? L.BarGreen : LabMaterials.Black, new Vector3(90f, 0f, 0f));
            b.Box(new Vector3(x - 0.06f, y - 0.05f, -0.205f), new Vector3(0.36f, 0.28f, 0.01f), L.Hazard);
            for (int i = 0; i < 3; i++)
            {
                float cx = x - 0.24f + i * 0.24f, top = y + 0.9f + i * 0.18f;
                b.Pipe(L.SteelDark, 0.03f, 0.08f, new Vector3(cx, y + 0.5f, -0.09f), new Vector3(cx, top, -0.09f), new Vector3(cx + (i == 0 ? -0.7f : 0.7f), top, -0.09f), new Vector3(cx + (i == 0 ? -0.7f : 0.7f), top, 0.1f));
            }
            b.Flush(w, "Fuses_" + count++);
        }

        /// <summary>Rohr mit echtem Knoten, genau nach Plan verlegt.</summary>
        static void Knot(Transform w, float x, float y)
        {
            var b = new GreebleBatch();
            var pts = new List<Vector3> { new Vector3(x - 1.3f, y, 0.1f), new Vector3(x - 1.3f, y, -0.1f), new Vector3(x - 1.22f, y, -0.19f), new Vector3(x - 1.1f, y, -0.22f) };
            // Überhandknoten: Schlaufe mit Kreuzungen vorn und hinten
            var key = new[]
            {
                new Vector3(-0.75f, -0.02f, -0.22f), new Vector3(-0.25f, -0.28f, -0.36f), new Vector3(0.38f, -0.3f, -0.2f), new Vector3(0.55f, 0.15f, -0.18f),
                new Vector3(0.1f, 0.5f, -0.3f), new Vector3(-0.4f, 0.3f, -0.42f), new Vector3(-0.32f, -0.25f, -0.14f), new Vector3(0.05f, -0.5f, -0.2f), new Vector3(0.42f, -0.22f, -0.42f), new Vector3(0.75f, 0.02f, -0.26f)
            };
            for (int i = 0; i < key.Length - 1; i++)
            {
                var p0 = i > 0 ? key[i - 1] : new Vector3(-1.1f, 0f, -0.22f);
                var p3 = i + 2 < key.Length ? key[i + 2] : new Vector3(1.1f, 0f, -0.22f);
                for (int k = 0; k < 8; k++) pts.Add(new Vector3(x, y, 0f) + CatmullRom(p0, key[i], key[i + 1], p3, k / 8f));
            }
            pts.AddRange(new[] { new Vector3(x + 0.75f, y + 0.02f, -0.26f), new Vector3(x + 1.1f, y, -0.22f), new Vector3(x + 1.22f, y, -0.19f), new Vector3(x + 1.3f, y, -0.1f), new Vector3(x + 1.3f, y, 0.1f) });
            b.Curve(L.RailYellow, 0.1f, pts);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Cyl(new Vector3(x + s * 0.98f, y, -0.22f), 0.145f, 0.08f, L.SteelDark, new Vector3(0f, 0f, 90f), 14);
            }
            var g = b.Flush(w, "Knot");
        }

        static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        /// <summary>Wandlüfter mit drehenden Flügeln vor fahlem Gegenlicht.</summary>
        static void Fan(Transform w, float x, float y, float r)
        {
            var b = new GreebleBatch();
            b.Box(new Vector3(x, y, -0.02f), new Vector3(r * 2.35f, r * 2.35f, 0.04f), L.SteelPanel);
            b.Ring(new Vector3(x, y, -0.14f), r, r + 0.08f, 0.26f, L.SteelFrame, 32);
            b.Cyl(new Vector3(x, y, -0.045f), r, 0.012f, BlockoutKit.Emissive("LD_FanSky", LabMaterials.Hex("#8C9A9E"), 0.35f, false), new Vector3(90f, 0f, 0f), 32);
            foreach (float a in new[] { 0f, 90f }) b.Box(new Vector3(x, y, -0.25f), new Vector3(r * 2f, 0.03f, 0.02f), L.SteelDark, new Vector3(0f, 0f, a + 45f), true);
            foreach (var c in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
                b.Bolt(new Vector3(x + c.x * r * 1.08f, y + c.y * r * 1.08f, -0.05f), L.Brass, 0.035f);
            var g = b.Flush(w, "Fan");
            var rotor = new GreebleBatch();
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, 0f, i * 72f);
                // Ein Flügel fehlte, da klebt jetzt ein Brett
                bool plank = i == 0;
                rotor.Box(q * new Vector3(r * 0.5f, 0f, 0f), new Vector3(r * 0.8f, r * (plank ? 0.26f : 0.42f), plank ? 0.03f : 0.012f), plank ? L.Wood : L.SteelDark, (q * Quaternion.Euler(plank ? 6f : 24f, 0f, 0f)).eulerAngles, true);
                if (plank) foreach (float d in new[] { 0.24f, 0.36f }) rotor.Box(q * new Vector3(r * d, 0f, 0f), new Vector3(0.05f, r * 0.3f, 0.045f), L.WhitePaint, q.eulerAngles + new Vector3(6f, 0f, 9f), true);
            }
            rotor.Cyl(Vector3.zero, r * 0.17f, 0.12f, L.SteelDark, new Vector3(90f, 0f, 0f), 16);
            var rg = rotor.Flush(g, "Rotor", false);
            rg.localPosition = new Vector3(x, y, -0.15f);
            rg.gameObject.AddComponent<FanSpin>();
        }

        /// <summary>Kleiner Wandstrahler am Ausleger, leuchtet auf die Stelle (x, y). Licht nur gebacken, kostet im Spiel nichts.</summary>
        static void Spotter(Transform w, float x, float y)
        {
            const float up = 1.35f, outward = 0.95f;
            var head = new Vector3(x, y + up, -outward);
            var aim = Quaternion.LookRotation(new Vector3(0f, -up, outward));
            var b = new GreebleBatch();
            b.Pipe(L.SteelDark, 0.022f, 0.08f, new Vector3(x, y + up + 0.12f, 0.05f), new Vector3(x, y + up + 0.12f, -outward), head);
            b.Cyl(head, 0.1f, 0.2f, L.SteelDark, (aim * Quaternion.Euler(90f, 0f, 0f)).eulerAngles, 14);
            b.Cyl(head + aim * Vector3.forward * 0.105f, 0.08f, 0.01f, L.LampBulb, (aim * Quaternion.Euler(90f, 0f, 0f)).eulerAngles, 14);
            var g = b.Flush(w, "Spotter_" + count++);
            var go = new GameObject("Light");
            go.transform.SetParent(g, false);
            go.transform.localPosition = head + aim * Vector3.forward * 0.15f;
            go.transform.localRotation = aim;
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.color = LabMaterials.Hex("#FFCF90");
            l.intensity = 7f;
            l.range = 6f;
            l.spotAngle = 105f;
            l.innerSpotAngle = 40f;
            l.shadows = LightShadows.Soft;
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
        }

        static void Radiator(Transform w, float x, float tilt)
        {
            const float rw = 2f, rh = 0.95f, y = 0.72f;
            var b = new GreebleBatch();
            for (int i = 0; i < 15; i++)
            {
                float cx = x - rw * 0.5f + rw * i / 14f;
                b.Cyl(new Vector3(cx, y, -0.14f), 0.05f, rh, L.WhitePaint, default, 10);
            }
            foreach (float s in new[] { -1f, 1f }) b.Pipe(L.WhitePaint, 0.055f, 0.1f, new Vector3(x - rw * 0.53f, y + s * rh * 0.43f, -0.14f), new Vector3(x + rw * 0.53f, y + s * rh * 0.43f, -0.14f));
            b.Pipe(L.SteelDark, 0.035f, 0.08f, new Vector3(x + rw * 0.5f, y - rh * 0.43f, -0.14f), new Vector3(x + rw * 0.5f + 0.25f, y - rh * 0.43f, -0.14f), new Vector3(x + rw * 0.5f + 0.25f, 0f, -0.14f));
            b.Cyl(new Vector3(x + rw * 0.5f + 0.1f, y - rh * 0.43f, -0.22f), 0.07f, 0.03f, L.RedPaint, new Vector3(90f, 0f, 0f), 12);
            var g = b.Flush(w, "Radiator_" + count++);
            DefectSticker(g, new Vector3(x + tilt * 0.02f, 0.76f, -0.21f), tilt);
        }

        /// <summary>Großer runder Lüftungskanal quer durch die Halle, mit Auslässen und einem geflickten Stück.</summary>
        static void Duct(Transform g, float xMax)
        {
            const float r = 0.36f;
            var along = new Vector3(0f, 0f, 90f);
            for (float x = -xMax + 1f; x < xMax; x += 2f)
            {
                // Stück für Stück, damit jedes sein eigenes gebackenes Licht bekommt
                var b = new GreebleBatch();
                b.Cyl(new Vector3(x, 0f, 0f), r, 2f, L.SteelPanel, along, 24);
                b.Cyl(new Vector3(x - 1f, 0f, 0f), r + 0.035f, 0.09f, L.SteelFrame, along, 24);
                for (int i = -2; i <= 2; i++) b.Cyl(new Vector3(x + i * 0.33f, 0f, 0f), r + 0.008f, 0.025f, L.SteelPanel, along, 24);
                foreach (float s in new[] { -1f, 1f }) b.Box(new Vector3(x - 0.7f, 0.25f, s * (r + 0.02f)), new Vector3(0.05f, 0.5f, 0.02f), L.SteelDark, default, true);
                b.Flush(g, "Duct_" + count++);
            }
            foreach (float x in new[] { -8f, 0.5f, 8.5f })
            {
                var b = new GreebleBatch();
                b.Box(new Vector3(x, -r - 0.05f, 0f), new Vector3(1.1f, 0.24f, 0.5f), L.SteelFrame, default, true);
                for (int i = 0; i < 6; i++) b.Box(new Vector3(x - 0.42f + i * 0.17f, -r - 0.17f, 0f), new Vector3(0.1f, 0.015f, 0.44f), L.SteelDark, new Vector3(0f, 0f, 30f), true);
                b.Flush(g, "Outlet_" + count++);
            }
            // Flicken aus Klebeband
            var t = new GreebleBatch();
            foreach (var (x, a) in new[] { (3.9f, 82f), (4.15f, 97f), (4.45f, 86f), (4.7f, 94f) })
                t.Cyl(new Vector3(x, 0f, 0f), r + 0.02f, 0.16f, L.WhitePaint, new Vector3(0f, 0f, a), 24);
            var tape = t.Flush(g, "Tape");
            NoShadow(tape);
        }

        /// <summary>Schief aufgeklebter DEFEKT-Aufkleber, Vorderseite zeigt nach -Z.</summary>
        public static void DefectSticker(Transform parent, Vector3 pos, float tilt, float yaw = 0f)
        {
            var old = parent.Find("DefectSticker");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var size = new Vector2(0.66f, 0.24f);
            var g = BlockoutKit.Group(parent, "DefectSticker", pos);
            g.localEulerAngles = new Vector3(0f, yaw, tilt);
            LookDevKit.Box(g, "Paper", Vector3.zero, new Vector3(size.x, size.y, 0.008f), BlockoutKit.Mat("LD_StickerYellow", LabMaterials.Hex("#D9AE2E"), 0f, 0.25f));
            var go = new GameObject("Text");
            go.transform.SetParent(g, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.008f);
            var t = go.AddComponent<TextMeshPro>();
            t.font = BlockoutKit.SignFont;
            t.color = LabMaterials.Hex("#1A1410");
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.1f;
            t.fontSizeMax = 3f;
            t.rectTransform.sizeDelta = size * 0.9f;
            t.text = BlockoutKit.Texts.Get("ui.greebles.defect");
            go.AddComponent<StationSign>().Setup("ui.greebles.defect", t, false);
            NoShadow(g);
        }

        static void NoShadow(Transform t)
        {
            foreach (var m in t.GetComponentsInChildren<MeshRenderer>(true)) m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }
    }
}
