using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>Mine von innen (D263, D264): das Ende des Stollens und eine Kaverne, in der Zwangsarbeiter unter Aufsicht Kohle hacken.</summary>
    internal static class MineInterior
    {
        const float Length = 34f, From = 25f, CaveZ = 41.5f, CaveRadius = 8.5f;

        public static void Build(Transform root, MineSet set)
        {
            var g = BlockoutKit.Group(root, "Inside", new Vector3(0f, -60f, 0f));
            var rock = LookDevMine.Rock;
            var timber = LookDevMine.Timber;
            var iron = BlockoutKit.Mat("LD_MineIron", LabMaterials.Hex("#4A4340"), 0.5f, 0.4f);
            var coal = BlockoutKit.Mat("LD_MineCoal", LabMaterials.Hex("#0D0E11"), 0.1f, 0.55f);
            var rng = new System.Random(23);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            LookDevKit.Obj(g, "Tunnel", MineMeshes.Tunnel(Length), Vector3.zero, rock, null, false);
            LookDevKit.Obj(g, "Cave", MineMeshes.Cave(CaveRadius), new Vector3(0f, 0f, CaveZ), rock, null, false);
            LookDevKit.Box(g, "CaveFloor", new Vector3(0f, -0.05f, CaveZ), new Vector3(22f, 0.1f, 20f), coal, null, false);

            for (float z = From; z < Length; z += 2.3f)
            {
                float lean = R(-5f, 5f);
                foreach (float x in new[] { -1.25f, 1.25f })
                    LookDevKit.Box(g, "Post", new Vector3(x, 1.2f, z), new Vector3(0.2f, 2.4f, 0.2f), timber, new Vector3(R(-3f, 3f), R(-8f, 8f), -x * 3f + lean * 0.4f), false);
                LookDevKit.Box(g, "Lintel", new Vector3(0f, 2.42f, z), new Vector3(3f, 0.22f, 0.24f), timber, new Vector3(0f, lean, lean * 0.7f), false);
            }
            foreach (float x in new[] { -0.45f, 0.45f })
                LookDevKit.Box(g, "Rail", new Vector3(x, 0.08f, 31.5f), new Vector3(0.06f, 0.09f, 13f), iron, null, false);
            for (float z = From; z < 38f; z += 0.9f)
                LookDevKit.Box(g, "Sleeper", new Vector3(0f, 0.03f, z), new Vector3(1.4f, 0.06f, 0.2f), timber, new Vector3(0f, R(-5f, 5f), 0f), false);
            var lumps = new[] { MineMeshes.Lump(0), MineMeshes.Lump(1), MineMeshes.Lump(2), MineMeshes.Lump(3) };
            void Lump(Vector3 p, float s) =>
                LookDevKit.Obj(g, "Lump", lumps[rng.Next(4)], p, coal, new Vector3(R(0f, 360f), R(0f, 360f), R(0f, 360f)), false).transform.localScale = new Vector3(s, s * 0.8f, s * 0.9f);
            for (int i = 0; i < 16; i++) Lump(new Vector3((rng.Next(2) * 2 - 1) * R(0.8f, 1.3f), 0.05f, R(From, 33f)), R(0.1f, 0.3f));

            // Kaverne: Arbeiter im Halbkreis an der Wand, mit dem Rücken zur Kamera
            // Der Platz in der Mitte ist frei: für den Spieler
            var workers = new Transform[7];
            float seam = CaveZ + 4.3f;
            for (int i = 0; i < workers.Length; i++)
            {
                float a = (i < 4 ? i - 3.5f : i - 2.5f) * 22f + (i < 4 ? -8f : 8f), r = 4.1f + (i % 2) * 1.3f;
                var p = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, 0f, CaveZ + Mathf.Cos(a * Mathf.Deg2Rad) * r * 0.8f - 0.6f);
                // Der Nachbar hackt links neben dem Spieler, rechts steht der Aufseher
                if (i == 3) (p, a) = (new Vector3(-1.45f, 0f, seam - 1.25f), 4f);
                workers[i] = LookDevMiner.Build(g, "Worker" + i, p, a + R(-6f, 6f));
                workers[i].localScale = Vector3.one * R(0.96f, 1.08f);
                var front = workers[i].localRotation * Vector3.forward;
                for (int k = 0; k < 9; k++) Lump(p + front * R(0.8f, 1.5f) + new Vector3(R(-0.5f, 0.5f), R(0f, 0.4f), R(-0.3f, 0.3f)), R(0.2f, 0.55f));
            }
            var caveLight = LookDevMine.Lamp(g, "CaveLight", LightType.Point, new Vector3(0f, 3.4f, CaveZ - 0.4f), "#FFA05C", 60f, 17f, true);

            // Arbeitsplatz des Spielers: Kohlewand, davor Brocken, daneben der Aufseher
            for (int i = 0; i < 150; i++)
            {
                float y = R(0f, 2.9f);
                Lump(new Vector3(R(-1.9f, 1.9f), y, seam - R(0f, 0.35f) - Mathf.Max(0f, 0.9f - y) * R(0f, 0.9f)), R(0.3f, 0.75f));
            }
            LookDevKit.Box(g, "Seam", new Vector3(0f, 1.2f, seam + 0.3f), new Vector3(4.2f, 3.2f, 0.4f), coal, null, false);
            var boss = LookDevStasi.Build(g, "Overseer", new Vector3(1.45f, 0f, seam - 0.7f), out _, out _, false, true);
            boss.localScale = Vector3.one * 1.04f;
            boss.localEulerAngles = new Vector3(0f, -128f, 0f);
            var workLight = LookDevMine.Lamp(g, "WorkLight", LightType.Point, new Vector3(0.35f, 2.45f, seam - 1.1f), "#FFC79A", 7f, 7f, true);
            var hands = Hands(g, timber, iron);
            var chips = LookDevChamberFx.Emitter(g, "CoalChips", new Vector3(0f, 1.25f, seam - 0.55f), coal, Color.white,
                0.4f, 0.8f, 1.2f, 2.8f, 0.02f, 0.07f, 1f, ParticleSystemShapeType.Sphere, new Vector3(0.12f, 0f, 0f), 1f);
            var chipMain = chips.main;
            chipMain.useUnscaledTime = true;
            var chipR = chips.GetComponent<ParticleSystemRenderer>();
            chipR.renderMode = ParticleSystemRenderMode.Mesh;
            chipR.mesh = lumps[0];

            set.SetupInside(g.gameObject, caveLight, workers);
            set.SetupWork(hands, chips, workLight, new Vector3(0f, 1.62f, seam - 2.35f), new Vector3(0f, 1.25f, seam));
            g.gameObject.SetActive(false);
        }

        /// <summary>Die eigenen Arme: gestreifte Ärmel, Handschellen mit Kette, Spitzhacke. Drehpunkt an der Schulter, Arme nach unten.</summary>
        static Transform Hands(Transform g, Material timber, Material iron)
        {
            var light = BlockoutKit.Mat("LD_MineStripeA", LabMaterials.Hex("#6E6A5C"), 0f, 0.1f);
            var stripe = BlockoutKit.Mat("LD_MineStripeB", LabMaterials.Hex("#20262F"), 0f, 0.1f);
            var skin = BlockoutKit.Mat("LD_MineSkinDirty", LabMaterials.Hex("#7D6250"), 0f, 0.3f);
            var steel = BlockoutKit.Mat("LD_CuffSteel", LabMaterials.Hex("#B9BEC4"), 0.6f, 0.65f);
            var h = BlockoutKit.Group(g, "Hands", Vector3.zero);
            foreach (float s in new[] { -1f, 1f })
            {
                // Ärmel aus Ringen von der Schulter zum Griff
                Vector3 from = new Vector3(s * 0.24f, -0.05f, 0f), to = new Vector3(s * 0.03f, s > 0f ? -0.5f : -0.66f, 0f);
                var tilt = Quaternion.FromToRotation(Vector3.up, from - to).eulerAngles;
                float len = (from - to).magnitude;
                for (int i = 0; i < 6; i++)
                    LookDevKit.Cyl(h, "Sleeve", Vector3.Lerp(from, to, (i + 0.5f) / 7f), Mathf.Lerp(0.056f, 0.04f, i / 5f), len / 7f + 0.002f, i % 2 == 0 ? light : stripe, tilt, false, 14);
                LookDevKit.Cyl(h, "Cuff", Vector3.Lerp(from, to, 0.9f), 0.042f, 0.03f, steel, tilt, false, 16);
                var hand = BlockoutKit.Sphere(h, "Hand", to, 0.5f, skin, false).transform;
                hand.localScale = new Vector3(0.078f, 0.085f, 0.085f);
                for (int i = 0; i < 4; i++)
                    LookDevKit.Cyl(h, "Finger", to + new Vector3(0f, 0.03f - i * 0.022f, -0.032f), 0.012f, 0.075f, skin, new Vector3(0f, 0f, 90f), false, 8);
            }
            for (int i = 0; i < 5; i++)
                LookDevKit.Cyl(h, "Chain", new Vector3(-0.03f + i * 0.018f, -0.59f + i * 0.028f, -0.06f), 0.009f, 0.03f, steel, new Vector3(i % 2 * 90f, 0f, 30f), false, 8);
            LookDevKit.Cyl(h, "Handle", new Vector3(0f, -0.76f, 0f), 0.019f, 0.82f, timber, null, false, 10);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Box(h, "Pick", new Vector3(0f, -1.13f, s * 0.15f), new Vector3(0.05f, 0.055f, 0.32f), steel, new Vector3(s * -14f, 0f, 0f), false);
            return h;
        }
    }
}
