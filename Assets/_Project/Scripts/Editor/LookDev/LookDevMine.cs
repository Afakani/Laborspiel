using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Kulisse der Mine in Sibirien (D229, neu in D263), weit unter der Halle und nur am Spielende an. Draußen: Nachtwald an
    /// einem Berg, ein Matschweg zur Metalltür bei z = 0 mit zwei Stasi-Männern, Augen zwischen den Bäumen. Drinnen: MineInterior.
    /// </summary>
    public static class LookDevMine
    {
        static readonly Vector3 Origin = new Vector3(0f, -150f, 0f);
        const float StartZ = -14.5f, GateZ = -0.7f, DoorZ = -1.2f;
        const int VolumeLayer = 4;

        [MenuItem("Plan erfüllt/Labor: Sibirien neu bauen")]
        public static void Patch()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Json/Texte_de.json");
            BlockoutKit.Begin(new TextDatabase(json.text, cfg.anger.tiers));
            LabMaterials.Init();
            LookDevKit.Begin();
            LookDevMaterials.Init();
            var old = Object.FindAnyObjectByType<ArrestEscort>(FindObjectsInactive.Include);
            var systems = old.transform.parent;
            SiberiaBuilder.Build(systems, cfg);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(systems.gameObject.scene);
        }

        public static MineCinematic Build(Transform parent, CinemaOverlay overlay)
        {
            var root = BlockoutKit.Group(parent, "Mine", Origin);
            var set = root.gameObject.AddComponent<MineSet>();
            Forest(root, set);
            MineInterior.Build(root, set);

            var camGo = new GameObject("MineCam");
            camGo.transform.SetParent(root, false);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 10f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 90f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.enabled = false;
            var extra = camGo.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = true;
            extra.volumeLayerMask = 1 << VolumeLayer;
            Mood(root);

            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var s in root.GetComponentsInChildren<StationSign>(true)) Object.DestroyImmediate(s);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            // Das gespeicherte Licht der Halle hat hier unten nichts zu suchen
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            var mine = root.gameObject.AddComponent<MineCinematic>();
            mine.Setup(set, cam, overlay);
            return mine;
        }

        /// <summary>Eigene kalte Farbstimmung; auf einer eigenen Ebene, damit sich Halle und Mine nicht mischen.</summary>
        static void Mood(Transform root)
        {
            var profile = LabLightingSetup.Profile("Assets/_Project/Art/VFX/Lab_Mine.asset");
            LabLightingSetup.Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = LabLightingSetup.Add<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.3f);
            bloom.scatter.Override(0.72f);
            var vig = LabLightingSetup.Add<Vignette>(profile);
            vig.intensity.Override(0.46f);
            vig.smoothness.Override(0.5f);
            var col = LabLightingSetup.Add<ColorAdjustments>(profile);
            col.postExposure.Override(0.55f);
            col.contrast.Override(10f);
            col.saturation.Override(-22f);
            var grain = LabLightingSetup.Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.35f);
            EditorUtility.SetDirty(profile);
            var go = new GameObject("MineVolume") { layer = VolumeLayer };
            go.transform.SetParent(root, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        internal static Light Lamp(Transform p, string name, LightType type, Vector3 pos, string color, float intensity, float range, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = LabMaterials.Hex(color);
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            return l;
        }

        internal static Material Rock => LookDevKit.Pbr("LD_MineRockWet", "concrete_wall_006", new Color(0.62f, 0.64f, 0.7f), 2.4f, 1.2f, 1.6f);
        internal static Material Timber => LookDevKit.Pbr("LD_MineTimber", "old_planks_02", new Color(0.42f, 0.36f, 0.3f), 1.1f, 0.6f, 1.3f);

        static void Forest(Transform root, MineSet set)
        {
            var g = BlockoutKit.Group(root, "Forest", Vector3.zero);
            var snow = BlockoutKit.Mat("LD_MineSnow", LabMaterials.Hex("#8793A6"), 0f, 0.2f);
            var bark = BlockoutKit.Mat("LD_MineBark", LabMaterials.Hex("#2A2622"), 0f, 0.05f);
            var needle = BlockoutKit.Mat("LD_MineNeedle", LabMaterials.Hex("#1C2A26"), 0f, 0.05f);
            bark.enableInstancing = needle.enableInstancing = true;
            var rock = Rock;
            var timber = Timber;
            var iron = BlockoutKit.Mat("LD_MineIron", LabMaterials.Hex("#4A4340"), 0.5f, 0.4f);

            LookDevKit.Obj(g, "Ground", MineMeshes.Ground(out var mudMesh), Vector3.zero, snow, null, false);
            LookDevKit.Obj(g, "Mud", mudMesh, Vector3.zero, BlockoutKit.Mat("LD_MineMud", LabMaterials.Hex("#8C5C36"), 0f, 0.6f), null, false);
            MineMeshes.Mountain(out var rockMesh, out var snowMesh);
            LookDevKit.Obj(g, "Mountain", rockMesh, Vector3.zero, rock, null, false);
            LookDevKit.Obj(g, "MountainSnow", snowMesh, Vector3.zero, snow, null, false);

            // Wald: dicht am Pfad die toten Bäume, dahinter Tannen; auch im Rücken geschlossen
            var spruces = new[] { MineMeshes.Spruce(0), MineMeshes.Spruce(1), MineMeshes.Spruce(2) };
            var dead = new[] { MineMeshes.DeadTree(0), MineMeshes.DeadTree(1), MineMeshes.DeadTree(2) };
            var rng = new System.Random(17);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var placed = new List<Vector2>();
            for (int tries = 0; tries < 4000 && placed.Count < 170; tries++)
            {
                var p = new Vector2(R(-26f, 26f), R(-46f, -2.5f));
                float ax = Mathf.Abs(p.x);
                float side = Mathf.Abs(p.x - MineMeshes.PathX(p.y));
                if (side < (p.y < StartZ ? 3.6f : 2.8f) || p.y > -4f - ax * ax * 0.012f) continue;
                // Blick vom Ende des Schwenks auf Weg und Schacht frei halten
                if (p.y < -5f && Mathf.Abs(p.x - Mathf.Lerp(0f, -5f, Mathf.InverseLerp(-4f, -30f, p.y))) < 3.6f) continue;
                if (placed.Exists(q => (q - p).sqrMagnitude < 4.4f)) continue;
                placed.Add(p);
                bool bare = side < 4.5f ? rng.NextDouble() < 0.6 : rng.NextDouble() < 0.18;
                var tree = LookDevKit.Obj(g, "Tree", bare ? dead[rng.Next(3)] : spruces[rng.Next(3)], new Vector3(p.x, MineMeshes.GroundHeight(p.x, p.y) - 0.1f, p.y),
                    bare ? bark : needle, new Vector3(R(-4f, 4f), R(0f, 360f), R(-4f, 4f)), false);
                tree.transform.localScale = Vector3.one * R(0.8f, 1.35f);
            }

            Portal(g, timber, iron, snow);
            // Mond hinter Wolken: nur Kanten; dazu ein Hauch Licht um den Spieler
            var moon = Lamp(g, "Moon", LightType.Directional, Vector3.up * 20f, "#8FAEE6", 1.1f, 0f, true);
            moon.transform.localEulerAngles = new Vector3(38f, 62f, 0f);

            var gateLamp = BlockoutKit.Group(g, "GateLamp", new Vector3(0f, 2.68f, -2.5f));
            LookDevKit.Cyl(gateLamp, "Cord", new Vector3(0f, -0.12f, 0f), 0.01f, 0.24f, iron, null, false, 6);
            LookDevKit.Cyl(gateLamp, "Shade", new Vector3(0f, -0.26f, 0f), 0.15f, 0.05f, iron, null, false, 16);
            BlockoutKit.Sphere(gateLamp, "Bulb", new Vector3(0f, -0.32f, 0f), 0.045f, BlockoutKit.Emissive("LD_MineBulb", LabMaterials.Hex("#FF9A4A"), 2.5f, false), false);
            Lamp(gateLamp, "Light", LightType.Point, new Vector3(0f, -0.4f, 0f), "#FF9A55", 4.5f, 9f, true);

            // Zwei Wachen links und rechts der Tür, Blick den Weg hinunter; die rechte öffnet
            var guards = new[]
            {
                LookDevStasi.Build(g, "Guard0", new Vector3(2.4f, 0f, -2.9f), out _, out _, false, true),
                LookDevStasi.Build(g, "Guard1", new Vector3(-2.15f, 0f, -2.7f), out _, out _, false, true)
            };
            foreach (var m in guards)
            {
                m.localScale = Vector3.one * 1.25f;
                m.localEulerAngles = new Vector3(0f, 180f, 0f);
            }

            var eyes = Eyes(g, rng);
            set.SetupForest(g.gameObject, Snowfall(g), eyes, guards, Door(g, iron), gateLamp, StartZ, GateZ, DoorZ);
            g.gameObject.SetActive(false);
        }

        static void Portal(Transform g, Material timber, Material iron, Material snow)
        {
            var p = BlockoutKit.Group(g, "Portal", Vector3.zero);
            // Das Gegenstück zum weißen Rolltor: ein Loch ohne Boden und Ende
            var black = BlockoutKit.Emissive("LD_MineVoid", Color.black, 0f, false);
            black.SetFloat("_SpecularHighlights", 0f);
            LookDevKit.Box(p, "Void", new Vector3(0f, 1.4f, 0.3f), new Vector3(3.1f, 3f, 0.05f), black, null, false);
            // Neben der Tür darf kein Spalt bleiben
            foreach (float s in new[] { -1f, 1f }) LookDevKit.Box(p, "VoidSide", new Vector3(s * 1.33f, 1.4f, -0.45f), new Vector3(0.1f, 2.9f, 1.4f), black, null, false);
            LookDevKit.Box(p, "VoidTop", new Vector3(0f, 2.74f, -0.45f), new Vector3(2.9f, 0.1f, 1.4f), black, null, false);
            for (int i = 0; i < 3; i++)
            {
                float z = -2.3f + i * 0.85f, lean = (i - 1) * 2.5f;
                foreach (float x in new[] { -1.45f, 1.45f })
                    LookDevKit.Box(p, "Post", new Vector3(x, 1.35f, z), new Vector3(0.3f, 2.8f, 0.3f), timber, new Vector3(lean, 0f, -x * 2.4f), false);
                LookDevKit.Box(p, "Lintel", new Vector3(0f, 2.9f, z), new Vector3(3.6f, 0.32f, 0.32f), timber, new Vector3(0f, lean, lean * 0.8f), false);
            }
            // Schiefes Abdach aus zwei Lagen Wellblech, vorn hochgebogen
            var tin = BlockoutKit.Mat("LD_MineTin", LabMaterials.Hex("#8E9296"), 0.75f, 0.55f);
            var sheet = MineMeshes.Corrugated(2.3f, 2.5f);
            LookDevKit.Obj(p, "RoofTin", sheet, new Vector3(-0.95f, 3.2f, -1.9f), tin, new Vector3(-9f, 3f, 4f), false);
            LookDevKit.Obj(p, "RoofTin", sheet, new Vector3(0.95f, 3.16f, -2.05f), tin, new Vector3(-12f, -5f, -7f), false);
            BlockoutKit.Sphere(p, "RoofSnow", new Vector3(-0.5f, 3.32f, -1.2f), 0.5f, snow, false).transform.localScale = new Vector3(2.4f, 0.35f, 1.3f);
            for (int i = 0; i < 13; i++)
            {
                float len = 0.25f + 0.5f * ((i * 7) % 5) / 4f;
                LookDevKit.Obj(p, "Icicle", LookDevKit.Lathe("MineIcicle", new[] { new Vector2(0.002f, -1f), new Vector2(0.03f, -0.4f), new Vector2(0.05f, 0f) }, 7), new Vector3(-1.6f + i * 0.265f, 2.78f, -2.5f), snow, null, false)
                    .transform.localScale = new Vector3(0.9f, len, 0.9f);
            }
            LookDevKit.Box(p, "SignBoard", new Vector3(0.1f, 3.78f, -2.75f), new Vector3(3.1f, 0.5f, 0.06f), timber, new Vector3(0f, 0f, -4f), false);
            LookDevKit.Label(p, "Text", "ui.signs.mineName", new Vector3(0.1f, 3.78f, -2.79f), 1.9f, LabMaterials.Hex("#8E8672"), new Vector3(0f, 0f, -4f));
        }

        /// <summary>Schwere Metalltür mit Sehschlitz und Riegel; Drehpunkt rechts, geht nach außen auf.</summary>
        static Transform Door(Transform g, Material iron)
        {
            var steel = LookDevKit.Pbr("LD_MineDoor", "painted_metal_shutter", new Color(0.3f, 0.29f, 0.28f), 1.4f, 0.9f);
            var black = BlockoutKit.Mat("LD_MineDark", LabMaterials.Hex("#020202"), 0f, 0f);
            const float w = 2.55f, h = 2.62f;
            var d = BlockoutKit.Group(g, "Door", new Vector3(w * 0.5f, 0f, DoorZ));
            LookDevKit.Box(d, "Leaf", new Vector3(-w * 0.5f, h * 0.5f + 0.03f, 0f), new Vector3(w, h, 0.09f), steel, null, false);
            foreach (float y in new[] { 0.35f, 1.3f, 2.3f })
                LookDevKit.Box(d, "Brace", new Vector3(-w * 0.5f, y, -0.06f), new Vector3(w * 0.97f, 0.13f, 0.04f), iron, null, false);
            foreach (float x in new[] { 0.07f, w - 0.07f })
                LookDevKit.Box(d, "Edge", new Vector3(-x, h * 0.5f, -0.06f), new Vector3(0.11f, h * 0.97f, 0.035f), iron, null, false);
            for (int i = 0; i < 7; i++)
                foreach (float y in new[] { 0.35f, 1.3f, 2.3f })
                    BlockoutKit.Sphere(d, "Rivet", new Vector3(-0.2f - i * (w - 0.4f) / 6f, y, -0.085f), 0.022f, iron, false);
            LookDevKit.Box(d, "Slit", new Vector3(-w * 0.5f, 1.8f, -0.05f), new Vector3(0.5f, 0.13f, 0.02f), black, null, false);
            for (int i = 0; i < 4; i++) LookDevKit.Cyl(d, "Bar", new Vector3(-w * 0.5f - 0.18f + i * 0.12f, 1.8f, -0.065f), 0.011f, 0.16f, iron, null, false, 6);
            LookDevKit.Box(d, "Bolt", new Vector3(-w + 0.35f, 1.1f, -0.1f), new Vector3(0.75f, 0.09f, 0.07f), iron, null, false);
            LookDevKit.Cyl(d, "Handle", new Vector3(-w + 0.3f, 1.1f, -0.17f), 0.02f, 0.24f, iron, null, false, 8);
            return d;
        }

        static NightEyes Eyes(Transform g, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var holder = BlockoutKit.Group(g, "Eyes", Vector3.zero);
            var amber = BlockoutKit.Emissive("LD_NightEyeAmber", LabMaterials.Hex("#E8B04A"), 1.6f, false);
            const int count = 6;
            var pairs = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                // Immer etwas vor dem Spieler, wenn sie aufgehen; Tiere, also dicht über dem Boden
                float z = Mathf.Lerp(StartZ + 5f, -3.5f, i / (count - 1f)), x = (i % 2 == 0 ? -1f : 1f) * R(4.6f, 7.5f);
                float y = MineMeshes.GroundHeight(x, z) + R(0.5f, 1f);
                var p = pairs[i] = BlockoutKit.Group(holder, "Pair" + i, new Vector3(x, y, z));
                const float gap = 0.1f, size = 0.06f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var e = BlockoutKit.Sphere(p, "Eye", new Vector3(s * gap, 0f, 0f), 0.5f, amber, false);
                    e.transform.localScale = new Vector3(size, size * 0.72f, size * 0.4f);
                    e.transform.localEulerAngles = new Vector3(0f, 0f, s * 16f);
                    e.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            var eyes = holder.gameObject.AddComponent<NightEyes>();
            eyes.Setup(pairs);
            return eyes;
        }

        static ParticleSystem Snowfall(Transform g)
        {
            var mat = LookDevKit.Additive("LD_MineFlake", "SoftDot.png", new Color(0.3f, 0.35f, 0.44f, 0.7f), false);
            var ps = LookDevChamberFx.Emitter(g, "Snowfall", new Vector3(0f, 8f, -14f), mat, Color.white,
                6f, 9f, 0.3f, 0.8f, 0.02f, 0.06f, 0.02f, ParticleSystemShapeType.Box, new Vector3(22f, 34f, 1f), 1f);
            var main = ps.main;
            main.maxParticles = 1500;
            main.useUnscaledTime = true;
            var em = ps.emission;
            em.rateOverTime = 170f;
            var wind = ps.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(-0.9f, -0.2f);
            wind.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.6f);
            wind.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            return ps;
        }
    }
}
