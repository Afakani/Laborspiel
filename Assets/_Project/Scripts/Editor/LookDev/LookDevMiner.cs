using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Zwangsarbeiter der Mine (D264): gebeugt, rußig, gestreifte Kleidung, Fellmütze, Eisenkugel am Fuß.
    /// Head und Arms (mit Spitzhacke) sind beweglich. Blick +Z, ohne Kollider.
    /// </summary>
    internal static class LookDevMiner
    {
        public static Transform Build(Transform parent, string name, Vector3 pos, float yaw)
        {
            var skin = BlockoutKit.Mat("LD_MineSkinDirty", LabMaterials.Hex("#7D6250"), 0f, 0.3f);
            var light = BlockoutKit.Mat("LD_MineStripeA", LabMaterials.Hex("#6E6A5C"), 0f, 0.1f);
            var stripe = BlockoutKit.Mat("LD_MineStripeB", LabMaterials.Hex("#20262F"), 0f, 0.1f);
            var fur = BlockoutKit.Mat("LD_MineFur", LabMaterials.Hex("#3B2F26"), 0f, 0.05f);
            var dark = BlockoutKit.Mat("LD_MineDark", LabMaterials.Hex("#020202"), 0f, 0f);
            var wood = BlockoutKit.Mat("LD_MineWood", LabMaterials.Hex("#3A2E22"), 0f, 0.1f);
            var iron = BlockoutKit.Mat("LD_MineIron", LabMaterials.Hex("#4A4340"), 0.5f, 0.4f);

            void Ball(Transform p, string n, Vector3 at, Vector3 size, Material m) =>
                BlockoutKit.Sphere(p, n, at, 0.5f, m, false).transform.localScale = size;

            var root = BlockoutKit.Group(parent, name, pos, yaw);
            foreach (float s in new[] { -1f, 1f })
            {
                LookDevKit.Cyl(root, "Leg", new Vector3(s * 0.11f, 0.42f, 0f), 0.085f, 0.8f, stripe, new Vector3(0f, 0f, s * 2f), false, 12);
                LookDevKit.Box(root, "Boot", new Vector3(s * 0.13f, 0.06f, 0.05f), new Vector3(0.14f, 0.12f, 0.3f), dark, null, false);
            }
            // Oberkörper nach vorn gebeugt
            for (int i = 0; i < 9; i++)
            {
                float k = i / 8f;
                var seg = LookDevKit.Cyl(root, "Coat", new Vector3(0f, 0.78f + k * 0.58f, k * k * 0.16f), Mathf.Lerp(0.19f, 0.23f, k), 0.08f, i % 2 == 0 ? light : stripe, new Vector3(k * 24f, 0f, 0f), false, 16);
                seg.transform.localScale = new Vector3(1.1f, 1f, 0.78f);
            }
            Ball(root, "Shoulders", new Vector3(0f, 1.4f, 0.17f), new Vector3(0.56f, 0.2f, 0.3f), stripe);

            var head = BlockoutKit.Group(root, "Head", new Vector3(0f, 1.62f, 0.27f));
            head.localEulerAngles = new Vector3(18f, 0f, 0f);
            Ball(head, "Face", Vector3.zero, new Vector3(0.2f, 0.25f, 0.23f), skin);
            Ball(head, "Nose", new Vector3(0f, -0.01f, 0.12f), new Vector3(0.045f, 0.05f, 0.05f), skin);
            Ball(head, "Beard", new Vector3(0f, -0.08f, 0.05f), new Vector3(0.16f, 0.12f, 0.16f), fur);
            LookDevKit.Cyl(head, "Cap", new Vector3(0f, 0.11f, -0.01f), 0.125f, 0.13f, fur, null, false, 16);
            foreach (float s in new[] { -1f, 1f })
            {
                Ball(head, "Flap", new Vector3(s * 0.115f, 0f, -0.01f), new Vector3(0.05f, 0.19f, 0.13f), fur);
                Ball(head, "Eye", new Vector3(s * 0.042f, 0.022f, 0.1f), new Vector3(0.024f, 0.012f, 0.02f), dark);
            }

            var arms = BlockoutKit.Group(root, "Arms", new Vector3(0f, 1.36f, 0.18f));
            foreach (float s in new[] { -1f, 1f })
            {
                LookDevKit.Cyl(arms, "Sleeve", new Vector3(s * 0.14f, -0.24f, 0f), 0.055f, 0.5f, light, new Vector3(0f, 0f, s * -24f), false, 10);
                Ball(arms, "Hand", new Vector3(s * 0.035f, -0.5f, 0f), new Vector3(0.08f, 0.11f, 0.08f), skin);
            }
            LookDevKit.Cyl(arms, "Handle", new Vector3(0f, -0.76f, 0f), 0.02f, 0.8f, wood, null, false, 8);
            foreach (float s in new[] { -1f, 1f })
                LookDevKit.Box(arms, "Pick", new Vector3(0f, -1.1f, s * 0.17f), new Vector3(0.04f, 0.05f, 0.36f), iron, new Vector3(s * -16f, 0f, 0f), false);
            arms.localEulerAngles = new Vector3(-90f, 0f, 0f);

            // Eisenkugel an der Kette
            LookDevKit.Cyl(root, "Shackle", new Vector3(0.12f, 0.15f, 0f), 0.1f, 0.05f, iron, null, false, 14);
            for (int i = 0; i < 6; i++)
                LookDevKit.Box(root, "Link", new Vector3(0.17f + i * 0.045f, 0.03f, -0.08f - i * 0.06f), new Vector3(0.022f, 0.022f, 0.06f), iron, new Vector3(0f, -35f, i % 2 * 45f), false);
            BlockoutKit.Sphere(root, "IronBall", new Vector3(0.46f, 0.14f, -0.48f), 0.14f, iron, false);
            return root;
        }
    }
}
