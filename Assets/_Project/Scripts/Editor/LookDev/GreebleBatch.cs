using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Sammelt die vielen Kleinteile eines Greebles und macht daraus je Material ein einziges Mesh. Alle Meshes liegen
    /// zusammen in einer Asset-Datei, die bei jedem Bau neu entsteht.
    /// </summary>
    public class GreebleBatch
    {
        const string AssetPath = "Assets/_Project/Art/Models/LookDev/HallGreebles.asset";
        static Mesh container;

        readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();

        public static void BeginAsset()
        {
            AssetDatabase.DeleteAsset(AssetPath);
            container = null;
        }

        void Add(LookDevKit.MeshBuilder b, Material mat, Vector3 pos, Vector3 euler)
        {
            if (!parts.TryGetValue(mat, out var list)) parts[mat] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = b.Build("Part"), transform = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one) });
        }

        /// <summary>Quader ohne Rückseite (die liegt an der Wand); full = mit Rückseite.</summary>
        public void Box(Vector3 c, Vector3 size, Material mat, Vector3 euler = default, bool full = false)
        {
            var b = new LookDevKit.MeshBuilder();
            var h = size * 0.5f;
            b.Quad(new Vector3(h.x, -h.y, -h.z), new Vector3(0, 0, size.z), new Vector3(0, size.y, 0), Vector3.right);
            b.Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(0, 0, -size.z), new Vector3(0, size.y, 0), Vector3.left);
            b.Quad(new Vector3(-h.x, h.y, -h.z), new Vector3(size.x, 0, 0), new Vector3(0, 0, size.z), Vector3.up);
            b.Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(size.x, 0, 0), new Vector3(0, 0, -size.z), Vector3.down);
            b.Quad(new Vector3(-h.x, -h.y, -h.z), new Vector3(size.x, 0, 0), new Vector3(0, size.y, 0), Vector3.back);
            if (full) b.Quad(new Vector3(h.x, -h.y, h.z), new Vector3(-size.x, 0, 0), new Vector3(0, size.y, 0), Vector3.forward);
            Add(b, mat, c, euler);
        }

        /// <summary>Zylinder, Achse = Y vor der Drehung.</summary>
        public void Cyl(Vector3 c, float r, float h, Material mat, Vector3 euler = default, int seg = 12)
        {
            var b = new LookDevKit.MeshBuilder();
            b.Wall(r, r, -h * 0.5f, h * 0.5f, seg, true);
            b.Disc(r, 0f, h * 0.5f, seg, true);
            b.Disc(r, 0f, -h * 0.5f, seg, false);
            Add(b, mat, c, euler);
        }

        /// <summary>Ring, Achse zeigt in den Raum (-Z).</summary>
        public void Ring(Vector3 c, float rIn, float rOut, float h, Material mat, int seg = 28)
        {
            var b = new LookDevKit.MeshBuilder();
            b.Wall(rOut, rOut, -h * 0.5f, h * 0.5f, seg, true);
            b.Wall(rIn, rIn, -h * 0.5f, h * 0.5f, seg, false);
            b.Disc(rOut, rIn, h * 0.5f, seg, true);
            Add(b, mat, c, new Vector3(-90f, 0f, 0f));
        }

        /// <summary>Schraube auf der Wandseite, Kopf zeigt in den Raum.</summary>
        public void Bolt(Vector3 c, Material mat, float r = 0.022f) => Cyl(c, r, 0.02f, mat, new Vector3(90f, 0f, 0f), 6);

        /// <summary>Rohr durch die Punkte, Ecken mit Radius bend gerundet.</summary>
        public void Pipe(Material mat, float r, float bend, params Vector3[] p)
        {
            var pts = new List<Vector3> { p[0] };
            for (int i = 1; i < p.Length - 1; i++)
            {
                var a = p[i] + (p[i - 1] - p[i]).normalized * bend;
                var c = p[i] + (p[i + 1] - p[i]).normalized * bend;
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f;
                    pts.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], t), Vector3.Lerp(p[i], c, t), t));
                }
            }
            pts.Add(p[p.Length - 1]);
            Curve(mat, r, pts);
        }

        public void Curve(Material mat, float r, List<Vector3> pts)
        {
            var b = new LookDevKit.MeshBuilder();
            b.Sweep(pts, r, 12);
            Add(b, mat, Vector3.zero, Vector3.zero);
        }

        /// <summary>Ein Objekt je Material anlegen (statisch, ohne Schatten) und die Meshes speichern.</summary>
        public Transform Flush(Transform parent, string name, bool isStatic = true)
        {
            var g = BlockoutKit.Group(parent, name, Vector3.zero);
            foreach (var kv in parts)
            {
                var mesh = new Mesh { name = name + "_" + kv.Key.name };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                foreach (var ci in kv.Value) Object.DestroyImmediate(ci.mesh);
                Unwrapping.GenerateSecondaryUVSet(mesh);
                if (container == null)
                {
                    AssetDatabase.CreateAsset(mesh, AssetPath);
                    container = mesh;
                }
                else AssetDatabase.AddObjectToAsset(mesh, container);
                var go = BlockoutKit.MeshObj(g, kv.Key.name, mesh, Vector3.zero, kv.Key, isStatic);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            parts.Clear();
            return g;
        }
    }
}
