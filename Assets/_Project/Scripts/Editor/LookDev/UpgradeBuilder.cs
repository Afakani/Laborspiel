using TMPro;
using UnityEditor;
using UnityEngine;
using L = PlanErfuellt.EditorTools.LookDevMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Stellt die fünf festen Maschinenplätze hinter dem Förderband (D249) und die Ehrentafel unter dem Fenster (D251)
    /// in die Szene. Beides steht außerhalb der Laufwege.
    /// </summary>
    public static class UpgradeBuilder
    {
        const string RootName = "Upgrades";

        /// <summary>Nur Maschinenplätze und Ehrentafel in der offenen Szene neu setzen.</summary>
        [MenuItem("Plan erfüllt/Labor: Maschinenplätze und Ehrentafel setzen")]
        public static void Patch()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Json/Texte_de.json");
            BlockoutKit.Begin(new TextDatabase(json.text, cfg.anger.tiers));
            LabMaterials.Init();
            LookDevKit.Begin();
            LookDevMaterials.Init();
            Build(GameObject.Find("--- Stations").transform, cfg);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        public static void Build(Transform parent, GameConfig cfg)
        {
            var old = parent.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = BlockoutKit.Group(parent, RootName, Vector3.zero);

            var machines = BlockoutKit.Group(root, "Machines", Vector3.zero);
            root.gameObject.AddComponent<BuildSystem>().Setup(LookDevBuildMachines.BuildAll(), LookDevBuildMachines.Pipe(), machines);
            foreach (var t in cfg.buildMachineTypes) Spot(root, t);
            Fame(root, cfg);
        }

        /// <summary>Leerer Platz: gelber Umriss am Boden, dahinter ein Baustellenschild.</summary>
        static void Spot(Transform root, BuildMachineType t)
        {
            var g = BlockoutKit.Group(root, "Spot_" + t.id, LayoutConfig.ToUnity(t.x, 0f, t.z));
            var v = BlockoutKit.Group(g, "Visual", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                bool flat = i < 2;
                float side = i % 2 == 0 ? -0.8f : 0.8f;
                LookDevKit.Box(v, "Line", flat ? new Vector3(0f, 0.012f, side) : new Vector3(side, 0.012f, 0f), flat ? new Vector3(1.66f, 0.012f, 0.06f) : new Vector3(0.06f, 0.012f, 1.6f), L.RailYellow, null, false);
            }
            foreach (var x in new[] { -0.5f, 0.5f })
                LookDevKit.Box(v, "Post", new Vector3(x, 0.75f, 0.35f), new Vector3(0.06f, 1.5f, 0.06f), L.Wood, null, false);
            LookDevKit.Box(v, "Board", new Vector3(0f, 1.5f, 0.3f), new Vector3(1.5f, 0.9f, 0.05f), L.CreamPlate, new Vector3(0f, 0f, 2.5f), false);
            var label = Text(v, "Label", new Vector3(0f, 1.5f, 0.26f), new Vector2(1.4f, 0.82f), 1.5f, LabMaterials.Hex("#3A1410"));
            label.transform.localEulerAngles = new Vector3(0f, 0f, 2.5f);
            Clean(v);
            g.gameObject.AddComponent<UpgradeSpot>().Setup(t.id, v.gameObject, label);
        }

        /// <summary>Ehrentafel: Holzpodest mit rotem Tuch, drei Glasglocken mit Messingfuß und Namensschildern.</summary>
        static void Fame(Transform root, GameConfig cfg)
        {
            var f = cfg.fame;
            var g = BlockoutKit.Group(root, "FameShelf", LayoutConfig.ToUnity(f.x, 0f, f.z), f.facing);
            const float step = 0.92f, top = 0.98f;
            float w = f.slots * step + 0.2f;
            LookDevKit.Box(g, "Base", new Vector3(0f, 0.46f, 0f), new Vector3(w, 0.92f, 0.72f), L.Wood, null, false);
            LookDevKit.Box(g, "Top", new Vector3(0f, 0.95f, 0f), new Vector3(w + 0.1f, 0.06f, 0.82f), L.Wood, null, false);
            LookDevKit.Box(g, "Cloth", new Vector3(0f, 0.52f, -0.366f), new Vector3(w - 0.1f, 0.5f, 0.012f), L.BannerRed, null, false);
            var title = Text(g, "Title", new Vector3(0f, 0.56f, -0.38f), new Vector2(w - 0.3f, 0.26f), 3f, LabMaterials.Hex("#F2D27A"));
            title.text = BlockoutKit.Texts.Get("ui.fame.title");
            title.gameObject.AddComponent<StationSign>().Setup("ui.fame.title", title, false);
            var sub = Text(g, "Sub", new Vector3(0f, 0.37f, -0.38f), new Vector2(w - 0.3f, 0.13f), 1.2f, LabMaterials.Hex("#F5ECD0"));
            sub.text = BlockoutKit.Texts.Get("ui.fame.sub");
            sub.gameObject.AddComponent<StationSign>().Setup("ui.fame.sub", sub, false);

            var dome = LookDevKit.Lathe("FameDome", new[] { new Vector2(0.37f, 0f), new Vector2(0.37f, 0.44f), new Vector2(0.34f, 0.57f), new Vector2(0.24f, 0.67f), new Vector2(0.1f, 0.715f), new Vector2(0f, 0.72f) }, 32);
            var glass = LookDevKit.Glass("LD_FameGlass", new Color(0.85f, 0.97f, 0.92f, 0.12f), 0.95f);
            var slots = new Transform[f.slots];
            var plates = new TMP_Text[f.slots];
            for (int i = 0; i < f.slots; i++)
            {
                // Platz 1 in der Mitte, dann links und rechts
                float x = (i + 1) / 2 * step * (i % 2 == 1 ? -1f : 1f);
                LookDevKit.Cyl(g, "Foot", new Vector3(x, top + 0.02f, 0f), 0.4f, 0.04f, L.Brass, null, false, 32);
                LookDevKit.Obj(g, "Dome", dome, new Vector3(x, top + 0.04f, 0f), glass, null, false, false);
                LookDevKit.Cyl(g, "Knob", new Vector3(x, top + 0.79f, 0f), 0.03f, 0.05f, L.Brass, null, false, 12);
                LookDevKit.Box(g, "Plate", new Vector3(x, 0.815f, -0.375f), new Vector3(0.84f, 0.17f, 0.012f), L.CreamPlate, null, false);
                plates[i] = Text(g, "Name", new Vector3(x, 0.815f, -0.384f), new Vector2(0.8f, 0.15f), 0.8f, LabMaterials.Hex("#2A1A12"));
                slots[i] = BlockoutKit.Group(g, "Slot_" + i, new Vector3(x, top + 0.045f, 0f));
            }
            Clean(g);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.9f, 0f);
            box.size = new Vector3(w + 0.1f, 1.8f, 0.82f);
            // kleine Lampe, damit die Helden auch im Dunkeln glänzen
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(g, false);
            lamp.transform.localPosition = new Vector3(0f, 2.3f, -0.9f);
            lamp.type = LightType.Point;
            lamp.range = 3f;
            lamp.intensity = 2.2f;
            lamp.color = new Color(1f, 0.86f, 0.62f);
            lamp.shadows = LightShadows.None;
            g.gameObject.AddComponent<FameShelf>().Setup(AssetDatabase.LoadAssetAtPath<GameObject>(AnimalBuilder.CowPath), AssetDatabase.LoadAssetAtPath<GameObject>(AnimalBuilder.HenPath), slots, plates);
        }

        /// <summary>Nur Optik: keine Einzel-Kollider, nichts statisch (Teile verschwinden zur Laufzeit).</summary>
        static void Clean(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var x in t.GetComponentsInChildren<Transform>(true)) x.gameObject.isStatic = false;
        }

        static TextMeshPro Text(Transform parent, string name, Vector3 pos, Vector2 size, float maxSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.font = BlockoutKit.SignFont;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.1f;
            t.fontSizeMax = maxSize;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = size;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
    }
}
