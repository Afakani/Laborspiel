using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Fasst feste Deko (Halle, Nebenzimmer, Decke …) beim Bauen und beim Play-Start zu wenigen Meshes zusammen (D195).
    /// Gleiches Material und gleiche 8-m-Zelle ergeben ein Mesh. Schatten zählen nur die Form, darum werfen
    /// die Sammel-Meshes selbst keinen Schatten; das übernimmt ein reines Schatten-Mesh pro Zelle über alle Materialien.
    /// So zeichnet die CPU die Deko mit wenigen hundert statt tausenden Befehlen (jeder Schattenwerfer zählt pro Kaskade). Aussehen unverändert: gleiche Materialien,
    /// Forward+ ohne Lichtgrenze pro Objekt, Lightmap-Koordinaten werden umgerechnet. Die Szene-Datei bleibt unberührt.
    /// Nur statische Objekte (die bewegt das Static Batching im Build ohnehin nie). Ausgenommen bleibt, was ein Skript
    /// umschalten oder umfärben kann: Objekte mit eigenem Skript, alles, worauf ein Skript verweist (samt Kindern),
    /// Animator/Animation (samt Kindern) und Materialien außer undurchsichtigem URP/Lit.
    /// </summary>
    public class StaticMeshMerger : IProcessSceneWithReport
    {
        /// <summary>Kantenlänge der Zellen in m (technischer Wert: kleiner = feineres Culling, größer = weniger Draws).</summary>
        const float CellSize = 8f;
        const string LitShader = "Universal Render Pipeline/Lit";
        const string RootName = "--- Merged";
        const string PrefKey = "PlanErfuellt.MergeStaticDeco";
        const string MenuPath = "Plan erfüllt/Deko zusammenfassen im Play Mode";

        public int callbackOrder => 0;

        /// <summary>Nur für Vergleiche im Editor abschaltbar; im Build wird immer zusammengefasst.</summary>
        static bool EnabledInPlayMode => EditorPrefs.GetBool(PrefKey, true);

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(PrefKey, !EnabledInPlayMode);

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EnabledInPlayMode);
            return true;
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null && !EnabledInPlayMode) return;
            var excluded = CollectExcluded(scene, out var ownScript);
            var groups = new Dictionary<string, List<(MeshRenderer r, int sub)>>();
            var shadowGroups = new Dictionary<string, List<(MeshRenderer r, int sub)>>();
            var sources = new List<MeshRenderer>();

            foreach (var root in scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!IsCandidate(r, excluded, ownScript)) continue;
                sources.Add(r);
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    // Undurchsichtige Schattenwerfer: Bild ohne Schatten, Schatten in das Schatten-Mesh der Zelle
                    bool splitShadow = r.shadowCastingMode == ShadowCastingMode.On && !IsAlphaClipped(mats[i]);
                    var visibleShadow = splitShadow ? ShadowCastingMode.Off : r.shadowCastingMode;
                    if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                        Add(groups, GroupKey(r, mats[i], visibleShadow) + "|" + visibleShadow, r, i);
                    if (splitShadow) Add(shadowGroups, CellKey(r), r, i);
                }
            }
            if (groups.Count == 0) return;

            var parent = new GameObject(RootName).transform;
            SceneManager.MoveGameObjectToScene(parent.gameObject, scene);
            int n = 0;
            foreach (var g in groups.Values) Build(g, parent, n++, null);
            foreach (var g in shadowGroups.Values) Build(g, parent, n++, ShadowCastingMode.ShadowsOnly);
            foreach (var r in sources) r.enabled = false; // Collider und Objekte bleiben, nur das Zeichnen übernimmt das Sammel-Mesh
            Debug.Log($"[StaticMeshMerger] {scene.name}: {sources.Count} Deko-Objekte zu {groups.Count} Meshes und {shadowGroups.Count} Schatten-Meshes zusammengefasst");
        }

        static void Add(Dictionary<string, List<(MeshRenderer r, int sub)>> dict, string key, MeshRenderer r, int sub)
        {
            if (!dict.TryGetValue(key, out var list)) dict[key] = list = new List<(MeshRenderer, int)>();
            list.Add((r, sub));
        }

        static bool IsAlphaClipped(Material m) =>
            m.IsKeywordEnabled("_ALPHATEST_ON") || (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f);

        /// <summary>Verweise aus Skripten und Animationen (gelten samt Kindern) sowie Objekte mit eigenem Skript (nur sie selbst).</summary>
        static HashSet<Transform> CollectExcluded(Scene scene, out HashSet<Transform> ownScript)
        {
            var ex = new HashSet<Transform>();
            ownScript = new HashSet<Transform>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!IsProjectScript(mb)) continue;
                    ownScript.Add(mb.transform);
                    var it = new SerializedObject(mb).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                        if (it.propertyPath == "m_GameObject") continue; // interner Verweis jedes Skripts auf sein eigenes Objekt
                        // Verweise auf Objekte, Transforms und Renderer können bewegt, versteckt oder umgefärbt werden;
                        // Verweise auf andere Skripte (z. B. die Kammer-Logik) sperren deren Kinder nicht.
                        var o = it.objectReferenceValue;
                        if (o is GameObject go && go.scene == scene) ex.Add(go.transform);
                        else if ((o is Transform || o is Renderer || o is MeshFilter || o is Animator) && ((Component)o).gameObject.scene == scene)
                            ex.Add(((Component)o).transform);
                    }
                }
                foreach (var a in root.GetComponentsInChildren<Animator>(true)) ex.Add(a.transform);
                foreach (var a in root.GetComponentsInChildren<Animation>(true)) ex.Add(a.transform);
            }
            return ex;
        }

        static bool IsProjectScript(MonoBehaviour mb)
        {
            if (mb == null) return false;
            string ns = mb.GetType().Namespace ?? "";
            return !(ns.StartsWith("UnityEngine") || ns.StartsWith("TMPro") || ns.StartsWith("Unity."));
        }

        static bool IsCandidate(MeshRenderer r, HashSet<Transform> excluded, HashSet<Transform> ownScript)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) return false;
            if (!GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.BatchingStatic)) return false;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
            if (mf.sharedMesh.subMeshCount < r.sharedMaterials.Length) return false;
            foreach (var m in r.sharedMaterials)
                if (m == null || m.shader.name != LitShader || m.renderQueue >= (int)RenderQueue.GeometryLast) return false;
            if (ownScript.Contains(r.transform)) return false;
            for (var t = r.transform; t != null; t = t.parent)
                if (excluded.Contains(t)) return false;
            return true;
        }

        /// <summary>Zelle, Ebene und Spiegelung: alles, was ein reines Schatten-Mesh gemeinsam haben muss.</summary>
        static string CellKey(MeshRenderer r)
        {
            var c = r.bounds.center;
            var cell = new Vector3Int(Mathf.FloorToInt(c.x / CellSize), Mathf.FloorToInt(c.y / CellSize), Mathf.FloorToInt(c.z / CellSize));
            bool mirrored = r.transform.localToWorldMatrix.determinant < 0f;
            return $"{cell}|{r.gameObject.layer}|{r.renderingLayerMask}|{mirrored}";
        }

        static string GroupKey(MeshRenderer r, Material m, ShadowCastingMode shadow) =>
            $"{CellKey(r)}|{m.GetEntityId()}|{shadow}|{r.receiveShadows}|{r.lightmapIndex}";

        /// <summary>Baut ein Sammel-Mesh; shadowOnly gesetzt = reines Schatten-Mesh (Material egal, nur die Form zählt).</summary>
        static void Build(List<(MeshRenderer r, int sub)> parts, Transform parent, int index, ShadowCastingMode? shadowOnly)
        {
            var first = parts[0].r;
            var combine = new CombineInstance[parts.Count];
            long verts = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var (r, sub) = parts[i];
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                verts += mesh.vertexCount;
                combine[i] = new CombineInstance
                {
                    mesh = mesh,
                    subMeshIndex = sub,
                    transform = r.transform.localToWorldMatrix,
                    lightmapScaleOffset = r.lightmapScaleOffset,
                };
            }

            bool lightmapped = shadowOnly == null && first.lightmapIndex >= 0 && first.lightmapIndex < 65534;
            var merged = new Mesh { name = "Merged_" + index };
            if (verts > 65535) merged.indexFormat = IndexFormat.UInt32;
            merged.CombineMeshes(combine, true, true, lightmapped);
            if (first.transform.localToWorldMatrix.determinant < 0f) FlipWinding(merged);
            merged.RecalculateBounds();

            string label = shadowOnly != null ? "Shadow" : first.sharedMaterials[parts[0].sub].name;
            var go = new GameObject($"Merged_{index}_{label}") { layer = first.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = merged;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = first.sharedMaterials[parts[0].sub];
            // Sichtbare Teile werfen nur dann selbst Schatten, wenn sie nicht ins Schatten-Mesh gewandert sind
            mr.shadowCastingMode = shadowOnly ?? (first.shadowCastingMode == ShadowCastingMode.On && !IsAlphaClipped(mr.sharedMaterial)
                ? ShadowCastingMode.Off : first.shadowCastingMode);
            mr.receiveShadows = first.receiveShadows;
            mr.renderingLayerMask = first.renderingLayerMask;
            mr.lightProbeUsage = first.lightProbeUsage;
            mr.reflectionProbeUsage = first.reflectionProbeUsage;
            mr.staticShadowCaster = first.staticShadowCaster;
            mr.motionVectorGenerationMode = first.motionVectorGenerationMode;
            if (lightmapped)
            {
                mr.lightmapIndex = first.lightmapIndex;
                mr.lightmapScaleOffset = new Vector4(1f, 1f, 0f, 0f);
            }
        }

        /// <summary>Gespiegelte Objekte (negative Skalierung): Dreiecke umdrehen, sonst zeigen die Flächen nach innen.</summary>
        static void FlipWinding(Mesh mesh)
        {
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
            mesh.triangles = tris;
        }
    }
}
