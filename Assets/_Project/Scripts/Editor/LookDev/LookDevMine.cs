using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Kulisse der Mine in Sibirien (D229), weit unter der Halle und nur in der Zwischensequenz an: verschneiter Berg mit
    /// Stolleneingang, Gleis und Lore, Kohlehaufen, Plan-Tafel, Wegweiser und der Vorgänger als Schneemann.
    /// Der Stollen liegt bei z = 0, die Kamera kommt von -Z.
    /// </summary>
    public static class LookDevMine
    {
        static readonly Vector3 Origin = new Vector3(0f, -150f, 0f);

        static Material snow, rock, coal, wood, iron, plate, dark, fur;

        public static MineCinematic Build(Transform parent, Material snowflake, CinemaOverlay overlay)
        {
            snow = BlockoutKit.Mat("LD_MineSnow", LabMaterials.Hex("#C9D6E4"), 0f, 0.25f);
            rock = BlockoutKit.Mat("LD_MineRock", LabMaterials.Hex("#3A3B40"), 0f, 0.15f);
            coal = BlockoutKit.Mat("LD_MineCoal", LabMaterials.Hex("#111114"), 0.1f, 0.6f);
            wood = BlockoutKit.Mat("LD_MineWood", LabMaterials.Hex("#5A4632"), 0f, 0.1f);
            iron = BlockoutKit.Mat("LD_MineIron", LabMaterials.Hex("#5B4A42"), 0.5f, 0.3f);
            plate = BlockoutKit.Mat("LD_StasiSign", LabMaterials.Hex("#EDE3C8"), 0f, 0.3f);
            dark = BlockoutKit.Mat("LD_GateDark", LabMaterials.Hex("#0B0C0E"), 0f, 0.1f);
            fur = BlockoutKit.Mat("LD_MineFur", LabMaterials.Hex("#4A372A"), 0f, 0.05f);

            var root = BlockoutKit.Group(parent, "Mine", Origin);
            var set = BlockoutKit.Group(root, "Set", Vector3.zero);
            Terrain(set);
            Entrance(set);
            Rails(set);
            CoalPile(set);
            Signs(set);
            Snowman(set, new Vector3(-2.9f, 0f, -4.4f));
            var miner = Miner(set, new Vector3(2.0f, 0f, -3.3f), out var arms);

            var guard0 = LookDevStasi.Build(set, "Guard0", new Vector3(-1.95f, 0f, -1.9f), out _, out _, true);
            guard0.localEulerAngles = new Vector3(0f, 172f, 0f);
            var guard1 = LookDevStasi.Build(set, "Guard1", new Vector3(5.3f, 0f, -3.6f), out _, out _, false);
            guard1.localEulerAngles = new Vector3(0f, -105f, 0f);

            Lights(set);

            var flakes = LookDevChamberFx.Emitter(set, "Snowfall", new Vector3(3f, 7f, -7f), snowflake, Color.white,
                3.5f, 5f, 0.5f, 1.2f, 0.03f, 0.09f, 0.06f, ParticleSystemShapeType.Box, new Vector3(22f, 18f, 1f), 1f);
            var main = flakes.main;
            main.maxParticles = 1500;
            main.useUnscaledTime = true;
            var wind = flakes.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(-3.2f, -1.6f);
            wind.y = new ParticleSystem.MinMaxCurve(-1.6f, -0.9f);
            wind.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

            var chips = LookDevChamberFx.Emitter(set, "CoalChips", new Vector3(3.0f, 0.9f, -3.2f), coal, Color.white,
                0.4f, 0.8f, 1.5f, 3f, 0.03f, 0.08f, 1f, ParticleSystemShapeType.Sphere, new Vector3(0.12f, 0f, 0f), 1f);
            var chipMain = chips.main;
            chipMain.useUnscaledTime = true;
            var chipR = chips.GetComponent<ParticleSystemRenderer>();
            chipR.renderMode = ParticleSystemRenderMode.Mesh;
            chipR.mesh = LookDevKit.Box(Vector3.one);

            var camGo = new GameObject("MineCam");
            camGo.transform.SetParent(root, false);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 10f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.enabled = false;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            foreach (var c in set.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var s in set.GetComponentsInChildren<StationSign>(true)) Object.DestroyImmediate(s);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            set.gameObject.SetActive(false);

            var mine = root.gameObject.AddComponent<MineCinematic>();
            mine.Setup(set.gameObject, cam, miner, arms, flakes, chips, overlay);
            return mine;
        }

        static Transform Ball(Transform p, string name, Vector3 pos, Vector3 size, Material mat, Vector3? euler = null)
        {
            var g = BlockoutKit.Sphere(p, name, pos, 0.5f, mat, false).transform;
            g.localScale = size;
            if (euler.HasValue) g.localEulerAngles = euler.Value;
            return g;
        }

        static void Terrain(Transform set)
        {
            var g = BlockoutKit.Group(set, "Terrain", Vector3.zero);
            LookDevKit.Box(g, "Ground", new Vector3(0f, -0.1f, -5f), new Vector3(90f, 0.2f, 90f), snow, null, false);
            // Berg: Felskugeln, darüber etwas höher und weiter hinten dieselbe Form als Schneekappe
            foreach (var h in new[] { new Vector4(0f, 0f, 9.6f, 18f), new Vector4(-10f, -1f, 9f, 17f), new Vector4(10f, -1f, 9.5f, 17f), new Vector4(-4f, 2f, 17f, 26f), new Vector4(19f, -2f, 13f, 20f), new Vector4(-20f, -2f, 13f, 20f) })
            {
                var size = new Vector3(h.w, h.w * 0.95f, h.w);
                Ball(g, "Rock", new Vector3(h.x, h.y, h.z), size, rock);
                Ball(g, "Snowcap", new Vector3(h.x, h.y + 0.6f, h.z + 0.7f), size, snow);
            }
            var rng = new System.Random(5);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, w = R(1.6f, 4.5f);
                Ball(g, "Drift", new Vector3(side * R(5.5f, 14f), -0.1f, R(-16f, 0f)), new Vector3(w, w * R(0.2f, 0.42f), w * R(0.7f, 1.2f)), snow);
            }
        }

        static void Entrance(Transform set)
        {
            var g = BlockoutKit.Group(set, "Entrance", Vector3.zero);
            LookDevKit.Box(g, "Hole", new Vector3(0f, 1.35f, 0.55f), new Vector3(2.7f, 2.7f, 0.9f), dark, null, false);
            for (int i = 0; i < 3; i++)
            {
                float z = -1.5f + i * 0.75f;
                foreach (float x in new[] { -1.45f, 1.45f })
                    LookDevKit.Box(g, "Post", new Vector3(x, 1.4f, z), new Vector3(0.28f, 2.8f, 0.28f), wood, new Vector3(0f, 0f, -x * 2f), false);
                LookDevKit.Box(g, "Lintel", new Vector3(0f, 2.86f, z), new Vector3(3.5f, 0.3f, 0.3f), wood, null, false);
            }
            foreach (float x in new[] { -1.5f, 1.5f })
                LookDevKit.Box(g, "Wall", new Vector3(x, 1.4f, -0.5f), new Vector3(0.1f, 2.8f, 1.9f), wood, null, false);
            LookDevKit.Box(g, "Roof", new Vector3(0f, 3.05f, -0.6f), new Vector3(3.8f, 0.1f, 2.3f), wood, null, false);
            Ball(g, "RoofSnow", new Vector3(0f, 3.1f, -0.6f), new Vector3(3.9f, 0.55f, 2.4f), snow);
            // Eiszapfen am Vordach
            for (int i = 0; i < 9; i++)
                Ball(g, "Icicle", new Vector3(-1.6f + i * 0.4f, 2.95f, -1.72f), new Vector3(0.05f, 0.25f + 0.22f * ((i * 7) % 4) / 3f, 0.05f), snow);
            LookDevKit.Box(g, "SignBoard", new Vector3(0f, 3.72f, -1.7f), new Vector3(3.5f, 0.62f, 0.06f), wood, null, false);
            Text(g, "ui.signs.mineName", new Vector3(0f, 3.72f, -1.74f), 2.4f, "#EDE3C8");
        }

        static void Rails(Transform set)
        {
            var g = BlockoutKit.Group(set, "Rails", Vector3.zero);
            foreach (float x in new[] { -0.45f, 0.45f })
                LookDevKit.Box(g, "Rail", new Vector3(x, 0.09f, -8.5f), new Vector3(0.07f, 0.1f, 18f), iron, null, false);
            for (int i = 0; i < 22; i++)
                LookDevKit.Box(g, "Sleeper", new Vector3(0f, 0.02f, -17f + i * 0.8f), new Vector3(1.5f, 0.07f, 0.2f), wood, null, false);

            var cart = BlockoutKit.Group(set, "Cart", new Vector3(0f, 0f, -2.7f));
            LookDevKit.Box(cart, "Floor", new Vector3(0f, 0.42f, 0f), new Vector3(1.05f, 0.08f, 1.4f), iron, null, false);
            foreach (float s in new[] { -1f, 1f })
            {
                LookDevKit.Box(cart, "Side", new Vector3(s * 0.55f, 0.75f, 0f), new Vector3(0.06f, 0.62f, 1.4f), iron, new Vector3(0f, 0f, -s * 8f), false);
                LookDevKit.Box(cart, "End", new Vector3(0f, 0.75f, s * 0.7f), new Vector3(1.12f, 0.62f, 0.06f), iron, null, false);
                foreach (float z in new[] { -0.45f, 0.45f })
                    LookDevKit.Cyl(cart, "Wheel", new Vector3(s * 0.47f, 0.27f, z), 0.17f, 0.08f, dark, new Vector3(0f, 0f, 90f), false, 16);
            }
            // Drei Brocken: die drei Tonnen vom Plan-Schild
            for (int i = 0; i < 3; i++) Lump(cart, new Vector3(-0.28f + i * 0.28f, 1.0f, -0.1f + 0.15f * (i % 2)), 0.36f, i * 37f);
        }

        static void Lump(Transform p, Vector3 pos, float size, float turn) =>
            LookDevKit.Box(p, "Lump", pos, Vector3.one, coal, new Vector3(turn, turn * 1.7f, turn * 0.6f), false).transform.localScale = new Vector3(size, size * 0.8f, size * 0.9f);

        static void CoalPile(Transform set)
        {
            var g = BlockoutKit.Group(set, "CoalPile", new Vector3(3.6f, 0f, -2.9f));
            Ball(g, "Core", new Vector3(0f, 0f, 0f), new Vector3(2.2f, 1.7f, 2.0f), coal);
            var rng = new System.Random(9);
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, k = (float)rng.NextDouble();
                float r = Mathf.Lerp(0.15f, 1.3f, k), y = 0.9f * (1f - k * k * 0.95f);
                Lump(g, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.9f), 0.2f + 0.24f * (float)rng.NextDouble(), i * 53f);
            }
        }

        static void Text(Transform p, string key, Vector3 pos, float size, string color) =>
            LookDevKit.Label(p, "Text", key, pos, size, LabMaterials.Hex(color), Vector3.zero);

        static void Signs(Transform set)
        {
            // Plan-Tafel hinter dem Kohlehaufen
            var plan = BlockoutKit.Group(set, "PlanBoard", new Vector3(4.1f, 0f, -1.1f));
            foreach (float x in new[] { -0.9f, 0.9f })
                LookDevKit.Box(plan, "Post", new Vector3(x, 1.2f, 0.06f), new Vector3(0.12f, 2.4f, 0.12f), wood, null, false);
            LookDevKit.Box(plan, "Board", new Vector3(0f, 2.15f, 0f), new Vector3(2.3f, 1.3f, 0.06f), plate, null, false);
            Text(plan, "ui.signs.minePlan", new Vector3(0f, 2.52f, -0.04f), 2.4f, "#2A2119");
            Text(plan, "ui.signs.mineActual", new Vector3(0f, 2.15f, -0.04f), 2.4f, "#A01A14");
            Text(plan, "ui.signs.mineTrend", new Vector3(0f, 1.78f, -0.04f), 1.7f, "#2A2119");
            Ball(plan, "Snow", new Vector3(0f, 2.82f, 0f), new Vector3(2.4f, 0.12f, 0.2f), snow);

            // Wegweiser am Gleis
            var post = BlockoutKit.Group(set, "Signpost", new Vector3(-2.5f, 0f, -7.4f));
            post.localEulerAngles = new Vector3(0f, -14f, 0f);
            LookDevKit.Box(post, "Pole", new Vector3(0f, 1.2f, 0.05f), new Vector3(0.12f, 2.4f, 0.12f), wood, null, false);
            LookDevKit.Box(post, "Board0", new Vector3(0f, 2.05f, -0.03f), new Vector3(2.1f, 0.36f, 0.05f), plate, new Vector3(0f, 0f, 2.5f), false);
            LookDevKit.Label(post, "Text", "ui.signs.mineTicket", new Vector3(0f, 2.05f, -0.065f), 1.15f, LabMaterials.Hex("#A01A14"), new Vector3(0f, 0f, 2.5f));
            LookDevKit.Box(post, "Board1", new Vector3(0f, 1.6f, -0.03f), new Vector3(2.0f, 0.36f, 0.05f), plate, new Vector3(0f, 0f, -2f), false);
            LookDevKit.Label(post, "Text", "ui.signs.mineTemp", new Vector3(0f, 1.6f, -0.065f), 1.15f, LabMaterials.Hex("#2A2119"), new Vector3(0f, 0f, -2f));
            Ball(post, "Snow", new Vector3(0f, 2.42f, 0.05f), new Vector3(0.3f, 0.2f, 0.3f), snow);
        }

        /// <summary>Uschanka: Kappe, Stirnfell, Ohrenklappen und roter Stern.</summary>
        static void Ushanka(Transform head, float y, float r)
        {
            var g = BlockoutKit.Group(head, "Ushanka", new Vector3(0f, y, 0f));
            LookDevKit.Cyl(g, "Cap", new Vector3(0f, 0.05f, 0f), r * 1.02f, r * 0.9f, fur, null, false, 20);
            LookDevKit.Box(g, "Front", new Vector3(0f, 0.03f, r * 0.95f), new Vector3(r * 1.5f, r * 0.75f, 0.05f), fur, new Vector3(-8f, 0f, 0f), false);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Box(g, "Flap", new Vector3(s * r * 1.02f, -r * 0.75f, 0f), new Vector3(0.05f, r * 1.4f, r * 1.0f), fur, new Vector3(0f, 0f, s * 8f), false);
            foreach (float roll in new[] { 0f, 45f })
                LookDevKit.Box(g, "Star", new Vector3(0f, 0.04f, r * 0.95f + 0.03f), Vector3.one * r * 0.34f, LabMaterials.PropRedBright, new Vector3(0f, 0f, roll), false);
        }

        static void Snowman(Transform set, Vector3 pos)
        {
            var g = BlockoutKit.Group(set, "Predecessor", pos);
            g.localEulerAngles = new Vector3(0f, 160f, 0f);
            Ball(g, "Body", new Vector3(0f, 0.42f, 0f), Vector3.one * 1.0f, snow);
            Ball(g, "Chest", new Vector3(0f, 1.08f, 0f), Vector3.one * 0.72f, snow);
            Ball(g, "Head", new Vector3(0f, 1.6f, 0f), Vector3.one * 0.48f, snow);
            foreach (float s in new[] { -1f, 1f })
            {
                Ball(g, "Eye", new Vector3(s * 0.085f, 1.66f, 0.215f), Vector3.one * 0.05f, coal);
                LookDevKit.Cyl(g, "Arm", new Vector3(s * 0.55f, 1.12f, 0f), 0.022f, 0.6f, wood, new Vector3(0f, 0f, s * -62f), false, 8);
            }
            LookDevKit.Cyl(g, "Nose", new Vector3(0f, 1.59f, 0.33f), 0.028f, 0.24f, BlockoutKit.Mat("LD_MineCarrot", LabMaterials.Hex("#C8641E"), 0f, 0.3f), new Vector3(90f, 0f, 0f), false, 8);
            for (int i = 0; i < 5; i++)
                Ball(g, "Mouth", new Vector3(-0.08f + i * 0.04f, 1.49f - 0.012f * Mathf.Abs(i - 2) , 0.2f), Vector3.one * 0.028f, coal);
            Ushanka(g, 1.8f, 0.2f);
            LookDevKit.Box(g, "Board", new Vector3(0f, 1.02f, 0.4f), new Vector3(1.0f, 0.3f, 0.03f), plate, null, false);
            LookDevKit.Label(g, "Text", "ui.signs.minePredecessor", new Vector3(0f, 1.02f, 0.42f), 0.95f, LabMaterials.Hex("#2A2119"), new Vector3(0f, 180f, 0f));
        }

        /// <summary>Der Spieler als Häftling: gestreifter Kittel, Uschanka, Handschellen und Spitzhacke. Blick zum Kohlehaufen.</summary>
        static Transform Miner(Transform set, Vector3 pos, out Transform arms)
        {
            var light = BlockoutKit.Mat("LD_MineStripeA", LabMaterials.Hex("#B9B4A4"), 0f, 0.1f);
            var stripe = BlockoutKit.Mat("LD_MineStripeB", LabMaterials.Hex("#3C4654"), 0f, 0.1f);
            var skin = BlockoutKit.Mat("Skin", LabMaterials.Hex("#F2C9A0"), 0f, 0.35f);
            var steel = BlockoutKit.Mat("LD_CuffSteel", LabMaterials.Hex("#B9BEC4"), 0.6f, 0.65f);
            var g = BlockoutKit.Group(set, "Miner", pos);
            g.localEulerAngles = new Vector3(0f, 80f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                LookDevKit.Cyl(g, "Leg", new Vector3(s * 0.12f, 0.42f, 0f), 0.09f, 0.7f, stripe, null, false, 14);
                LookDevKit.Box(g, "Boot", new Vector3(s * 0.12f, 0.08f, 0.05f), new Vector3(0.17f, 0.16f, 0.32f), dark, null, false);
            }
            for (int i = 0; i < 8; i++)
                LookDevKit.Cyl(g, "Coat" + i, new Vector3(0f, 0.68f + i * 0.09f, 0f), Mathf.Lerp(0.27f, 0.22f, i / 7f), 0.092f, i % 2 == 0 ? light : stripe, null, false, 20);
            var head = BlockoutKit.Group(g, "Head", new Vector3(0f, 1.56f, 0.03f));
            Ball(head, "Skull", Vector3.zero, new Vector3(0.27f, 0.31f, 0.28f), skin);
            Ball(head, "Nose", new Vector3(0f, -0.02f, 0.15f), Vector3.one * 0.06f, LabMaterials.PropRedBright);
            foreach (float s in new[] { -1f, 1f }) Ball(head, "Eye", new Vector3(s * 0.055f, 0.03f, 0.13f), Vector3.one * 0.035f, dark);
            Ushanka(head, 0.12f, 0.15f);

            // Beide Arme an einem Drehpunkt; in Ruhe hängen sie nach unten, der Stiel verlängert sie
            arms = BlockoutKit.Group(g, "Arms", new Vector3(0f, 1.3f, 0.05f));
            foreach (float s in new[] { -1f, 1f })
            {
                LookDevKit.Cyl(arms, "Sleeve", new Vector3(s * 0.14f, -0.24f, 0f), 0.062f, 0.5f, light, new Vector3(0f, 0f, s * -22f), false, 12);
                LookDevKit.Cyl(arms, "Cuff", new Vector3(s * 0.055f, -0.46f, 0f), 0.06f, 0.04f, steel, null, false, 12);
                Ball(arms, "Hand", new Vector3(s * 0.04f, -0.52f, 0f), Vector3.one * 0.12f, skin);
            }
            LookDevKit.Cyl(arms, "Handle", new Vector3(0f, -0.78f, 0f), 0.022f, 0.8f, wood, null, false, 10);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Box(arms, "Pick", new Vector3(0f, -1.13f + 0.045f, s * 0.17f), new Vector3(0.045f, 0.055f, 0.36f), iron, new Vector3(s * -16f, 0f, 0f), false);
            arms.localEulerAngles = new Vector3(-90f, 0f, 0f);
            return g;
        }

        static void Lights(Transform set)
        {
            Light Make(string name, LightType type, Vector3 pos, Vector3 euler, string color, float intensity)
            {
                var go = new GameObject(name);
                go.transform.SetParent(set, false);
                go.transform.localPosition = pos;
                go.transform.localEulerAngles = euler;
                var l = go.AddComponent<Light>();
                l.type = type;
                l.color = LabMaterials.Hex(color);
                l.intensity = intensity;
                l.lightmapBakeType = LightmapBakeType.Realtime;
                return l;
            }
            Make("Moon", LightType.Directional, new Vector3(0f, 10f, 0f), new Vector3(38f, 35f, 0f), "#7FA6FF", 1.9f).shadows = LightShadows.Soft;
            var bulb = BlockoutKit.Emissive("LD_MineBulb", LabMaterials.Hex("#FFC36B"), 4f, false);
            void Lamp(Vector3 p, float range, float intensity)
            {
                Ball(set, "Bulb", p, Vector3.one * 0.13f, bulb);
                LookDevKit.Cyl(set, "Shade", p + Vector3.up * 0.09f, 0.17f, 0.05f, iron, null, false, 16);
                LookDevKit.Box(set, "Arm", p + new Vector3(0f, 0.16f, 0.2f), new Vector3(0.04f, 0.04f, 0.5f), iron, null, false);
                LookDevKit.Cyl(set, "Socket", p + Vector3.up * 0.13f, 0.03f, 0.08f, iron, null, false, 8);
                Make("Lamp", LightType.Point, p + new Vector3(0f, -0.15f, -0.15f), Vector3.zero, "#FFB45C", intensity).range = range;
            }
            Lamp(new Vector3(0f, 2.5f, -1.75f), 8f, 4.5f);
            Lamp(new Vector3(4.1f, 3.05f, -1.45f), 6f, 1.1f);
        }
    }
}
