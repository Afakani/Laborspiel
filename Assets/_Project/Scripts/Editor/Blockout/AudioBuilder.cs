using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Phase 12: Ton und Einstellungen in die Szene bringen. Importiert die selbst erzeugten Klänge
    /// (Tools/gen_audio.py), legt den Knoten „Audio“ mit AudioService und GraphicsQuality an und erzeugt
    /// die URP-Einstellungen „Mittel“ und „Niedrig“ als Kopien der Projekt-Einstellung mit den Werten aus settings.
    /// </summary>
    public static class AudioBuilder
    {
        public const string ClipDir = "Assets/_Project/Audio/Generated";
        const string HighAsset = "Assets/Settings/PC_RPAsset.asset";
        const string LowAsset = "Assets/Settings/PC_RPAsset_Low.asset";
        const string MediumAsset = "Assets/Settings/PC_RPAsset_Medium.asset";
        const string HighRenderer = "Assets/Settings/PC_Renderer.asset";
        const string MediumRenderer = "Assets/Settings/PC_Renderer_Medium.asset";

        public static void Build(Transform systems, GameConfig cfg)
        {
            var old = systems.Find("Audio");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Audio", typeof(AudioService), typeof(GraphicsQuality));
            go.transform.SetParent(systems, false);
            go.GetComponent<AudioService>().Setup(LoadClips());
            go.GetComponent<GraphicsQuality>().Setup(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(HighAsset), BuildMediumAsset(cfg.settings), BuildLowAsset(cfg.settings));
        }

        /// <summary>Alle Klänge laden; Schleifen und kurze Klänge werden ungestreamt im Speicher gehalten.</summary>
        public static AudioClip[] LoadClips()
        {
            var list = new List<AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ClipDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = imp.defaultSampleSettings;
                // Ganze Musikstücke bleiben gepackt im Speicher (D262)
                bool song = path.EndsWith(".ogg"), mono = !path.Contains("menu_music");
                var load = song ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (s.loadType != load || imp.forceToMono != mono)
                {
                    s.loadType = load;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = song ? 0.9f : 0.7f;
                    imp.defaultSampleSettings = s;
                    imp.forceToMono = mono;
                    imp.SaveAndReimport();
                }
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            return list.ToArray();
        }

        /// <summary>
        /// Mittel (D168): volle Auflösung und weiche Schatten wie Hoch, aber gröbere Schattenkarte mit weniger Kaskaden und ein
        /// eigener Renderer, in dem die Umgebungsverdeckung (SSAO, auf schwacher Grafik der größte Posten) nach settings.mediumSsao
        /// an oder aus ist (D191/D194: aus).
        /// </summary>
        static RenderPipelineAsset BuildMediumAsset(SettingsConfig s)
        {
            if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MediumAsset) == null) AssetDatabase.CopyAsset(HighAsset, MediumAsset);
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(MediumRenderer) == null) AssetDatabase.CopyAsset(HighRenderer, MediumRenderer);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(MediumRenderer))
            {
                if (!(sub is UnityEngine.Rendering.Universal.ScriptableRendererFeature f) || !f.name.Contains("Ambient")) continue;
                // SSAO auf Mittel nach Balancing (größter GPU-Fresser auf Laptop-GPUs wie MX330, D191/D194)
                f.SetActive(s.mediumSsao);
                EditorUtility.SetDirty(f);
            }
            var medium = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MediumAsset);
            var so = new SerializedObject(medium);
            so.FindProperty("m_RenderScale").floatValue = 1f;
            so.FindProperty("m_ShadowDistance").floatValue = s.mediumShadowDistance;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = s.mediumShadowResolution;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = s.mediumShadowResolution;
            var addShadM = so.FindProperty("m_AdditionalLightShadowsSupported");
            if (addShadM != null) addShadM.boolValue = false;
            so.FindProperty("m_ShadowCascadeCount").intValue = s.mediumShadowCascades;
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MediumRenderer);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return medium;
        }

        /// <summary>Kopie der URP-Einstellung mit geringerer Auflösung und gröberen Schatten.</summary>
        static RenderPipelineAsset BuildLowAsset(SettingsConfig s)
        {
            if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(LowAsset) == null) AssetDatabase.CopyAsset(HighAsset, LowAsset);
            var low = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(LowAsset);
            var so = new SerializedObject(low);
            so.FindProperty("m_RenderScale").floatValue = s.lowRenderScale;
            so.FindProperty("m_ShadowDistance").floatValue = s.lowShadowDistance;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = s.lowShadowResolution;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = s.lowShadowResolution;
            so.FindProperty("m_ShadowCascadeCount").intValue = s.lowShadowCascades;
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            var addShadL = so.FindProperty("m_AdditionalLightShadowsSupported");
            if (addShadL != null) addShadL.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return low;
        }
    }
}
