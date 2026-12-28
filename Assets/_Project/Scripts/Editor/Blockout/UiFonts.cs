using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Die zwei Schriften des Spiels (D219): Archivo für Oberfläche und Schilder (fett nur in Überschriften und auf
    /// Schildern), JetBrains Mono für Zahlen und Laborbildschirme. Archivo läuft breiter als die frühere Schmalschrift,
    /// deshalb passt sich die Größe an das Textfeld an.
    /// </summary>
    public static class UiFonts
    {
        const string Dir = BlockoutKit.FontDir;
        const string OldFont = "Oswald-Bold SDF";
        /// <summary>Kleinster Anteil der Wunschgröße beim Einpassen.</summary>
        const float MinShare2D = 0.62f, MinShare3D = 0.4f;
        /// <summary>Schilder: Größe gegenüber der früheren Schmalschrift, damit die Tafeln nicht breiter werden.</summary>
        public const float SignScale = 0.72f;

        /// <summary>Seitlicher Rand umgestellter Schilder (Anteil der Breite), damit nichts an die Tafelkante stößt.</summary>
        const float SignMargin = 0.08f;

        static readonly string[] Headings = { "Title", "Head", "GoalHead", "Slogan", "Caption", "Tag", "SectionTemplate", "Header" };

        public static TMP_FontAsset Body => FontAssetCreator.Ensure($"{Dir}/Archivo/Archivo-Regular.ttf", $"{Dir}/Archivo/Archivo-Regular SDF.asset");
        public static TMP_FontAsset Bold => FontAssetCreator.Ensure($"{Dir}/Archivo/Archivo-Bold.ttf", $"{Dir}/Archivo/Archivo-Bold SDF.asset");
        public static TMP_FontAsset Mono => FontAssetCreator.Ensure($"{Dir}/JetBrainsMono/JetBrainsMono-Regular.ttf", $"{Dir}/JetBrainsMono/JetBrainsMono-Regular SDF.asset");

        /// <summary>Überschriften fett, alles andere normal (nach dem Namen des Textfelds).</summary>
        public static TMP_FontAsset For(string name) => System.Array.IndexOf(Headings, name) >= 0 ? Bold : Body;

        /// <summary>Text der Oberfläche: Wunschgröße, bei Platzmangel kleiner.</summary>
        public static void Fit(TMP_Text t, float size)
        {
            t.fontSize = size;
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Max(Mathf.Min(12f, size), size * MinShare2D);
        }

        /// <summary>3D-Text: in das vorhandene Textfeld einpassen.</summary>
        public static void Fit3D(TMP_Text t, float size)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = size * MinShare3D;
        }

        [MenuItem("Plan erfüllt/Schriften umstellen (HUD, Schilder, Szenen)")]
        public static void Migrate()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var hud = HudBuilder.Build(cfg.animal.meterSegments);
            PrefabUtility.SaveAsPrefabAsset(hud, HudBuilder.PrefabPath);
            Object.DestroyImmediate(hud);

            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int c = Swap(root);
                if (c > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                n += c;
            }
            foreach (string path in new[] { "Assets/_Project/Scenes/NewsStudio.unity", "Assets/_Project/Scenes/Lab.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int c = 0;
                foreach (var go in scene.GetRootGameObjects()) c += Swap(go);
                if (c > 0) EditorSceneManager.SaveScene(scene);
                n += c;
            }
            Debug.Log($"UiFonts: {n} Texte umgestellt.");
        }

        static void Inset(TMP_Text t)
        {
            float m = t.rectTransform.sizeDelta.x * SignMargin;
            t.margin = new Vector4(m, 0f, m, 0f);
        }

        static int Swap(GameObject root)
        {
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.font == null) continue;
                if (t is TextMeshPro && t.enableAutoSizing && t.margin == Vector4.zero && t.font.name != OldFont && t.GetComponentInParent<StationSign>(true) != null)
                {
                    Inset(t);
                    EditorUtility.SetDirty(t);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    n++;
                    continue;
                }
                if (t.font.name != OldFont) continue;
                bool ui = t is TextMeshProUGUI;
                float size = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
                // Klemmbrett-Liste ist Fließtext, alles andere im Raum sind Schilder
                t.font = ui || t.name == "Body" ? For(t.name) : Bold;
                if (!t.enableAutoSizing)
                {
                    if (ui) Fit(t, size);
                    else Fit3D(t, size);
                }
                if (!ui && t.GetComponentInParent<StationSign>(true) != null)
                {
                    Inset(t);
                }
                EditorUtility.SetDirty(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                n++;
            }
            return n;
        }
    }
}
