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
            looks.Add(Googly(head, new Vector3(0.2f, 0.17f, 0.16f), 3.3f, 4.1f));
            looks.Add(Sway(Look("tongue", null, Tongue(head, new Vector3(0.66f, -0.3f, 0f), 1.15f)), 1.3f, 0.6f, 0f));
            looks.Add(Look("kasatschok", null, Ushanka(head, new Vector3(-0.04f, 0.25f, 0f), 1.1f)));
            looks.Add(Rotor(head, new Vector3(-0.02f, 0.26f, 0f), 1.5f));
            looks.Add(Puffs(spine, new Vector3(-0.95f, 0.05f, 0f), 1.15f));
            var fur = new List<Renderer>();
            var ears = new List<Renderer>();
            var cowHead = BuildMesh("Cow_HeadNeck", p => S.SMin(CowNeck(p), CowHead(p - CowHeadPos), 0.08f), new Bounds(new Vector3(1.3f, 1.2f, 0f), new Vector3(1.9f, 1.3f, 0.8f)), 0.02f, CowNeckPos);
            Transform Extra(Vector3 pos, Vector3 euler, float scale)
            {
                var h = Mut(spine, cowHead, pos, euler, scale, Body("CowBody", "#F4F1EA"));
                fur.Add(h.GetComponent<Renderer>());
                CowFace(h, CowHeadPos - CowNeckPos, ears);
                return h;
            }
            looks.Add(Sway(Look("twoHeads", null, Extra(new Vector3(0.62f, 0.2f, 0f), new Vector3(0f, 36f, 34f), 1.1f)), 0.35f, 0.2f, 1f));
            looks.Add(Sway(Look("hydra", null, Extra(new Vector3(0.6f, 0.16f, -0.05f), new Vector3(0f, 58f, 30f), 0.95f), Extra(new Vector3(0.6f, 0.16f, 0.05f), new Vector3(0f, -58f, 30f), 0.95f)), 0.35f, 0.2f, 1.3f));
            looks.Add(Sway(Look("buttHead", null, Extra(new Vector3(-0.72f, 0.16f, 0f), new Vector3(0f, 180f, 8f), 0.95f)), 0.4f, 0.25f, 1f));
            var henHead = HenHeadMesh();
            looks.Add(Sway(Look("henHeads", null, new[] { new Vector4(0.28f, 0f, 35f, 1.15f), new Vector4(-0.18f, 0f, 90f, 1.5f), new Vector4(-0.62f, 0f, 150f, 1.15f) }.Select(v =>
            {
                var h = Mut(spine, henHead, new Vector3(v.x, 0.32f, 0f), new Vector3(0f, v.z, 12f), v.w, Body("HenBody", "#F6F1E4"));
                HenFace(h, HenHeadPos - HenNeckPos);
                return h;
            }).ToArray()), 0.6f, 0.4f, 2f));
            looks.Add(Spider(root.transform, 1.1f, 0.6f, 1f));
            // Nur im Gruselmodus (D239)
            looks.Add(Spider(root.transform, 1.1f, 0.6f, 1f, true));
            looks.Add(Tentacles(spine, CowTrunk, CowSpine, 1.15f, new Vector3(1.6f, 1f, 1f)));
            looks.Add(Look("brain", null, Mut(head, BrainMesh(), new Vector3(-0.04f, 0.24f, 0f), Vector3.zero, 1.75f, BrainMat())));
            looks.Add(Look("bellyMouth", null, Mouth(spine, CowTrunk, CowSpine, new Vector3(0.12f, -0.02f, -1f), 1.45f), Mouth(spine, CowTrunk, CowSpine, new Vector3(0.12f, -0.02f, 1f), 1.45f)));
            looks.Add(ManyEyes(spine, CowTrunk, CowSpine, new Vector3(1.35f, 1f, 1f), 26));
            looks.Add(Spikes(spine, CowTrunk, CowSpine, 0.75f, -0.95f, 8, 2.1f));
            var small = Load("Cow_UdderSmall");
            looks.Add(Look("udderAll", null, new[]
            {
                new Vector3(0.5f, 0.1f, -1f), new Vector3(-0.1f, 0.35f, -1f), new Vector3(-0.8f, 0.05f, -1f), new Vector3(0.5f, 0.1f, 1f), new Vector3(-0.1f, 0.35f, 1f), new Vector3(-0.8f, 0.05f, 1f), new Vector3(0.45f, 1f, 0f), new Vector3(-0.7f, 1f, 0f)
            }.Select((d, i) => OnSkin(spine, small, CowTrunk, CowSpine, Vector3.Scale(d, new Vector3(1.7f, 1f, 1f)), Vector3.down, 1.35f + 0.25f * (i % 3), M("CowUdder", "#F5A0B2", 0.4f))).ToArray()));
            looks.Add(Look("unicorn", horns, Mut(head, HornMesh(), new Vector3(0.1f, 0.2f, 0f), new Vector3(0f, 0f, -38f), 3.8f, horn)));
            looks.Add(Look("noHorns", horns));
            looks.Add(Look("thirdEye", null, EyeOn(head, CowHead, Vector3.zero, Vector3.zero, new Vector3(0.75f, 0.66f, 0f), 3.2f)));
            looks.Add(Look("bellyEyes", null, new[]
            {
                new Vector3(0.45f, -0.35f, -1f), new Vector3(0f, -0.15f, -1f), new Vector3(-0.35f, -0.55f, -1f),
                new Vector3(0.45f, -0.35f, 1f), new Vector3(0f, -0.15f, 1f), new Vector3(-0.35f, -0.55f, 1f)
            }.Select((d, i) => EyeOn(spine, CowTrunk, CowSpine, CowSpine, Vector3.Scale(d, new Vector3(1.6f, 1f, 1f)), i % 3 == 1 ? 3.8f : 2.6f)).ToArray()));
            var udderMat = M("CowUdder", "#F5A0B2", 0.4f);
            looks.Add(Look("backUdder", null, Mut(spine, Load("Cow_Udder"), new Vector3(-0.1f, 0.5f, 0f), new Vector3(180f, 0f, 0f), 1.6f, udderMat)));
            looks.Add(Look("neckUdder", null, Mut(neck, Load("Cow_UdderSmall"), new Vector3(0.18f, -0.3f, 0f), Vector3.zero, 2.1f, udderMat)));
            var wing = Load("Hen_Wing");
            var feather = Body("HenBody", "#F6F1E4");
            var wings = Look("wings", null, Mut(spine, wing, new Vector3(0.3f, 0.36f, 0.24f), new Vector3(28f, 0f, -52f), 2.7f, feather),
                Mut(spine, wing, new Vector3(0.3f, 0.36f, -0.24f), new Vector3(-28f, 0f, -52f), 2.7f, feather));
            wings.flap = 1f;
            looks.Add(wings);
            looks.Add(Look("beak", Named(head, "Muzzle", "Nostril"), Mut(head, BeakMesh(), new Vector3(0.52f, -0.17f, 0f), new Vector3(0f, 0f, -102f), 3.8f, M("HenBeak", "#EFA01A", 0.45f))));
            looks.Add(Look("grin", null, Grin(head, new Vector3(0.5f, -0.24f, 0f), 1.3f)));
            looks.Add(Arms(spine, new Vector3(0.5f, 0.16f, 0.4f), 1.7f));
            looks.Add(Look("director", horns, DirectorCap(head, new Vector3(-0.03f, 0.2f, 0f), 1.1f), DirectorMoustache(head, new Vector3(0.72f, -0.13f, 0f), 2.1f)));
            Attach(root, looks, spine, true, fur, ears);
        }

        static void HenMutations(GameObject root, Transform spine, Transform head)
        {
            var looks = new List<AnimalMutations.Look>();
            var horn = M("CowHorn", "#E2D4B4", 0.5f);
            var beak = Named(head, "Beak");
            var comb = Named(head, "Comb");
            looks.Add(Googly(head, new Vector3(0.12f, 0.08f, 0.115f), 2.3f, 3f));
            looks.Add(Sway(Look("tongue", null, Tongue(head, new Vector3(0.2f, -0.07f, 0f), 0.85f)), 1.3f, 0.6f, 0f));
            looks.Add(Look("kasatschok", comb, Ushanka(head, new Vector3(-0.02f, 0.12f, 0f), 0.85f)));
            looks.Add(Rotor(head, new Vector3(-0.02f, 0.17f, 0f), 1.1f));
            looks.Add(Puffs(spine, new Vector3(-0.55f, 0.05f, 0f), 0.9f));
            var face = Named(head, "Beak", "Comb", "Eye", "Pupil", "Googly", "GooglyPupil");
            var fur = new List<Renderer>();
            var ears = new List<Renderer>();
            var henHead = HenHeadMesh();
            Transform Extra(Vector3 pos, Vector3 euler, float scale)
            {
                var h = Mut(spine, henHead, pos, euler, scale, Body("HenBody", "#F6F1E4"));
                fur.Add(h.GetComponent<Renderer>());
                HenFace(h, HenHeadPos - HenNeckPos);
                return h;
            }
            looks.Add(Sway(Look("twoHeads", null, Extra(new Vector3(0.14f, 0.24f, -0.14f), new Vector3(-50f, 22f, 0f), 1.3f)), 0.4f, 0.3f, 1f));
            looks.Add(Sway(Look("hydra", null, Extra(new Vector3(0.2f, 0.22f, -0.14f), new Vector3(-48f, 30f, 0f), 1.1f), Extra(new Vector3(0.2f, 0.22f, 0.14f), new Vector3(48f, -30f, 0f), 1.1f)), 0.4f, 0.3f, 1.3f));
            looks.Add(Sway(Look("buttHead", null, Extra(new Vector3(-0.32f, 0.12f, 0f), new Vector3(0f, 180f, -28f), 1.2f)), 0.4f, 0.3f, 1f));
            var cow = Mut(head, BuildMesh("Cow_HeadOnly", CowHead, new Bounds(new Vector3(0.22f, 0f, 0f), new Vector3(1.2f, 0.85f, 0.75f)), 0.018f, Vector3.zero), new Vector3(-0.02f, 0f, 0f), Vector3.zero, 1.05f, Body("CowBody", "#F4F1EA"));
            fur.Add(cow.GetComponent<Renderer>());
            CowFace(cow, Vector3.zero, ears);
            looks.Add(Look("cowHead", face, cow));
            looks.Add(Look("bigBeak", beak, Mut(head, BeakMesh(), new Vector3(0.1f, -0.03f, 0f), new Vector3(0f, 0f, -98f), 4.4f, M("HenBeak", "#EFA01A", 0.45f))));
            var cowLeg = BuildMesh("Cow_LegSingle", q => S.SMin(CowLegUpper(q, false), CowLegLower(q, false), 0.05f), new Bounds(new Vector3(0f, -0.2f, 0f), new Vector3(0.45f, 1.05f, 0.45f)), 0.014f, Vector3.zero);
            looks.Add(Look("cowLegs", Named(root.transform, "LegMesh"), root.transform.Cast<Transform>().Where(x => x.name == "Leg").Select(x =>
            {
                var l = Mut(x, cowLeg, Vector3.zero, Vector3.zero, 0.69f, Body("CowBody", "#F4F1EA"));
                fur.Add(l.GetComponent<Renderer>());
                LookDevKit.Obj(l, "Hoof", HoofMesh(), new Vector3(0.01f, -0.72f, 0f), M("CowHoof", "#2A211C", 0.45f), null, false);
                return l;
            }).ToArray()));
            looks.Add(Spider(root.transform, 0.98f, 0.34f, 0.88f));
            // Nur im Gruselmodus (D239)
            looks.Add(Spider(root.transform, 0.98f, 0.34f, 0.88f, true));
            looks.Add(Tentacles(spine, HenCore, HenBodyPos, 0.95f, Vector3.one));
            looks.Add(Look("brain", comb, Mut(head, BrainMesh(), new Vector3(-0.02f, 0.17f, 0f), Vector3.zero, 1.5f, BrainMat())));
            looks.Add(Look("bellyMouth", null, Mouth(spine, HenCore, HenBodyPos, new Vector3(0.42f, -0.3f, -1f), 0.95f)));
            looks.Add(ManyEyes(spine, HenCore, HenBodyPos, Vector3.one, 20));
            looks.Add(Look("cyclops", Named(head, "Eye", "Pupil"), EyeOn(head, HenHead, Vector3.zero, Vector3.zero, new Vector3(0.9f, 0.4f, 0f), 3.6f)));
            looks.Add(Spikes(spine, HenCore, HenBodyPos, 0.2f, -0.5f, 5, 1.9f));
            looks.Add(Look("horns", null, new[] { 1f, -1f }.Select(z => Mut(head, HornMesh(), new Vector3(0f, 0.13f, 0.1f * z), new Vector3(42f * z, 0f, -8f), 2.4f, horn)).ToArray()));
            looks.Add(Look("bellyEyes", null, new[]
            {
                new Vector3(0.5f, -0.45f, -0.8f), new Vector3(0.95f, -0.25f, -0.25f), new Vector3(0.5f, -0.45f, 0.8f), new Vector3(0.95f, -0.25f, 0.25f)
            }.Select((d, i) => EyeOn(spine, HenCore, HenBodyPos, HenBodyPos, d, i % 2 == 0 ? 2.8f : 2.1f)).ToArray()));
            looks.Add(Look("udder", null, Mut(spine, Load("Cow_Udder"), new Vector3(0.05f, -0.4f, 0f), Vector3.zero, 1.25f, M("CowUdder", "#F5A0B2", 0.4f))));
            var leg = Load("Hen_Leg");
            var beakMat = M("HenBeak", "#EFA01A", 0.45f);
            var legs = Look("backLegs", null, new[] { 1f, -1f }.Select(z => Mut(spine, leg, new Vector3(-0.08f, 0.52f, 0.14f * z), new Vector3(180f + 18f * z, 0f, 0f), 2.2f, beakMat)).ToArray());
            legs.flap = 1f;
            looks.Add(legs);
            looks.Add(Look("noBeak", beak));
            var dir = new Vector3(0.8f, -0.05f, -0.6f).normalized;
            looks.Add(Look("bellyBeak", beak, Mut(spine, BeakMesh(), dir * (Reach(HenCore, HenBodyPos, dir) - 0.03f), Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, 3.3f, beakMat)));
            looks.Add(Look("grin", beak, Grin(head, new Vector3(0.08f, -0.07f, 0f), 0.95f)));
            looks.Add(Arms(spine, new Vector3(0.18f, 0.12f, 0.36f), 1.4f));
            looks.Add(Look("director", comb, DirectorCap(head, new Vector3(-0.01f, 0.13f, 0f), 0.8f), DirectorMoustache(head, new Vector3(0.21f, -0.01f, 0f), 1.35f)));
            Attach(root, looks, spine, false, fur, ears);
        }

        static void Attach(GameObject root, List<AnimalMutations.Look> looks, Transform spine, bool spotted, List<Renderer> fur, List<Renderer> ears)
        {
            var m = root.AddComponent<AnimalMutations>();
            var all = root.GetComponentsInChildren<Renderer>(true);
            m.Setup(looks.ToArray(), spine, spotted, all.Where(r => r.name == FunEye).ToArray(), all.Where(r => r.name == PlainEye).ToArray());
            var so = new SerializedObject(root.GetComponent<AnimalVisuals>());
            so.FindProperty("mutations").objectReferenceValue = m;
            Append(so.FindProperty("bodyRenderers"), fur);
            Append(so.FindProperty("spotRenderers"), ears);
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var l in looks)
                foreach (var t in l.show)
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) BlockoutKit.SetStatic(c.gameObject, false);
        }

        /// <summary>Zusätzliche Köpfe und Beine wechseln die Farbe mit dem Fell.</summary>
        static void Append(SerializedProperty list, List<Renderer> more)
        {
            foreach (var r in more)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = r;
            }
        }

        static AnimalMutations.Look Sway(AnimalMutations.Look l, float amount, float speed, float phase)
        {
            l.flap = amount;
            l.flapSpeed = speed;
            l.flapPhase = phase;
            return l;
        }

        /// <summary>Augen der Zusatzköpfe gibt es doppelt: riesig und schielend oder (Gruselmodus) normal.</summary>
        const string FunEye = "FunEye", PlainEye = "PlainEye";

        /// <summary>Gesicht für einen weiteren Kuhkopf; o = Kopfmitte im Elternteil.</summary>
        static void CowFace(Transform h, Vector3 o, List<Renderer> ears)
        {
            LookDevKit.Obj(h, "Muzzle", Load("Cow_Muzzle"), o, M("CowPink", "#EFA7B4", 0.35f), null, false);
            foreach (float z in new[] { 1f, -1f })
            {
                LookDevKit.Obj(h, "Nostril", Load("Cow_Nostril" + (z > 0 ? "L" : "R")), o, M("CowNostril", "#4A2228", 0.6f), null, false);
                LookDevKit.Obj(h, PlainEye, SphereMesh(0.045f), o + new Vector3(0.15f, 0.08f, 0.19f * z), M("EyeWhite", "#F4EFE3", 0.8f), null, false).transform.localScale = Vector3.one * 1.5f;
                LookDevKit.Obj(h, PlainEye, SphereMesh(0.03f), o + new Vector3(0.19f, 0.09f, 0.225f * z), M("EyePupil", "#0A0806", 0.9f), null, false).transform.localScale = Vector3.one * 1.3f;
                LookDevKit.Obj(h, FunEye, SphereMesh(0.045f), o + new Vector3(0.17f, 0.13f, 0.17f * z), M("EyeWhite", "#F4EFE3", 0.8f), null, false).transform.localScale = Vector3.one * (z > 0f ? 2.9f : 2.3f);
                LookDevKit.Obj(h, FunEye, SphereMesh(0.03f), o + new Vector3(0.235f, 0.13f + 0.03f * z, z > 0f ? 0.235f : -0.215f), M("EyePupil", "#0A0806", 0.9f), null, false).transform.localScale = Vector3.one * 2f;
                LookDevKit.Obj(h, "Horn", HornMesh(), o + new Vector3(-0.06f, 0.2f, 0.15f * z), M("CowHorn", "#E2D4B4", 0.5f), new Vector3(-38f * z, 0f, -10f), false);
                ears.Add(LookDevKit.Obj(h, "Ear", Load("Cow_Ear" + (z > 0 ? "L" : "R")), o + new Vector3(-0.07f, 0.1f, 0.15f * z), M("CowSpot", "#1C1A19", 0.15f), null, false).GetComponent<Renderer>());
            }
        }

        static Mesh HenHeadMesh() => BuildMesh("Hen_HeadNeck", p => S.SMin(HenNeck(p), HenHead(p - HenHeadPos), 0.06f) + Wobble(p * 5f) * 0.008f,
            new Bounds(new Vector3(0.42f, 1.38f, 0f), new Vector3(1.0f, 1.05f, 0.65f)), 0.016f, HenNeckPos);

        static void HenFace(Transform h, Vector3 o)
        {
            LookDevKit.Obj(h, "Comb", Load("Hen_Comb"), o, M("HenComb", "#D21E28", 0.45f), null, false);
            LookDevKit.Obj(h, "Beak", BeakMesh(), o + new Vector3(0.17f, -0.01f, 0f), M("HenBeak", "#EFA01A", 0.45f), new Vector3(0f, 0f, -98f), false);
            foreach (float z in new[] { 1f, -1f })
            {
                LookDevKit.Obj(h, PlainEye, SphereMesh(0.045f), o + new Vector3(0.13f, 0.05f, 0.135f * z), M("EyeWhite", "#F4EFE3", 0.8f), null, false);
                LookDevKit.Obj(h, PlainEye, SphereMesh(0.028f), o + new Vector3(0.155f, 0.055f, 0.16f * z), M("EyePupil", "#0A0806", 0.9f), null, false);
                LookDevKit.Obj(h, FunEye, SphereMesh(0.045f), o + new Vector3(0.12f, 0.08f, 0.115f * z), M("EyeWhite", "#F4EFE3", 0.8f), null, false).transform.localScale = Vector3.one * (z > 0f ? 2.5f : 2f);
                LookDevKit.Obj(h, FunEye, SphereMesh(0.028f), o + new Vector3(0.18f, 0.08f + 0.025f * z, 0.165f * z), M("EyePupil", "#0A0806", 0.9f), null, false).transform.localScale = Vector3.one * 1.8f;
            }
        }

        /// <summary>Teil auf die Haut setzen; up = Achse des Meshes, die von der Haut wegzeigt.</summary>
        static Transform OnSkin(Transform parent, Mesh mesh, S.Field field, Vector3 center, Vector3 dir, Vector3 up, float scale, Material mat, float sink = 0.04f)
        {
            dir.Normalize();
            return Mut(parent, mesh, dir * (Reach(field, center, dir) - sink), Quaternion.FromToRotation(up, dir).eulerAngles, scale, mat);
        }

        /// <summary>Sechs haarige Spinnenbeine, hängen an der Wurzel, damit die Spitzen am Boden bleiben.</summary>
        static AnimalMutations.Look Spider(Transform root, float height, float spread, float scale, bool dark = false)
        {
            var knee = new Vector3(0f, 0.62f, 0.5f);
            var foot = new Vector3(0f, -1.1f, 1.02f);
            var mesh = BuildMesh("Mut_SpiderLeg", p => S.SMin(S.Capsule(p, Vector3.zero, knee, 0.1f, 0.06f), S.Capsule(p, knee, foot, 0.07f, 0.015f), 0.05f) + Wobble(p * 9f) * 0.012f,
                new Bounds(new Vector3(0f, -0.2f, 0.5f), new Vector3(0.4f, 2.1f, 1.4f)), 0.02f, Vector3.zero);
            var mat = dark ? M("MutSpiderDark", "#2B1C22", 0.55f) : M("MutSpider", "#EFA01A", 0.45f);
            var legs = new List<Transform>();
            foreach (float side in new[] { 0f, 180f })
                for (int i = -1; i <= 1; i++)
                    legs.Add(Mut(root, mesh, new Vector3(i * spread, height, side > 0f ? -0.15f : 0.15f), new Vector3(0f, side + i * (side > 0f ? -28f : 28f), 0f), scale, mat));
            return Sway(Look(dark ? "spiderLegsDark" : "spiderLegs", null, legs.ToArray()), 0.16f, 0.7f, 2.1f);
        }

        /// <summary>Stachelkamm aus Hörnern vom Nacken bis zum Schwanz.</summary>
        static AnimalMutations.Look Spikes(Transform spine, S.Field field, Vector3 center, float from, float to, int n, float scale)
        {
            var mat = M("CowHorn", "#E2D4B4", 0.5f);
            return Look("spikes", null, Enumerable.Range(0, n).Select(i =>
            {
                var start = center + new Vector3(Mathf.Lerp(from, to, i / (n - 1f)), 0f, 0f);
                return Mut(spine, HornMesh(), start - center + Vector3.up * (Reach(field, start, Vector3.up) - 0.04f), new Vector3(0f, 0f, 22f), scale * (0.65f + 0.5f * Mathf.Sin((i + 0.7f) / n * Mathf.PI)), mat);
            }).ToArray());
        }

        /// <summary>Strahlendes Menschengebiss: zwei Zahnreihen im Bogen, zum Grinsen hochgezogen, mit Zahnfleisch.</summary>
        static Transform Grin(Transform head, Vector3 pos, float scale)
        {
            const int n = 9;
            Vector3 At(float a, float y, float r) => new Vector3(Mathf.Cos(a) * 0.19f * r, y + 0.09f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 2f), Mathf.Sin(a) * 0.21f * r);
            float Angle(int i) => (i / (n - 1f) - 0.5f) * 150f * Mathf.Deg2Rad;
            var bounds = new Bounds(new Vector3(0.1f, 0.04f, 0f), new Vector3(0.36f, 0.36f, 0.56f));
            var teeth = BuildMesh("Mut_GrinTeeth", p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float a = Angle(i), w = i == n / 2 || i == n / 2 - 1 || i == n / 2 + 1 ? 0.034f : 0.03f;
                    var rot = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    d = Mathf.Min(d, S.Ellipsoid(p, At(a, 0.04f, 1f), new Vector3(0.022f, 0.048f, w), rot));
                    d = Mathf.Min(d, S.Ellipsoid(p, At(a, -0.04f, 0.97f), new Vector3(0.02f, 0.042f, w), rot));
                }
                return d;
            }, bounds, 0.006f, Vector3.zero);
            var gum = BuildMesh("Mut_GrinGum", p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < n - 1; i++)
                {
                    d = S.SMin(d, S.Capsule(p, At(Angle(i), 0.085f, 0.97f), At(Angle(i + 1), 0.085f, 0.97f), 0.03f, 0.03f), 0.02f);
                    d = S.SMin(d, S.Capsule(p, At(Angle(i), -0.08f, 0.94f), At(Angle(i + 1), -0.08f, 0.94f), 0.028f, 0.028f), 0.02f);
                }
                return d;
            }, bounds, 0.01f, Vector3.zero);
            var t = Mut(head, teeth, pos, Vector3.zero, scale, M("MutTeeth", "#FFFDF4", 0.85f));
            LookDevKit.Obj(t, "Gum", gum, Vector3.zero, M("MutGum", "#D9707C", 0.6f), null, false);
            return t;
        }

        /// <summary>Zwei angespannte Muskelarme mit geballter Faust; der erste salutiert, wenn der Direktor spricht.</summary>
        static AnimalMutations.Look Arms(Transform spine, Vector3 shoulder, float scale)
        {
            var elbow = new Vector3(0f, -0.02f, 0.44f);
            var wrist = new Vector3(0f, 0.4f, 0.36f);
            var mesh = BuildMesh("Mut_Arm", p =>
            {
                float d = S.SMin(S.Sphere(p, Vector3.zero, 0.15f), S.Capsule(p, Vector3.zero, elbow, 0.1f, 0.08f), 0.06f);
                d = S.SMin(d, S.Ellipsoid(p, new Vector3(0f, 0.08f, 0.24f), new Vector3(0.1f, 0.11f, 0.14f)), 0.03f);
                d = S.SMin(d, S.Ellipsoid(p, new Vector3(0f, -0.08f, 0.22f), new Vector3(0.08f, 0.07f, 0.15f)), 0.04f);
                d = S.SMin(d, S.Capsule(p, elbow, Vector3.Lerp(elbow, wrist, 0.4f), 0.08f, 0.095f), 0.04f);
                d = S.SMin(d, S.Capsule(p, Vector3.Lerp(elbow, wrist, 0.4f), wrist, 0.09f, 0.055f), 0.04f);
                d = S.SMin(d, S.Ellipsoid(p, wrist + new Vector3(0f, 0.09f, -0.01f), new Vector3(0.075f, 0.085f, 0.09f)), 0.02f);
                for (int i = 0; i < 4; i++) d = S.SMin(d, S.Sphere(p, wrist + new Vector3(0.055f, 0.13f, -0.07f + i * 0.04f), 0.027f), 0.008f);
                return S.SMin(d, S.Capsule(p, wrist + new Vector3(0.05f, 0.05f, -0.07f), wrist + new Vector3(0.09f, 0.08f, 0f), 0.024f, 0.022f), 0.01f);
            }, new Bounds(new Vector3(0f, 0.18f, 0.2f), new Vector3(0.44f, 0.86f, 0.84f)), 0.012f, Vector3.zero);
            var skin = M("MutArm", "#D99A78", 0.45f);
            var look = Look("arms", null, Mut(spine, mesh, Vector3.Scale(shoulder, new Vector3(1f, 1f, -1f)), new Vector3(0f, 180f, 0f), scale, skin), Mut(spine, mesh, shoulder, Vector3.zero, scale, skin));
            look.salute = new Vector3(0f, -65f, 0f);
            return Sway(look, 0.7f, 0.45f, Mathf.PI);
        }

        /// <summary>Riesige, ungleich große Kulleraugen; die Pupillen kreisen getrennt und schauen nie in dieselbe Richtung.</summary>
        static AnimalMutations.Look Googly(Transform head, Vector3 pos, float small, float big)
        {
            var eyes = new[] { 1f, -1f }.Select(z =>
            {
                var dir = new Vector3(0.78f, 0.12f, 0.6f * z).normalized;
                var eye = Mut(head, SphereMesh(0.045f), Vector3.Scale(pos, new Vector3(1f, 1f, z)), Quaternion.FromToRotation(Vector3.right, dir).eulerAngles, z > 0f ? big : small, M("EyeWhite", "#F4EFE3", 0.8f));
                eye.name = "Googly";
                LookDevKit.Obj(eye, "GooglyPupil", SphereMesh(0.028f), new Vector3(0.024f, 0.013f, 0f), M("EyePupil", "#0A0806", 0.9f), null, false);
                return eye;
            }).ToArray();
            var look = Look("googly", Named(head, "Eye", "Pupil"), eyes);
            look.googly = true;
            return look;
        }

        /// <summary>Lange Zunge, hängt seitlich aus dem Maul und schlackert.</summary>
        static Transform Tongue(Transform head, Vector3 pos, float scale)
        {
            var mesh = BuildMesh("Mut_Tongue", p =>
            {
                var q = new Vector3(p.x, p.y, p.z * 0.42f);
                float d = S.SMin(S.Capsule(q, new Vector3(-0.08f, 0.02f, 0f), new Vector3(0.08f, 0f, 0f), 0.028f, 0.03f), S.Capsule(q, new Vector3(0.08f, 0f, 0f), new Vector3(0.12f, -0.42f, 0f), 0.03f, 0.042f), 0.04f);
                return S.SSub(d, S.Capsule(p, new Vector3(0.12f, 0.02f, 0f), new Vector3(0.165f, -0.36f, 0f), 0.014f, 0.012f), 0.01f);
            }, new Bounds(new Vector3(0.03f, -0.2f, 0f), new Vector3(0.36f, 0.62f, 0.32f)), 0.01f, Vector3.zero);
            return Mut(head, mesh, pos, new Vector3(14f, 0f, 0f), scale, M("MutTongue", "#E2536B", 0.75f));
        }

        /// <summary>Uschanka mit abstehenden Ohrenklappen und rotem Stern.</summary>
        static Transform Ushanka(Transform head, Vector3 pos, float scale)
        {
            var g = Prop(head, pos, new Vector3(0f, 90f, 0f), scale);
            var fur = M("MutUshankaFur", "#5B4030", 0.05f);
            var cloth = M("MutUshankaCloth", "#7A6A48", 0.15f);
            LookDevKit.Cyl(g, "Crown", new Vector3(0f, 0.13f, 0f), 0.25f, 0.2f, cloth, null, false, 18);
            LookDevKit.Cyl(g, "Brim", new Vector3(0f, 0.03f, 0f), 0.3f, 0.14f, fur, null, false, 18);
            LookDevKit.Box(g, "Front", new Vector3(0f, 0.1f, 0.27f), new Vector3(0.36f, 0.2f, 0.07f), fur, new Vector3(-8f, 0f, 0f), false);
            foreach (float s in new[] { 1f, -1f })
                LookDevKit.Box(g, "Flap", new Vector3(0.4f * s, 0.06f, 0f), new Vector3(0.3f, 0.06f, 0.22f), fur, new Vector3(0f, 0f, -18f * s), false);
            LookDevKit.Box(g, "Star", new Vector3(0f, 0.12f, 0.315f), new Vector3(0.1f, 0.1f, 0.02f), M("MutCapRed", "#B3211E", 0.4f), new Vector3(0f, 0f, 45f), false);
            LookDevKit.Box(g, "Star", new Vector3(0f, 0.12f, 0.316f), new Vector3(0.1f, 0.1f, 0.02f), M("MutCapRed", "#B3211E", 0.4f), null, false);
            return g;
        }

        /// <summary>Bunte Propellermütze: Kappe und getrennt drehende Blätter.</summary>
        static AnimalMutations.Look Rotor(Transform head, Vector3 pos, float scale)
        {
            var red = M("MutCapRed", "#B3211E", 0.4f);
            var yellow = M("MutCapStar", "#E2B33C", 0.7f);
            var cap = Prop(head, pos, Vector3.zero, scale);
            LookDevKit.Cyl(cap, "Band", new Vector3(0f, 0f, 0f), 0.2f, 0.06f, yellow, null, false, 18);
            LookDevKit.Obj(cap, "Dome", SphereMesh(0.045f), Vector3.zero, red, null, false).transform.localScale = new Vector3(4.1f, 3.2f, 4.1f);
            LookDevKit.Cyl(cap, "Stick", new Vector3(0f, 0.2f, 0f), 0.015f, 0.16f, yellow, null, false, 8);
            var blades = Prop(head, pos + Vector3.up * 0.28f * scale, Vector3.zero, scale);
            foreach (float s in new[] { 1f, -1f })
                LookDevKit.Box(blades, "Blade", new Vector3(0.26f * s, 0f, 0f), new Vector3(0.48f, 0.018f, 0.12f), s > 0f ? red : yellow, new Vector3(16f * s, 0f, 0f), false);
            return new AnimalMutations.Look { id = "propeller", show = new[] { blades, cap }, rotor = true };
        }

        /// <summary>Grüne Pupswölkchen am Hinterteil.</summary>
        static AnimalMutations.Look Puffs(Transform spine, Vector3 pos, float scale)
        {
            var mesh = BuildMesh("Mut_Puff", p =>
            {
                float d = S.Sphere(p, Vector3.zero, 0.16f);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f, y = 1f - 2f * (i + 0.5f) / 7f, r = Mathf.Sqrt(1f - y * y);
                    d = S.SMin(d, S.Sphere(p, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * 0.14f, 0.1f), 0.03f);
                }
                return d;
            }, new Bounds(Vector3.zero, Vector3.one * 0.56f), 0.02f, Vector3.zero);
            var mat = M("MutPuff", "#A9C24A", 0.05f);
            var look = Look("fart", null, Enumerable.Range(0, 5).Select(i => Mut(spine, mesh, pos, new Vector3(i * 70f, i * 40f, 0f), scale * (0.8f + 0.2f * (i % 3)), mat)).ToArray());
            look.puff = true;
            return look;
        }

        /// <summary>Schirmmütze des Direktors, Schirm zeigt nach vorn (+X).</summary>
        static Transform DirectorCap(Transform head, Vector3 pos, float scale)
        {
            var g = Prop(head, pos, new Vector3(0f, 90f, 0f), scale);
            var green = BlockoutKit.Mat("LD_DirCapGreen", LabMaterials.Hex("#2F3A26"), 0f, 0.28f);
            LookDevKit.Cyl(g, "CapBand", new Vector3(0f, 0.02f, 0f), 0.265f, 0.085f, M("MutCapRed", "#B3211E", 0.4f), null, false, 18);
            LookDevKit.Cyl(g, "CapCrown", new Vector3(0f, 0.11f, -0.01f), 0.34f, 0.11f, green, null, false, 18);
            LookDevKit.Box(g, "CapVisor", new Vector3(0f, -0.025f, 0.25f), new Vector3(0.32f, 0.024f, 0.18f), M("MutCapVisor", "#15130F", 0.7f), new Vector3(14f, 0f, 0f), false);
            LookDevKit.Box(g, "CapStar", new Vector3(0f, 0.075f, 0.28f), new Vector3(0.08f, 0.08f, 0.025f), M("MutCapStar", "#E2B33C", 0.7f), new Vector3(0f, 0f, 45f), false);
            return g;
        }

        static Transform DirectorMoustache(Transform head, Vector3 pos, float scale)
        {
            var g = Prop(head, pos, new Vector3(0f, 90f, 0f), scale);
            var hair = BlockoutKit.Mat("LD_DirHairDark", LabMaterials.Hex("#47443F"), 0f, 0.2f);
            LookDevKit.Box(g, "Center", Vector3.zero, new Vector3(0.12f, 0.055f, 0.05f), hair, null, false);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Box(g, "Side", new Vector3(0.085f * s, -0.015f, -0.01f), new Vector3(0.13f, 0.052f, 0.048f), hair, new Vector3(0f, 12f * s, -18f * s), false);
            return g;
        }

        /// <summary>Leeres, ausgeblendetes Elternteil für ein Mutationsteil aus mehreren Stücken.</summary>
        static Transform Prop(Transform parent, Vector3 pos, Vector3 euler, float scale)
        {
            var g = BlockoutKit.Group(parent, "Mut", pos);
            g.localEulerAngles = euler;
            g.localScale = Vector3.one * scale;
            g.gameObject.SetActive(false);
            return g;
        }

        static AnimalMutations.Look Tentacles(Transform spine, S.Field field, Vector3 center, float scale, Vector3 stretch)
        {
            var pts = new[] { Vector3.zero, new Vector3(0.05f, 0.24f, 0f), new Vector3(-0.06f, 0.48f, 0.06f), new Vector3(0.09f, 0.7f, 0.1f), new Vector3(0.24f, 0.8f, 0.06f) };
            var mesh = BuildMesh("Mut_Tentacle", p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < 4; i++) d = S.SMin(d, S.Capsule(p, pts[i], pts[i + 1], 0.1f - i * 0.02f, 0.08f - i * 0.02f), 0.04f);
                for (int i = 0; i < 7; i++) d = Mathf.Min(d, S.Sphere(p, Vector3.Lerp(pts[i / 2], pts[i / 2 + 1], (i % 2) * 0.5f) + new Vector3(0.075f - i * 0.008f, 0.03f, 0f), 0.034f - i * 0.003f));
                return d;
            }, new Bounds(new Vector3(0.06f, 0.4f, 0.04f), new Vector3(0.7f, 1.15f, 0.5f)), 0.014f, Vector3.zero);
            var mat = M("MutTentacle", "#6B2F6E", 0.8f);
            var dirs = new[] { new Vector3(0.5f, 0.5f, -1f), new Vector3(-0.1f, 0.1f, -1f), new Vector3(-0.6f, 0.6f, -1f), new Vector3(0.5f, 0.5f, 1f), new Vector3(-0.1f, 0.1f, 1f), new Vector3(-0.6f, 0.6f, 1f), new Vector3(0.1f, 1f, 0f), new Vector3(-0.5f, 1f, 0.1f) };
            return Sway(Look("tentacles", null, dirs.Select((d, i) => OnSkin(spine, mesh, field, center, Vector3.Scale(d, stretch), Vector3.up, scale * (0.85f + 0.12f * (i % 3)), mat)).ToArray()), 0.9f, 0.3f, 1.7f);
        }

        static Material BrainMat() => M("MutBrain", "#D98A95", 0.75f);

        /// <summary>Freiliegendes Gehirn mit Windungen und Mittelfurche.</summary>
        static Mesh BrainMesh() => BuildMesh("Mut_Brain", p =>
        {
            float d = Mathf.Min(S.Ellipsoid(p, new Vector3(0f, 0f, 0.06f), new Vector3(0.17f, 0.12f, 0.09f)), S.Ellipsoid(p, new Vector3(0f, 0f, -0.06f), new Vector3(0.17f, 0.12f, 0.09f)));
            return d + Mathf.Abs(Mathf.Sin(p.x * 38f + 5f * Wobble(p * 5f)) * Mathf.Cos(p.y * 30f + p.z * 26f)) * 0.014f - 0.006f;
        }, new Bounds(Vector3.zero, new Vector3(0.44f, 0.34f, 0.4f)), 0.007f, Vector3.zero);

        /// <summary>Maul mit Zähnen und Zunge auf der Flanke (Mesh-Achse +X zeigt nach außen).</summary>
        static Transform Mouth(Transform spine, S.Field field, Vector3 center, Vector3 dir, float scale)
        {
            var lips = BuildMesh("Mut_Lips", p => Mathf.Max(S.Ellipsoid(p, Vector3.zero, new Vector3(0.1f, 0.2f, 0.34f)), -S.Ellipsoid(p, new Vector3(0.1f, 0f, 0f), new Vector3(0.12f, 0.14f, 0.27f))),
                new Bounds(Vector3.zero, new Vector3(0.3f, 0.5f, 0.8f)), 0.012f, Vector3.zero);
            var throat = BuildMesh("Mut_Throat", p => S.Ellipsoid(p, Vector3.zero, new Vector3(0.03f, 0.145f, 0.28f)), new Bounds(Vector3.zero, new Vector3(0.12f, 0.4f, 0.7f)), 0.012f, Vector3.zero);
            var tongue = BuildMesh("Mut_MouthTongue", p => S.SMin(S.Capsule(p, Vector3.zero, new Vector3(0.14f, -0.05f, 0f), 0.06f, 0.05f), S.Capsule(p, new Vector3(0.14f, -0.05f, 0f), new Vector3(0.17f, -0.24f, 0.02f), 0.05f, 0.045f), 0.03f),
                new Bounds(new Vector3(0.09f, -0.1f, 0f), new Vector3(0.4f, 0.5f, 0.25f)), 0.01f, Vector3.zero);
            // An der Haut ausrichten, dabei fast aufrecht bleiben
            dir.Normalize();
            var pos = dir * Reach(field, center, dir);
            var q = center + pos;
            const float h = 0.03f;
            var n = new Vector3(field(q + Vector3.right * h) - field(q - Vector3.right * h), 0.4f * (field(q + Vector3.up * h) - field(q - Vector3.up * h)), field(q + Vector3.forward * h) - field(q - Vector3.forward * h)).normalized;
            var side = Vector3.Cross(n, Vector3.up);
            var t = Mut(spine, lips, pos + n * 0.01f, Quaternion.LookRotation(side, Vector3.Cross(side, n)).eulerAngles, scale, M("MutLips", "#8E1F2C", 0.7f));
            LookDevKit.Obj(t, "Throat", throat, new Vector3(0.005f, 0f, 0f), M("MutThroat", "#1A0508", 0.3f), null, false);
            LookDevKit.Obj(t, "Tongue", tongue, new Vector3(0f, -0.05f, 0.05f), M("MutTongue", "#D4566A", 0.8f), null, false);
            var tooth = M("MutTooth", "#E8DDB8", 0.6f);
            for (int i = 0; i < 7; i++)
            {
                float z = (i - 3) * 0.072f, y = 0.15f * Mathf.Sqrt(1f - z * z / 0.085f);
                foreach (float s in new[] { 1f, -1f })
                {
                    var o = LookDevKit.Obj(t, "Tooth", HornMesh(), new Vector3(0.055f, y * s, z + (s > 0f ? 0f : 0.02f)), tooth, new Vector3(s > 0f ? 180f : 0f, 0f, 0f), false);
                    o.transform.localScale = Vector3.one * (i % 2 == 0 ? 0.62f : 0.45f);
                }
            }
            return t;
        }

        /// <summary>Augen über den ganzen Rumpf, gleichmäßig verteilt (goldener Winkel), verschieden groß.</summary>
        static AnimalMutations.Look ManyEyes(Transform spine, S.Field field, Vector3 center, Vector3 stretch, int n) =>
            Look("manyEyes", null, Enumerable.Range(0, n).Select(i =>
            {
                float y = 0.92f - 1.5f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                return EyeOn(spine, field, center, center, Vector3.Scale(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), stretch), 1.3f + 0.9f * (i * 7 % 5) / 2f);
            }).ToArray());

        static Mesh HoofMesh() => LookDevKit.Lathe("CowHoof", new[] { new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.074f, 0.03f), new Vector2(0.066f, 0.1f), new Vector2(0.058f, 0.12f), new Vector2(0f, 0.12f) }, 20);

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
