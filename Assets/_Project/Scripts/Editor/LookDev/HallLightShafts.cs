using UnityEngine;
using UnityEngine.Rendering;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Sichtbare Lichtstrahlen in der Halle (D255): warme Kegel unter den Hängelampen, fahle Strahlen durchs Fenster.
    /// Gleiche Technik wie an der Kammer (LightShaft.shader), kein echtes Licht, daher sehr billig.
    /// </summary>
    public static class HallLightShafts
    {
        const string RootName = "HallLightShafts";

        public static void Build(Transform env, LayoutConfig layout)
        {
            var old = env.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = BlockoutKit.Group(env, RootName, Vector3.zero);
            var warm = LookDevKit.Shaft("LD_ShaftWarm", new Color(1f, 0.72f, 0.38f), 0.16f, 1.5f);
            var cold = LookDevKit.Shaft("LD_ShaftWindow", new Color(0.62f, 0.72f, 0.82f), 0.25f, 1.3f);
            foreach (var m in new[] { warm, cold })
            {
                m.SetFloat("_FresnelPower", 2f);
                m.SetFloat("_SoftDepth", 1.2f);
                m.SetFloat("_NoiseScale", 2.5f);
                m.SetFloat("_NoiseSpeed", 0.12f);
            }

            var lampMesh = Cone("ShaftLamp", 0.42f, 1.75f, 5.2f);
            foreach (Transform t in env.Find("CeilingStructure"))
            {
                if (t.name != "HangingLamp") continue;
                Shaft(root, "Lamp", lampMesh, warm, new Vector3(t.position.x, 7.2f, t.position.z), Quaternion.identity, Vector3.one);
                // Das Hauptlicht kommt von oben durch die Decke: ohne das läge genau unter jeder Lampe ein dunkler Kreis
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Fenster: je Feld ein schräger Strahl nach unten in die Halle
            var win = layout.window;
            var winMesh = Cone("ShaftWindow", 1f, 1.35f, 7.5f);
            var dir = Quaternion.FromToRotation(Vector3.down, new Vector3(-1f, -0.62f, 0f).normalized);
            for (int i = -1; i <= 1; i++)
                Shaft(root, "Window", winMesh, cold, new Vector3(win.x + 0.2f, win.y + 0.5f, -win.z + i * win.width / 3f), dir, new Vector3(1.3f, 1f, 1.2f));
        }

        static void Shaft(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = BlockoutKit.MeshObj(parent, name, mesh, pos, mat, false);
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Offener Kegelstumpf von y = 0 (rTop, v = 1) bis y = -h (rBottom, v = 0).</summary>
        static Mesh Cone(string name, float rTop, float rBottom, float h)
        {
            const int seg = 40, rows = 6;
            var v = new Vector3[(seg + 1) * (rows + 1)];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var t = new int[seg * rows * 6];
            for (int y = 0; y <= rows; y++)
            for (int s = 0; s <= seg; s++)
            {
                float k = y / (float)rows, a = s / (float)seg * Mathf.PI * 2f, r = Mathf.Lerp(rTop, rBottom, k);
                int i = y * (seg + 1) + s;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i] = d * r + Vector3.down * (h * k);
                n[i] = (d + Vector3.up * ((rBottom - rTop) / h)).normalized;
                uv[i] = new Vector2(s / (float)seg, 1f - k);
            }
            for (int y = 0, q = 0; y < rows; y++)
            for (int s = 0; s < seg; s++, q += 6)
            {
                int a = y * (seg + 1) + s, b = a + seg + 1;
                t[q] = a; t[q + 1] = a + 1; t[q + 2] = b;
                t[q + 3] = a + 1; t[q + 4] = b + 1; t[q + 5] = b;
            }
            var m = new Mesh { vertices = v, normals = n, uv = uv, triangles = t };
            m.RecalculateBounds();
            return LookDevKit.SaveMesh(name, m, true);
        }
    }
}
