using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using B = PlanErfuellt.EditorTools.BlockoutKit;
using K = PlanErfuellt.EditorTools.LookDevKit;
using L = PlanErfuellt.EditorTools.LookDevMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Schlachtungskammer hinter der Frontwand am Bandende (D256): Kachelraum mit Glasfront und Glastür, Band bis vor ein Podest,
    /// darauf der Schlächter mit der schwarzen Axt, innen an der Scheibe ein Scheibenwischer, an der Rückwand die Wurststange.
    /// Ursprung: Mitte des Bandes auf der Vorderseite der Wand, +Z in den Raum hinein. Man kann nicht hineingehen.
    /// </summary>
    public static class ButcherRoomBuilder
    {
        public const float OpenHalfWidth = 1.75f, OpenHeight = 2.7f;
        const string RootName = "ButcherRoom";
        const float Sill = 0.45f, GlassZ = 0.25f, RoomHalf = 3.4f, RoomZ0 = 0.5f, RoomZ1 = 6.4f, RoomH = 5.3f;

        [MenuItem("Plan erfüllt/Labor: Schlachtungskammer setzen")]
        public static void Patch()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Json/Texte_de.json");
            B.Begin(new TextDatabase(json.text, cfg.anger.tiers));
            LabMaterials.Init();
            K.Begin();
            L.Init();
            var env = GameObject.Find("--- Environment").transform;
            LabEnvironmentBuilder.BuildFrontWall(env.Find("Shell"), cfg.layout);
            Build(env, cfg.layout, cfg.butcher);
            Object.FindAnyObjectByType<AudioService>().Setup(AudioBuilder.LoadClips());
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(env.gameObject.scene);
        }

        public static void Build(Transform env, LayoutConfig layout, ButcherConfig cfg)
        {
            var old = env.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var belt = layout.belt;
            var root = B.Group(env, RootName, new Vector3(belt.xMax - belt.halfWidth, 0f, -layout.room.frontWallZ));
            Shell(root);
            float podiumZ = cfg.standDepth + 0.6f;
            BeltEnd(root, belt, podiumZ);
            Lamp(root, cfg.standDepth);
            var door = GlassFront(root, belt, out var wiper, out var splat);
            var sausages = Sausages(root);

            // Er steht schräg hinter dem Tier, damit man das Axtblatt von der Seite sieht; der Hieb landet in der Bandmitte
            const float yaw = 130f, scale = 1.12f, reach = 2.1f;
            var facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var figure = B.Group(root, "Butcher", new Vector3(-facing.x * reach, belt.height, cfg.standDepth - facing.z * reach), yaw);
            Butcher(figure, out var body, out var axe, out var head, out var right, out var left);
            figure.localScale = Vector3.one * scale;

            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            // Unsichtbare Scheibe: Blick und Spieler enden an der Glasfront
            var block = root.gameObject.AddComponent<BoxCollider>();
            block.center = new Vector3(0f, OpenHeight * 0.5f, GlassZ);
            block.size = new Vector3(OpenHalfWidth * 2f, OpenHeight, 0.1f);
            root.gameObject.AddComponent<ButcherRoom>().Setup(door, wiper, splat, body, axe, head, right, left, sausages);
            AssetDatabase.SaveAssets();
        }

        // ---------- Raum ----------

        static void Shell(Transform root)
        {
            var tile = B.Mat("LD_ButTile", LabMaterials.Hex("#A89F80"), 0f, 0.62f);
            float depth = RoomZ1 - RoomZ0, zMid = (RoomZ0 + RoomZ1) * 0.5f;
            K.Box(root, "Floor", new Vector3(0f, -0.05f, (RoomZ1 + 0.2f) * 0.5f), new Vector3(RoomHalf * 2f, 0.1f, RoomZ1 - 0.2f), L.FloorConcrete);
            K.Box(root, "Ceiling", new Vector3(0f, RoomH + 0.05f, zMid), new Vector3(RoomHalf * 2f, 0.1f, depth), L.WallConcrete);
            void Wall(string name, Vector3 c, Vector3 size, Vector3 inward)
            {
                // Unten Kacheln, darüber heller Putz (davor sieht man die schwarze Axt), dazwischen ein roter Streifen
                K.Box(root, name + "_Tile", new Vector3(c.x, 1.05f, c.z), new Vector3(size.x, 2.1f, size.z), tile);
                K.Box(root, name + "_Upper", new Vector3(c.x, (2.1f + RoomH) * 0.5f, c.z), new Vector3(size.x, RoomH - 2.1f, size.z), L.Plaster);
                K.Box(root, name + "_Stripe", new Vector3(c.x, 2.1f, c.z) + inward * 0.06f, new Vector3(Mathf.Abs(inward.x) > 0f ? 0.02f : size.x, 0.09f, Mathf.Abs(inward.z) > 0f ? 0.02f : size.z), L.RedPaint);
            }
            Wall("Back", new Vector3(0f, 0f, RoomZ1 + 0.05f), new Vector3(RoomHalf * 2f, 0f, 0.1f), Vector3.back);
            Wall("Left", new Vector3(-RoomHalf - 0.05f, 0f, zMid), new Vector3(0.1f, 0f, depth), Vector3.right);
            Wall("Right", new Vector3(RoomHalf + 0.05f, 0f, zMid), new Vector3(0.1f, 0f, depth), Vector3.left);
            // Dünne Kachelfugen
            var grout = B.Mat("LD_ButGrout", LabMaterials.Hex("#4A443A"), 0f, 0.1f);
            for (int i = 1; i < 6; i++) K.Box(root, "GroutH", new Vector3(0f, i * 0.35f, RoomZ1 - 0.002f), new Vector3(RoomHalf * 2f, 0.012f, 0.006f), grout);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (RoomHalf - 0.002f);
                for (int i = 1; i < 6; i++) K.Box(root, "GroutH", new Vector3(x, i * 0.35f, zMid), new Vector3(0.006f, 0.012f, depth), grout);
                for (float z = RoomZ1 - 0.35f; z > RoomZ0; z -= 0.35f) K.Box(root, "GroutV", new Vector3(x, 1.03f, z), new Vector3(0.006f, 2.06f, 0.012f), grout);
            }
            for (int i = -9; i <= 9; i++) K.Box(root, "GroutV", new Vector3(i * 0.35f, 1.03f, RoomZ1 - 0.002f), new Vector3(0.012f, 2.06f, 0.006f), grout);
        }

        static void BeltEnd(Transform root, BeltLayout b, float podiumZ)
        {
            float z0 = -0.05f, len = podiumZ - z0, mid = (podiumZ + z0) * 0.5f;
            K.Box(root, "Belt", new Vector3(0f, b.height * 0.5f, mid), new Vector3(b.halfWidth * 2f, b.height, len), L.Rubber);
            foreach (float side in new[] { -1f, 1f })
                K.Box(root, "BeltRail", new Vector3(side * (b.halfWidth + 0.06f), b.height * 0.5f + 0.05f, mid), new Vector3(0.12f, b.height + 0.1f, len), L.SteelFrame);
            K.Box(root, "Podium", new Vector3(0f, b.height * 0.5f, (podiumZ + RoomZ1) * 0.5f), new Vector3(RoomHalf * 2f - 0.5f, b.height, RoomZ1 - podiumZ), L.SteelDark);
            K.Box(root, "PodiumEdge", new Vector3(0f, b.height - 0.06f, podiumZ - 0.01f), new Vector3(RoomHalf * 2f - 0.5f, 0.12f, 0.02f), L.Hazard);
        }

        static void Lamp(Transform root, float z)
        {
            K.Box(root, "LampHousing", new Vector3(0f, RoomH - 0.08f, z), new Vector3(1.5f, 0.14f, 0.34f), L.SteelDark);
            K.Box(root, "LampTube", new Vector3(0f, RoomH - 0.17f, z), new Vector3(1.35f, 0.05f, 0.16f), B.Emissive("LD_ButLamp", LabMaterials.Hex("#E8F2D8"), 3f, false));
            var go = new GameObject("RoomLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 3.3f, RoomZ0 + 0.15f);
            // Strahlt von der Glasfront weg nach hinten, sonst schiene es durch die Wand an den Laufsteg
            go.transform.localEulerAngles = new Vector3(28f, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 150f;
            l.innerSpotAngle = 110f;
            l.color = LabMaterials.Hex("#E9F0D2");
            l.intensity = 24f;
            l.range = 9.5f;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }

        // ---------- Glasfront ----------

        static Transform GlassFront(Transform root, BeltLayout b, out Transform wiper, out Renderer splat)
        {
            var glass = K.Glass("LD_ButGlass", new Color(0.8f, 0.92f, 0.88f, 0.07f), 0.96f);
            var g = B.Group(root, "GlassFront", new Vector3(0f, 0f, GlassZ));
            float w = OpenHalfWidth, doorHalf = b.halfWidth + 0.12f, paneW = w - doorHalf, paneH = OpenHeight - Sill;
            foreach (float s in new[] { -1f, 1f })
            {
                K.Box(g, "Jamb", new Vector3(s * (w - 0.04f), OpenHeight * 0.5f, 0f), new Vector3(0.08f, OpenHeight, 0.56f), L.SteelFrame);
                K.Box(g, "DoorPost", new Vector3(s * doorHalf, OpenHeight * 0.5f, 0f), new Vector3(0.07f, OpenHeight, 0.12f), L.SteelFrame);
                K.Box(g, "Sill", new Vector3(s * (doorHalf + paneW * 0.5f), Sill * 0.5f, 0f), new Vector3(paneW, Sill, 0.3f), L.SteelPanel);
                K.Box(g, "SidePane", new Vector3(s * (doorHalf + paneW * 0.5f), Sill + paneH * 0.5f, 0f), new Vector3(paneW, paneH, 0.03f), glass);
            }
            K.Box(g, "Head", new Vector3(0f, OpenHeight - 0.04f, 0.19f), new Vector3(w * 2f, 0.08f, 0.16f), L.SteelFrame);
            K.Box(g, "HeadFront", new Vector3(0f, OpenHeight - 0.04f, -0.17f), new Vector3(w * 2f, 0.08f, 0.2f), L.SteelFrame);

            // Glastür fährt nach oben in die Wand
            var door = B.Group(g, "Door", Vector3.zero);
            float h = OpenHeight - b.height - 0.01f;
            K.Box(door, "Pane", new Vector3(0f, b.height + 0.01f + h * 0.5f, 0f), new Vector3(doorHalf * 2f - 0.07f, h, 0.03f), glass, null, false);
            K.Box(door, "Foot", new Vector3(0f, b.height + 0.05f, 0f), new Vector3(doorHalf * 2f - 0.07f, 0.08f, 0.05f), L.Hazard, null, false);

            // Spritzer über die ganze Front, dahinter liegt nur der Wischer
            var mat = SplatMaterial(w * 2f, paneH);
            var quad = B.Quad(g, "Splat", new Vector3(0f, Sill + paneH * 0.5f, 0.045f), new Vector2(w * 2f, paneH), mat, false);
            splat = quad.GetComponent<Renderer>();
            splat.shadowCastingMode = ShadowCastingMode.Off;
            splat.enabled = false;

            wiper = B.Group(g, "Wiper", new Vector3(0f, Sill + 0.05f, 0.03f));
            K.Cyl(wiper, "Hub", Vector3.zero, 0.055f, 0.07f, L.BlackPaint, new Vector3(90f, 0f, 0f), false, 16);
            K.Box(wiper, "Arm", new Vector3(-0.55f, 0.012f, 0f), new Vector3(1.1f, 0.03f, 0.02f), L.Chrome, null, false);
            K.Box(wiper, "Blade", new Vector3(-1.2f, 0.012f, 0f), new Vector3(1.55f, 0.045f, 0.03f), L.Rubber, null, false);
            return door;
        }

        static Material SplatMaterial(float width, float height)
        {
            const string path = "Assets/_Project/Art/Materials/LookDev/M_LD_GlassSplat.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("PlanErfuellt/GlassSplat"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetVector("_Size", new Vector4(width, height, 0.05f, 2f));
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Würste ----------

        static GameObject[] Sausages(Transform root)
        {
            var rail = B.Group(root, "SausageRail", new Vector3(0f, 2.62f, RoomZ1 - 0.35f));
            K.Cyl(rail, "Rail", Vector3.zero, 0.022f, RoomHalf * 2f, L.Chrome, new Vector3(0f, 0f, 90f), true, 12);
            var skin = B.Mat("LD_ButSausage", LabMaterials.Hex("#8E3A26"), 0f, 0.6f);
            var twine = B.Mat("LD_ButTwine", LabMaterials.Hex("#D8C9A0"), 0f, 0.1f);
            var list = new List<GameObject>();
            // Rechts neben dem Schlächter, von innen nach außen
            foreach (float x in new[] { 0.3f, 0.65f, 1f, 1.35f, 1.7f, 2.05f })
            {
                var s = B.Group(rail, "Sausage", new Vector3(x, 0f, -0.04f));
                K.Cyl(s, "Hook", new Vector3(0f, -0.07f, 0f), 0.008f, 0.16f, L.Chrome, null, false, 8);
                for (int i = 0; i < 3; i++)
                {
                    var link = B.Sphere(s, "Link", new Vector3(0f, -0.3f - i * 0.3f, 0f), 0.1f, skin, false);
                    link.transform.localScale = new Vector3(0.15f, 0.31f, 0.15f);
                    link.transform.localEulerAngles = new Vector3(0f, 0f, i % 2 == 0 ? 7f : -7f);
                    B.Sphere(s, "Twine", new Vector3(0f, -0.15f - i * 0.3f, 0f), 0.03f, twine, false);
                }
                list.Add(s.gameObject);
            }
            return list.ToArray();
        }

        // ---------- Schlächter ----------

        static void Butcher(Transform figure, out Transform body, out Transform axe, out Transform head, out ButcherRoom.Arm right, out ButcherRoom.Arm left)
        {
            // Mantel, Mützenband und Augen wie bei den Stasi-Leuten (LookDevStasi), Mütze wie beim Kommissar
            var coat = B.Mat("LD_ButCoat", LabMaterials.Hex("#0B0B0D"), 0.1f, 0.6f);
            var trousers = B.Mat("LD_ButTrousers", LabMaterials.Hex("#1E1F1B"), 0f, 0.15f);
            var apron = B.Mat("LD_ButApron", LabMaterials.Hex("#4B463A"), 0f, 0.38f);
            var stain = B.Mat("LD_ButStain", LabMaterials.Hex("#3A0505"), 0f, 0.72f);
            var skin = B.Mat("LD_ButSkin", LabMaterials.Hex("#6F6C62"), 0f, 0.28f);
            var hollow = B.Mat("LD_StasiBand", LabMaterials.Hex("#050505"), 0f, 0f);
            var leather = B.Mat("LD_ButLeather", LabMaterials.Hex("#14110F"), 0f, 0.28f);
            var iron = B.Mat("LD_ButAxe", LabMaterials.Hex("#0D0D0F"), 0.5f, 0.6f);
            var cap = B.Mat("LD_ButCap", LabMaterials.Hex("#3E4239"), 0f, 0.15f);
            var red = B.Mat("LD_ButBand", LabMaterials.Hex("#7A0E0E"), 0f, 0.2f);
            var star = B.Mat("LD_StasiRed", LabMaterials.Hex("#A01410"), 0f, 0.4f);
            var visor = B.Mat("LD_StasiBlack", LabMaterials.Hex("#030303"), 0.2f, 0.85f);
            var eyes = B.Emissive("LD_StasiGlint", LabMaterials.Hex("#DCE8FF"), 2.6f, false);

            GameObject Part(Transform p, string name, Mesh mesh, Material mat, Vector3? pos = null, Vector3? euler = null, float size = 1f)
            {
                var go = K.Obj(p, name, mesh, pos ?? Vector3.zero, mat, euler, false);
                go.transform.localScale = Vector3.one * size;
                return go;
            }

            Part(figure, "Legs", ButcherModel.LegsMesh(), trousers);
            Part(figure, "Boots", ButcherModel.BootsMesh(), leather);

            // Oberkörper neigt sich um die Hüfte
            const float hip = 0.85f;
            body = B.Group(figure, "Body", new Vector3(0f, hip, 0f));
            var off = new Vector3(0f, -hip, 0f);
            Part(body, "Coat", ButcherModel.CoatMesh(), coat, off);
            Part(body, "Collar", ButcherModel.CollarMesh(), coat, off);
            Part(body, "Apron", ButcherModel.ApronMesh(), apron, off);
            Part(body, "Stain", ButcherModel.StainMesh(), stain, off);
            Part(body, "Belt", ButcherModel.BeltMesh(), leather, off);
            // Koppelschloss mit Stern
            var buckle = ButcherModel.OnApron(0f, 1f, 0.026f) + off;
            K.Box(body, "Buckle", buckle, new Vector3(0.13f, 0.1f, 0.016f), L.SteelDark, null, false);
            Part(body, "BuckleStar", DirectorModel.StarMesh(), star, buckle + new Vector3(0f, 0f, 0.014f), null, 0.04f);

            // Fahles Gesicht, im Schatten der Mütze nur zwei kalte Lichtpunkte
            head = B.Group(body, "Head", new Vector3(0f, 1.72f - hip, 0.03f));
            Part(head, "Face", ButcherModel.FaceMesh(), skin);
            Part(head, "Shade", ButcherModel.ShadeMesh(), hollow);
            Part(head, "Mouth", ButcherModel.MouthMesh(), hollow);
            foreach (float s in new[] { -1f, 1f }) B.Sphere(head, "Glint", new Vector3(0.044f * s, 0.204f, 0.114f), 0.0045f, eyes, false);
            // Schirmmütze tief in die Stirn gezogen
            var capG = B.Group(head, "Cap", new Vector3(0f, 0.3f, -0.012f));
            capG.localEulerAngles = new Vector3(10f, 0f, 0f);
            capG.localScale = new Vector3(0.54f, 0.72f, 0.6f);
            K.Cyl(capG, "Band", new Vector3(0f, 0.015f, 0f), 0.262f, 0.09f, red, null, false, 40);
            Part(capG, "Crown", DirectorModel.CapCrownMesh(), cap, null, new Vector3(-5f, 0f, 0f));
            Part(capG, "Piping", DirectorModel.CapPipingMesh(), red, null, new Vector3(-5f, 0f, 0f));
            Part(capG, "Visor", DirectorModel.VisorMesh(), visor, new Vector3(0f, -0.02f, 0f));
            Part(capG, "Star", DirectorModel.StarMesh(), star, new Vector3(0f, 0.07f, 0.275f), new Vector3(-14f, 0f, 0f), 0.075f);

            axe = B.Group(body, "Axe", Vector3.zero);
            K.Cyl(axe, "Haft", new Vector3(0f, 0f, 0.93f), 0.029f, 1.4f, L.Wood, new Vector3(90f, 0f, 0f), false, 12);
            Part(axe, "Blade", ButcherModel.BladeMesh(), iron);
            Part(axe, "Edge", ButcherModel.EdgeMesh(), L.Chrome);

            var bodyT = body;
            ButcherRoom.Arm MakeArm(string side, float x)
            {
                var upper = B.Group(bodyT, "UpperArm" + side, Vector3.zero);
                Part(upper, "Sleeve", ButcherModel.UpperArmMesh(), coat);
                var lower = B.Group(bodyT, "Forearm" + side, Vector3.zero);
                Part(lower, "Sleeve", ButcherModel.ForearmMesh(), coat);
                Part(lower, "Cuff", ButcherModel.CuffMesh(), leather);
                var fist = B.Group(bodyT, "Fist" + side, Vector3.zero);
                Part(fist, "Glove", ButcherModel.FistMesh(), leather);
                return new ButcherRoom.Arm { upper = upper, lower = lower, fist = fist, shoulder = new Vector3(x, 1.54f - hip, 0f), length = ButcherModel.ArmLength };
            }
            right = MakeArm("R", 0.42f);
            left = MakeArm("L", -0.42f);

            foreach (var t in figure.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
        }
    }
}
