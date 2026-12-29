using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PlanErfuellt.EditorTools.SdfMesher;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Zusatzteile für die zufälligen Veränderungen (D232): Augen am Bauch, Euter auf dem Rücken, Schnabel an der Kuh, Hörner
    /// am Huhn usw. Nutzt die vorhandenen Meshes beider Tiere; alle Teile sind aus, bis AnimalMutations sie zeigt.
    /// </summary>
    public static partial class AnimalBuilder
    {
        static void CowMutations(GameObject root, Transform spine, Transform neck, Transform head)
        {
            var looks = new List<AnimalMutations.Look>();
            var horn = M("CowHorn", "#E2D4B4", 0.5f);
            var horns = Named(head, "Horn");
            looks.Add(Look("unicorn", horns, Mut(head, HornMesh(), new Vector3(0.1f, 0.2f, 0f), new Vector3(0f, 0f, -38f), 2f, horn)));
            looks.Add(Look("noHorns", horns));
            looks.Add(Look("thirdEye", null, EyeOn(head, CowHead, Vector3.zero, Vector3.zero, new Vector3(0.75f, 0.66f, 0f), 1.5f)));
            looks.Add(Look("bellyEyes", null, new[]
            {
                new Vector3(0.45f, -0.35f, -1f), new Vector3(0f, -0.15f, -1f), new Vector3(-0.35f, -0.55f, -1f),
                new Vector3(0.45f, -0.35f, 1f), new Vector3(0f, -0.15f, 1f), new Vector3(-0.35f, -0.55f, 1f)
            }.Select((d, i) => EyeOn(spine, CowTrunk, CowSpine, CowSpine, d, i % 3 == 1 ? 2.3f : 1.6f)).ToArray()));
            var udderMat = M("CowUdder", "#F5A0B2", 0.4f);
            looks.Add(Look("backUdder", null, Mut(spine, Load("Cow_Udder"), new Vector3(-0.1f, 0.5f, 0f), new Vector3(180f, 0f, 0f), 1f, udderMat)));
            looks.Add(Look("neckUdder", null, Mut(neck, Load("Cow_UdderSmall"), new Vector3(0.18f, -0.32f, 0f), Vector3.zero, 1.2f, udderMat)));
            var wing = Load("Hen_Wing");
            var feather = Body("HenBody", "#F6F1E4");
            var wings = Look("wings", null, Mut(spine, wing, new Vector3(0.3f, 0.36f, 0.24f), new Vector3(28f, 0f, -52f), 1.7f, feather),
                Mut(spine, wing, new Vector3(0.3f, 0.36f, -0.24f), new Vector3(-28f, 0f, -52f), 1.7f, feather));
            wings.flap = true;
            looks.Add(wings);
            looks.Add(Look("beak", Named(head, "Muzzle", "Nostril"), Mut(head, BeakMesh(), new Vector3(0.52f, -0.17f, 0f), new Vector3(0f, 0f, -102f), 2.7f, M("HenBeak", "#EFA01A", 0.45f))));
            looks.Add(Look("comb", null, Mut(head, Load("Hen_Comb"), new Vector3(0f, -0.06f, 0f), Vector3.zero, 1.7f, M("HenComb", "#D21E28", 0.45f))));
            Attach(root, looks, spine, true);
        }

        static void HenMutations(GameObject root, Transform spine, Transform head)
        {
            var looks = new List<AnimalMutations.Look>();
            var horn = M("CowHorn", "#E2D4B4", 0.5f);
            looks.Add(Look("horns", null, new[] { 1f, -1f }.Select(z => Mut(head, HornMesh(), new Vector3(0f, 0.13f, 0.1f * z), new Vector3(42f * z, 0f, -8f), 1.15f, horn)).ToArray()));
            looks.Add(Look("cyclops", Named(head, "Eye", "Pupil"), EyeOn(head, HenHead, Vector3.zero, Vector3.zero, new Vector3(0.9f, 0.5f, 0f), 2.3f)));
            looks.Add(Look("bellyEyes", null, new[]
            {
                new Vector3(0.5f, -0.45f, -0.8f), new Vector3(0.95f, -0.25f, -0.25f), new Vector3(0.5f, -0.45f, 0.8f), new Vector3(0.95f, -0.25f, 0.25f)
            }.Select((d, i) => EyeOn(spine, HenCore, HenBodyPos, HenBodyPos, d, i % 2 == 0 ? 1.7f : 1.3f)).ToArray()));
            looks.Add(Look("udder", null, Mut(spine, Load("Cow_Udder"), new Vector3(0.05f, -0.42f, 0f), Vector3.zero, 0.8f, M("CowUdder", "#F5A0B2", 0.4f))));
            var leg = Load("Hen_Leg");
            var beakMat = M("HenBeak", "#EFA01A", 0.45f);
            var legs = Look("backLegs", null, new[] { 1f, -1f }.Select(z => Mut(spine, leg, new Vector3(-0.08f, 0.52f, 0.14f * z), new Vector3(180f + 18f * z, 0f, 0f), 1.3f, beakMat)).ToArray());
            legs.flap = true;
            looks.Add(legs);
            var beak = Named(head, "Beak");
            looks.Add(Look("noBeak", beak));
            var dir = new Vector3(0.8f, -0.05f, -0.6f).normalized;
            looks.Add(Look("bellyBeak", beak, Mut(spine, BeakMesh(), dir * (Reach(HenCore, HenBodyPos, dir) - 0.03f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, 1.9f, beakMat)));
            Attach(root, looks, spine, false);
        }

        static void Attach(GameObject root, List<AnimalMutations.Look> looks, Transform spine, bool spotted)
        {
            var m = root.AddComponent<AnimalMutations>();
            m.Setup(looks.ToArray(), spine, spotted);
            var so = new SerializedObject(root.GetComponent<AnimalVisuals>());
            so.FindProperty("mutations").objectReferenceValue = m;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var l in looks)
                foreach (var t in l.show)
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) BlockoutKit.SetStatic(c.gameObject, false);
        }

        static AnimalMutations.Look Look(string id, Renderer[] hide, params Transform[] show) =>
            new AnimalMutations.Look { id = id, hide = hide ?? new Renderer[0], show = show };

        static Renderer[] Named(Transform parent, params string[] names) =>
            parent.GetComponentsInChildren<Renderer>(true).Where(r => names.Contains(r.name)).ToArray();

        static Transform Mut(Transform parent, Mesh mesh, Vector3 localPos, Vector3 euler, float scale, Material mat)
        {
            var go = LookDevKit.Obj(parent, "Mut", mesh, localPos, mat, euler, false);
            go.transform.localScale = Vector3.one * scale;
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Glotzendes Auge auf der Haut: vom Mittelpunkt (Feldraum) in Richtung dir bis zur Oberfläche.</summary>
        static Transform EyeOn(Transform parent, S.Field field, Vector3 center, Vector3 boneOrigin, Vector3 dir, float scale)
        {
            dir.Normalize();
            var eye = Mut(parent, SphereMesh(0.045f), center - boneOrigin + dir * Reach(field, center, dir), Quaternion.FromToRotation(Vector3.right, dir).eulerAngles, scale, M("EyeWhite", "#F4EFE3", 0.8f));
            LookDevKit.Obj(eye, "Pupil", SphereMesh(0.03f), new Vector3(0.022f, 0f, 0f), M("EyePupil", "#0A0806", 0.9f), null, false);
            return eye;
        }

        /// <summary>Abstand vom Mittelpunkt bis zur Oberfläche in einer Richtung.</summary>
        static float Reach(S.Field field, Vector3 center, Vector3 dir)
        {
            float r = 0f;
            while (r < 1.5f && field(center + dir * r) < 0f) r += 0.005f;
            return r;
        }

        static Mesh Load(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/{name}.asset");
            if (m == null) Debug.LogError("Mesh für Mutation fehlt: " + name);
            return m;
        }

        static Mesh HornMesh() => LookDevKit.Lathe("CowHorn", new[] { new Vector2(0.045f, 0f), new Vector2(0.042f, 0.06f), new Vector2(0.032f, 0.13f), new Vector2(0.016f, 0.19f), new Vector2(0f, 0.22f) }, 16);
        static Mesh BeakMesh() => LookDevKit.Lathe("HenBeak", new[] { new Vector2(0.065f, 0f), new Vector2(0.06f, 0.05f), new Vector2(0.035f, 0.12f), new Vector2(0f, 0.18f) }, 16);

        /// <summary>Kuhflecken für das Huhn.</summary>
        static float HenSpots(Vector3 p)
        {
            var blobs = new[]
            {
                new Vector4(0.1f, 1.1f, 0.42f, 0.2f), new Vector4(0.3f, 0.85f, -0.36f, 0.19f), new Vector4(-0.25f, 1.05f, -0.4f, 0.22f), new Vector4(-0.3f, 1.3f, 0.2f, 0.2f),
                new Vector4(0.45f, 1.0f, 0.2f, 0.17f), new Vector4(-0.1f, 0.65f, 0.3f, 0.18f), new Vector4(0.42f, 1.35f, -0.14f, 0.13f), new Vector4(-0.62f, 1.45f, 0f, 0.16f), new Vector4(0.5f, 1.68f, 0.12f, 0.11f)
            };
            float d = float.MaxValue;
            foreach (var b in blobs) d = Mathf.Min(d, (p - (Vector3)b).magnitude - b.w);
            return d + Wobble(p * 1.6f) * 0.05f;
        }

        static float HenSpotShell(Vector3 p)
        {
            float s = HenSpots(p);
            return s > 0.06f ? s : Mathf.Max(HenSkin(p) - 0.005f, s);
        }
    }
}
