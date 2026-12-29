using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Erzeugt das Player-Prefab: CharacterController, Ego-Steuerung, Interaktion, Kamera mit Post-Processing
    /// und Ego-Hände (ohne Spritze) (Maße wie im Prototyp, z gespiegelt).
    /// </summary>
    public static class PlayerBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Characters/Player.prefab";

        public static GameObject Build(GameConfig cfg)
        {
            var P = cfg.player;
            var root = new GameObject("Player");
            var cc = root.AddComponent<CharacterController>();
            cc.radius = P.radius;
            cc.height = P.height;
            cc.center = new Vector3(0f, P.height * 0.5f, 0f);
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.02f;

            var rig = new GameObject("CameraRig").transform;
            rig.SetParent(root.transform, false);
            rig.localPosition = new Vector3(0f, cfg.layout.playerStart.eyeHeight, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rig, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.fieldOfView = P.fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = LabMaterials.Hex("#1C1612");
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var fps = root.AddComponent<FirstPersonController>();
            var interaction = root.AddComponent<InteractionSystem>();
            root.AddComponent<CameraShake>();
            root.AddComponent<PlayerSerumEffects>();
            root.AddComponent<InfectionSystem>();
            Set(fps, "cameraRig", rig);
            Set(fps, "cam", cam);

            BuildHands(camGo.transform, fps, interaction);
            return root;
        }

        static void BuildHands(Transform cam, FirstPersonController fps, InteractionSystem interaction)
        {
            var sleeve = BlockoutKit.Mat("Sleeve", LabMaterials.Hex("#4F5238"), 0f, 0.05f);
            var skin = BlockoutKit.Mat("Skin", LabMaterials.Hex("#F2C9A0"), 0f, 0.35f);

            var vm = BlockoutKit.Group(cam, "ViewModel", Vector3.zero);
            var right = BlockoutKit.Group(vm, "RightHand", new Vector3(0.3f, -0.3f, 0.5f));
            right.localEulerAngles = new Vector3(-5.7f, 4.6f, 0f);
            BlockoutKit.Cyl(right, "Sleeve", new Vector3(0f, 0f, -0.3f), 0.064f, 0.75f, sleeve, false, new Vector3(90f, 0f, 0f));
            BuildFist(right, skin, 1f);
            var carriedTank = BuildCarriedTank(right, out var carriedLiquid);

            var left = BlockoutKit.Group(vm, "LeftHand", new Vector3(-0.3f, -0.34f, 0.5f));
            left.localEulerAngles = new Vector3(-6.9f, -5.7f, 0f);
            BlockoutKit.Cyl(left, "Sleeve", new Vector3(0f, 0f, -0.3f), 0.064f, 0.75f, sleeve, false, new Vector3(90f, 0f, 0f));
            BuildFist(left, skin, -1f);
            BlockoutKit.Cyl(left, "Armband", new Vector3(0f, 0f, -0.1f), 0.066f, 0.05f, LabMaterials.PropRedBright, false, new Vector3(90f, 0f, 0f));

            // Physisches Checkboard (Klemmbrett) für TAB (D177)
            BuildClipboard(vm);

            var cuffs = BuildCuffs(vm, right, left);

            // Hände werfen und empfangen keine Schatten, damit sie nicht flackern
            foreach (var r in vm.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var hands = vm.gameObject.AddComponent<ViewModelHands>();
            Set(hands, "controller", fps);
            Set(hands, "interaction", interaction);
            Set(hands, "rightHand", right);
            Set(hands, "leftHand", left);
            Set(hands, "carriedTank", carriedTank);
            Set(hands, "carriedLiquid", carriedLiquid);
            hands.SetupCuffs(cuffs);
        }

        /// <summary>Handschellen (D229): Schelle an jedem Handgelenk und Kette dazwischen, anfangs aus.</summary>
        public static GameObject[] BuildCuffs(Transform vm, Transform right, Transform left)
        {
            var steel = BlockoutKit.Mat("LD_CuffSteel", LabMaterials.Hex("#B9BEC4"), 0.6f, 0.65f);
            var parts = new GameObject[3];
            for (int i = 0; i < 2; i++)
            {
                var g = BlockoutKit.Group(i == 0 ? right : left, "Cuff", new Vector3(0f, 0f, 0.02f));
                LookDevKit.Obj(g, "Ring", LookDevKit.Ring(0.066f, 0.08f, 0.035f), Vector3.zero, steel, new Vector3(90f, 0f, 0f), false, false);
                BlockoutKit.Box(g, "Lock", new Vector3(0f, 0.082f, 0f), new Vector3(0.045f, 0.025f, 0.04f), steel, false);
                parts[i] = g.gameObject;
            }
            // Kette zwischen den Handgelenken in der gefesselten Haltung
            var chain = BlockoutKit.Group(vm, "CuffChain", new Vector3(0f, -0.13f, 0.51f));
            for (int i = 0; i < 5; i++)
            {
                float u = (i - 2) / 2f;
                LookDevKit.Obj(chain, "Link_" + i, LookDevKit.Ring(0.011f, 0.018f, 0.007f), new Vector3(u * 0.075f, -0.018f * (1f - u * u), 0f), steel,
                    new Vector3(i % 2 == 0 ? 90f : 0f, 0f, 0f), false, false);
            }
            parts[2] = chain.gameObject;
            foreach (var p in parts)
            {
                foreach (var c in p.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r in p.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                p.SetActive(false);
            }
            return parts;
        }

        /// <summary>Einfache Blockout-Faust (D170): Handballen, eingerollte Finger und angelegter Daumen. side = +1 rechts, -1 links.</summary>
        static void BuildFist(Transform parent, Material skin, float side)
        {
            var fist = BlockoutKit.Group(parent, "Fist", new Vector3(0f, 0.005f, 0.1f));
            // Handrücken / Handfläche
            BlockoutKit.Box(fist, "Palm", new Vector3(0f, 0f, 0.01f), new Vector3(0.095f, 0.085f, 0.105f), skin, false);
            // Eingerollte Finger (4 einfache Segmente leicht nach unten/hinten gebogen)
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.033f + i * 0.022f) * side;
                BlockoutKit.Box(fist, "Finger_" + i, new Vector3(x, -0.012f, 0.072f), new Vector3(0.019f, 0.068f, 0.042f), skin, false, new Vector3(22f, 0f, 0f));
                BlockoutKit.Box(fist, "Knuckle_" + i, new Vector3(x, 0.03f, 0.064f), new Vector3(0.018f, 0.024f, 0.024f), skin, false);
            }
            // Angelegter Daumen an der Innenseite
            BlockoutKit.Box(fist, "ThumbBase", new Vector3(-0.052f * side, 0.012f, 0.032f), new Vector3(0.032f, 0.038f, 0.068f), skin, false, new Vector3(-8f, 18f * side, 0f));
            BlockoutKit.Box(fist, "ThumbTip", new Vector3(-0.032f * side, 0.018f, 0.078f), new Vector3(0.042f, 0.03f, 0.03f), skin, false, new Vector3(0f, -15f * side, 0f));
        }

        /// <summary>Kompakter Serum-Tank in der rechten Hand (sichtbar, wenn ein belegter Inventar-Slot aktiv ist, D177).</summary>
        static GameObject BuildCarriedTank(Transform rightHand, out Renderer liquidRenderer)
        {
            var g = BlockoutKit.Group(rightHand, "CarriedTank", new Vector3(-0.02f, 0.06f, 0.16f));
            g.localEulerAngles = new Vector3(12f, 0f, -10f);
            BlockoutKit.Cyl(g, "Base", new Vector3(0f, -0.07f, 0f), 0.052f, 0.028f, LookDevMaterials.SteelDark, false);
            var liq = BlockoutKit.Cyl(g, "Liquid", new Vector3(0f, 0f, 0f), 0.044f, 0.12f, LabMaterials.LiquidA, false);
            BlockoutKit.Cyl(g, "Glass", new Vector3(0f, 0f, 0f), 0.05f, 0.135f, LookDevMaterials.GlassTank, false);
            BlockoutKit.Cyl(g, "Cap", new Vector3(0f, 0.075f, 0f), 0.054f, 0.028f, LookDevMaterials.Brass, false);
            liquidRenderer = liq.GetComponent<Renderer>();
            g.gameObject.SetActive(false);
            return g.gameObject;
        }

        /// <summary>Physisches Checkboard (Klemmbrett) mit 3D-Text für TAB (D177).</summary>
        public static void BuildClipboard(Transform vm)
        {
            var board = BlockoutKit.Group(vm, "Clipboard", new Vector3(-0.14f, -0.06f, 0.44f));
            BlockoutKit.Box(board, "Wood", Vector3.zero, new Vector3(0.24f, 0.31f, 0.012f), LookDevMaterials.Wood, false);
            BlockoutKit.Box(board, "Paper", new Vector3(0f, -0.008f, -0.008f), new Vector3(0.21f, 0.27f, 0.004f), LookDevMaterials.CreamPlate, false);
            BlockoutKit.Box(board, "Clip", new Vector3(0f, 0.135f, -0.014f), new Vector3(0.085f, 0.028f, 0.014f), LookDevMaterials.Brass, false);

            TMPro.TextMeshPro MakeText(string name, Vector3 pos, Vector2 size, float fontSize, Color col, TMPro.TextAlignmentOptions align)
            {
                var go = new GameObject(name);
                go.transform.SetParent(board, false);
                go.transform.localPosition = pos;
                var t = go.AddComponent<TMPro.TextMeshPro>();
                t.font = UiFonts.For(name);
                UiFonts.Fit3D(t, fontSize);
                t.color = col;
                t.alignment = align;
                t.textWrappingMode = TMPro.TextWrappingModes.Normal;
                t.rectTransform.sizeDelta = size;
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                return t;
            }

            var header = MakeText("Header", new Vector3(0f, 0.095f, -0.012f), new Vector2(0.19f, 0.04f), 0.22f, new Color(0.62f, 0.1f, 0.08f), TMPro.TextAlignmentOptions.Center);
            var body = MakeText("Body", new Vector3(0f, -0.025f, -0.012f), new Vector2(0.19f, 0.19f), 0.165f, new Color(0.1f, 0.09f, 0.08f), TMPro.TextAlignmentOptions.TopLeft);
            header.text = "PLAN 1/5";
            body.text = "[ ] MILCH: 0 / 300 t";

            vm.gameObject.AddComponent<ClipboardView>().Setup(board, header, body);
        }

        /// <summary>Privates Serialisierungsfeld setzen.</summary>
        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
