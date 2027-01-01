using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Sammelbilder fürs Mutationsalbum (D248) und Bilder der Maschinen (D249): rendert die echten Spielmodelle
    /// freigestellt als Sprites. Der schwarze Umriss fehlender Mutationen ist dasselbe Bild, dunkel eingefärbt.
    /// </summary>
    public static class AlbumShots
    {
        public const string Dir = "Assets/_Project/Art/UI/Album";
        const int W = 384, H = 288;
        static readonly Vector3 Spot = new Vector3(0f, -80f, 0f);
        /// <summary>Zeitpunkt der Nummern, an dem die Haltung am besten zu erkennen ist (s nach Beginn).</summary>
        static readonly Dictionary<string, float> ActTime = new Dictionary<string, float>
            { { "kasatschok", 2.2f }, { "breakdance", 2.1f }, { "bounce", 2.0f }, { "propeller", 2.6f }, { "fart", 2.8f } };

        [MenuItem("Plan erfüllt/Album: Sammelbilder neu aufnehmen")]
        public static void Capture()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            BlockoutKit.EnsureFolder(Dir);
            foreach (var (item, creepy) in Items(cfg)) Animal(item, creepy, cfg);
            foreach (var t in cfg.buildMachineTypes)
                Shoot(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Machines/Machine_{t.id}.prefab"), "Machine_" + t.id, g => g.transform.localEulerAngles = new Vector3(0f, 180f, 0f), false);
            AssetDatabase.Refresh();
            foreach (var file in Directory.GetFiles(Dir, "*.png")) ImportSprite(file.Replace('\\', '/'));
        }

        /// <summary>Alle Mutationen beider Listen, jede einmal (lustige Fassung zuerst).</summary>
        public static List<(MutationConfig item, bool creepy)> Items(GameConfig cfg)
        {
            var list = new List<(MutationConfig, bool)>();
            foreach (var c in cfg.mutations.items) list.Add((c, false));
            foreach (var c in cfg.mutations.creepyItems)
                if (!Array.Exists(cfg.mutations.items, o => o.id == c.id)) list.Add((c, true));
            return list;
        }

        public static Sprite Load(string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/{id}.png");

        static void ImportSprite(string path)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType == TextureImporterType.Sprite && !imp.mipmapEnabled) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        static void Animal(MutationConfig c, bool creepy, GameConfig cfg)
        {
            var kind = c.id == "wrongVoice" ? AnimalKind.Hen : AlbumLogic.PictureKind(c);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(kind == AnimalKind.Cow ? AnimalBuilder.CowPath : AnimalBuilder.HenPath);
            Shoot(prefab, c.id, g =>
            {
                var vis = g.GetComponent<AnimalVisuals>();
                Wake(g.GetComponentInChildren<AnimalMutations>(true));
                Wake(vis);
                vis.ResetLook();
                var s = new AnimalStats { kind = kind, creepy = creepy };
                s.mutations.Add(c.id);
                if (!creepy && c.id != "googly" && c.id != "bellyEyes") s.mutations.Insert(0, "googly");
                bool act = ActTime.TryGetValue(c.id, out float at);
                float end = act ? cfg.mutations.actFirstSec + at : 3f;
                vis.AllowAct = act;
                for (float t = 0f; t < end; t += 0.05f) vis.Apply(s, AnimalState.Ok, false, 1f, 0.05f, 0.4f + t, cfg);
                g.transform.localPosition = vis.ActOffset;
            }, true);
        }

        /// <summary>Im Editor läuft Awake nicht von selbst.</summary>
        static void Wake(Component c)
        {
            if (c != null) c.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, null);
        }

        static void Shoot(GameObject prefab, string name, Action<GameObject> prepare, bool animal)
        {
            var root = new GameObject("AlbumRig");
            root.transform.position = Spot;
            var inst = Object.Instantiate(prefab, root.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.SetActive(true);
            prepare(inst);
            Lamp(root.transform, new Vector3(2.5f, 4.5f, -4.5f), 70f, new Color(1f, 0.94f, 0.84f));
            Lamp(root.transform, new Vector3(-4f, 2.5f, -3f), 22f, new Color(0.75f, 0.85f, 1f));
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            // Erst weit weg aufnehmen, daraus den Ausschnitt bestimmen (Haut-Bounds sind absichtlich zu groß)
            var center = Spot + Vector3.up * 1.1f;
            var dir = animal ? new Vector3(2.4f, 0.9f, -5.4f).normalized : new Vector3(1.6f, 1.2f, -5.4f).normalized;
            cam.transform.position = center + dir * 16f;
            cam.transform.LookAt(center);
            var wide = Render(cam);
            Crop(wide, out var mid, out float size);
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var look = cam.transform.forward + cam.transform.up * ((mid.y - 0.5f) * 2f * half) + cam.transform.right * ((mid.x - 0.5f) * 2f * half * W / H);
            cam.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
            cam.fieldOfView = 2f * Mathf.Atan(half * size * 1.1f) * Mathf.Rad2Deg;
            var tex = Render(cam);
            File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(wide);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(root);
        }

        static void Lamp(Transform parent, Vector3 pos, float intensity, Color color)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.range = 20f;
            l.intensity = intensity;
            l.color = color;
        }

        /// <summary>Mitte (0..1) und nötige Größe (Anteil am Bild) des sichtbaren Inhalts.</summary>
        static void Crop(Texture2D t, out Vector2 mid, out float size)
        {
            int x0 = W, x1 = 0, y0 = H, y1 = 0;
            var px = t.GetPixels32();
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (px[y * W + x].a > 40)
                {
                    x0 = Mathf.Min(x0, x);
                    x1 = Mathf.Max(x1, x);
                    y0 = Mathf.Min(y0, y);
                    y1 = Mathf.Max(y1, y);
                }
            mid = new Vector2((x0 + x1 + 1) * 0.5f / W, (y0 + y1 + 1) * 0.5f / H);
            size = Mathf.Max((x1 - x0 + 1f) / W, (y1 - y0 + 1f) / H);
        }

        /// <summary>Freigestellt: einmal vor Schwarz, einmal vor Weiß; der Unterschied ergibt die Deckkraft.</summary>
        static Texture2D Render(Camera cam)
        {
            var black = Pass(cam, Color.black);
            var white = Pass(cam, Color.white);
            var b = black.GetPixels32();
            var w = white.GetPixels32();
            for (int i = 0; i < b.Length; i++)
            {
                int a = 255 - Mathf.Clamp(w[i].g - b[i].g, 0, 255);
                float k = a > 0 ? 255f / a : 0f;
                b[i] = new Color32((byte)Mathf.Min(255f, b[i].r * k), (byte)Mathf.Min(255f, b[i].g * k), (byte)Mathf.Min(255f, b[i].b * k), (byte)a);
            }
            black.SetPixels32(b);
            black.Apply();
            Object.DestroyImmediate(white);
            return black;
        }

        static Texture2D Pass(Camera cam, Color bg)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.backgroundColor = bg;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }
    }
}
