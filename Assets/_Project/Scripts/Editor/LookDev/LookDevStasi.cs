using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Stasi-Mann (D162, neu gestaltet in D231): bodenlanger schwarzer Ledermantel, hochgeschlagener Kragen, Hut tief im Gesicht,
    /// fahle Haut. Der erste hat nur zwei kalte Lichtpunkte statt Augen und trägt den Koffer mit dem Reiseanhänger, der zweite
    /// eine runde Brille, die das Licht spiegelt. Blickrichtung +Z; Beine an Hüft-Pivots, Köpfe drehbar. Ohne Kollider, nicht statisch.
    /// fur: an der Mine schwarzer Pelzmantel statt Leder (D265).
    /// </summary>
    public static class LookDevStasi
    {
        public static Transform Build(Transform parent, string name, Vector3 pos, out Transform legL, out Transform legR, bool withCase, bool fur = false)
        {
            var leather = fur ? BlockoutKit.Mat("LD_StasiFur", LabMaterials.Hex("#121113"), 0f, 0.28f) : BlockoutKit.Mat("LD_StasiCoat", LabMaterials.Hex("#08080A"), 0.15f, 0.72f);
            var cloth = BlockoutKit.Mat("LD_StasiTrousers", LabMaterials.Hex("#0C0C0E"), 0f, 0.2f);
            var skin = BlockoutKit.Mat("LD_StasiSkin", LabMaterials.Hex("#9A9890"), 0f, 0.3f);
            var black = BlockoutKit.Mat("LD_StasiBlack", LabMaterials.Hex("#030303"), 0.2f, 0.85f);
            var hat = BlockoutKit.Mat("LD_StasiHat", LabMaterials.Hex("#0B0B0C"), 0f, 0.15f);
            var hollow = BlockoutKit.Mat("LD_StasiBand", LabMaterials.Hex("#050505"), 0f, 0f);
            var red = BlockoutKit.Mat("LD_StasiRed", LabMaterials.Hex("#A01410"), 0f, 0.4f);
            var steel = BlockoutKit.Mat("LD_StasiSteel", LabMaterials.Hex("#8A8C90"), 0.9f, 0.7f);
            var plate = BlockoutKit.Mat("LD_StasiSign", LabMaterials.Hex("#CFC5A8"), 0f, 0.2f);
            var glint = BlockoutKit.Emissive("LD_StasiGlint", LabMaterials.Hex("#DCE8FF"), 2.6f, false);
            var lens = BlockoutKit.Emissive("LD_StasiLens", LabMaterials.Hex("#A9BBD6"), 0.7f, false);

            var root = BlockoutKit.Group(parent, name, pos);

            Transform Leg(string n, float x)
            {
                var p = BlockoutKit.Group(root, n, new Vector3(x, 0.86f, 0f));
                LookDevKit.Cyl(p, "Trouser", new Vector3(0f, -0.4f, 0f), 0.09f, 0.7f, cloth, null, false, 16);
                LookDevKit.Cyl(p, "Boot", new Vector3(0f, -0.68f, 0f), 0.1f, 0.3f, black, null, false, 16);
                LookDevKit.Box(p, "Shoe", new Vector3(0f, -0.81f, 0.08f), new Vector3(0.18f, 0.1f, 0.36f), black, null, false);
                return p;
            }
            legL = Leg("LegL", -0.12f);
            legR = Leg("LegR", 0.12f);

            // Mantel bis fast zum Boden: schmale Taille, sehr breite kantige Schultern
            var cut = new[]
            {
                new Vector2(0.35f, 0.16f), new Vector2(0.33f, 0.4f), new Vector2(0.28f, 0.8f), new Vector2(0.235f, 1.08f), new Vector2(0.27f, 1.28f),
                new Vector2(0.32f, 1.46f), new Vector2(0.33f, 1.55f), new Vector2(0.24f, 1.63f), new Vector2(0.1f, 1.67f), new Vector2(0.05f, 1.68f)
            };
            var coat = LookDevKit.Obj(root, "Coat", LookDevKit.Lathe("StasiCoatLong", cut, 32), Vector3.zero, leather, null, false);
            coat.transform.localScale = new Vector3(1.2f, 1f, 0.76f);
            var belt = LookDevKit.Cyl(root, "Belt", new Vector3(0f, 1.08f, 0f), 0.245f, 0.075f, black, null, false, 32);
            belt.transform.localScale = new Vector3(1.2f, 1f, 0.78f);
            LookDevKit.Box(root, "Buckle", new Vector3(0f, 1.08f, 0.195f), new Vector3(0.075f, 0.06f, 0.015f), steel, null, false);
            if (fur) Fur(root, cut, leather);
            // Knopfleiste und Revers
            for (int i = 0; i < 4 && !fur; i++)
                foreach (float x in new[] { -0.065f, 0.065f })
                    BlockoutKit.Sphere(root, "Button", new Vector3(x, 1.2f + i * 0.08f, 0.205f + i * 0.012f), 0.012f, steel, false);
            foreach (float x in new[] { -1f, 1f })
            {
                if (!fur) LookDevKit.Box(root, "Lapel", new Vector3(0.1f * x, 1.53f, 0.215f), new Vector3(0.11f, 0.2f, 0.02f), black, new Vector3(-22f, 0f, 24f * x), false);
                var pad = BlockoutKit.Sphere(root, "Shoulder", new Vector3(0.35f * x, 1.55f, 0f), 0.1f, leather, false);
                pad.transform.localScale = new Vector3(0.26f, 0.15f, 0.25f);
            }
            LookDevKit.Box(root, "PartyPin", new Vector3(-0.17f, 1.44f, fur ? 0.285f : 0.235f), new Vector3(0.035f, 0.035f, 0.012f), red, new Vector3(0f, 0f, 45f), false);

            // Arme hängen steif herab, schwarze Lederhandschuhe
            foreach (float x in new[] { -0.42f, 0.42f })
            {
                var a = BlockoutKit.Group(root, x < 0f ? "ArmL" : "ArmR", new Vector3(x, 1.54f, 0f));
                LookDevKit.Cyl(a, "Sleeve", new Vector3(0f, -0.33f, 0f), 0.085f, 0.66f, leather, null, false, 16);
                if (fur) LookDevKit.Obj(a, "FurSleeve", StasiFur.Shell("StasiFurSleeve", new[] { new Vector2(0.095f, -0.66f), new Vector2(0.09f, -0.3f), new Vector2(0.088f, 0f) }, Vector2.one, 42f, 0.08f, 0.35f, 5), Vector3.zero, leather, null, false);
                else LookDevKit.Cyl(a, "Cuff", new Vector3(0f, -0.64f, 0f), 0.098f, 0.09f, black, null, false, 16);
                var glove = BlockoutKit.Sphere(a, "Glove", new Vector3(0f, -0.75f, 0.01f), 0.07f, black, false);
                glove.transform.localScale = new Vector3(0.12f, 0.2f, 0.15f);
            }

            // Kopf: schmal und fahl, Augen in schwarzen Höhlen, Kragen bis zum Kinn, Hut tief in der Stirn
            var head = BlockoutKit.Group(root, "Head", new Vector3(0f, 1.66f, 0f));
            LookDevKit.Cyl(head, "Neck", new Vector3(0f, 0.05f, 0f), 0.065f, 0.12f, skin, null, false, 16);
            var skull = BlockoutKit.Sphere(head, "Skull", new Vector3(0f, 0.2f, 0f), 0.13f, skin, false);
            skull.transform.localScale = new Vector3(0.215f, 0.32f, 0.25f);
            LookDevKit.Box(head, "Jaw", new Vector3(0f, 0.09f, 0.04f), new Vector3(0.13f, 0.08f, 0.13f), skin, null, false);
            LookDevKit.Box(head, "Nose", new Vector3(0f, 0.175f, 0.13f), new Vector3(0.028f, 0.08f, 0.04f), skin, new Vector3(-14f, 0f, 0f), false);
            LookDevKit.Box(head, "Mouth", new Vector3(0f, 0.105f, 0.108f), new Vector3(0.085f, 0.007f, 0.01f), hollow, null, false);
            // Augenpartie ist ein einziger schwarzer Schatten unter der Krempe
            var shade = BlockoutKit.Sphere(head, "Shade", new Vector3(0f, 0.24f, 0.085f), 0.05f, hollow, false);
            shade.transform.localScale = new Vector3(0.2f, 0.085f, 0.085f);
            foreach (float x in new[] { -0.043f, 0.043f })
            {
                // Eingefallene Wangen
                var cheek = BlockoutKit.Sphere(head, "Cheek", new Vector3(x * 1.35f, 0.135f, 0.088f), 0.03f, hollow, false);
                cheek.transform.localScale = new Vector3(0.03f, 0.075f, 0.03f);
                cheek.transform.localEulerAngles = new Vector3(0f, 0f, x > 0f ? -18f : 18f);
                if (withCase) BlockoutKit.Sphere(head, "Glint", new Vector3(x, 0.224f, 0.126f), 0.0042f, glint, false);
                else
                {
                    LookDevKit.Cyl(head, "Lens", new Vector3(x, 0.226f, 0.13f), 0.029f, 0.006f, lens, new Vector3(90f, 0f, 0f), false, 24);
                    LookDevKit.Cyl(head, "Rim", new Vector3(x, 0.226f, 0.127f), 0.033f, 0.006f, black, new Vector3(90f, 0f, 0f), false, 24);
                }
            }
            if (!withCase) LookDevKit.Box(head, "Bridge", new Vector3(0f, 0.23f, 0.131f), new Vector3(0.03f, 0.006f, 0.006f), black, null, false);
            LookDevKit.Obj(root, "Collar", LookDevKit.Ring(0.125f, 0.165f, 0.2f, 32), new Vector3(0f, 1.655f, -0.02f), leather, new Vector3(9f, 0f, 0f), false);
            var hatG = BlockoutKit.Group(head, "Hat", new Vector3(0f, 0.268f, 0.005f));
            hatG.localEulerAngles = new Vector3(11f, 0f, 0f);
            LookDevKit.Cyl(hatG, "Brim", Vector3.zero, 0.27f, 0.016f, hat, null, false, 40);
            LookDevKit.Obj(hatG, "Crown", LookDevKit.Lathe("StasiHatCrown", new[]
            {
                new Vector2(0.15f, 0f), new Vector2(0.148f, 0.1f), new Vector2(0.128f, 0.17f), new Vector2(0.08f, 0.185f), new Vector2(0f, 0.165f)
            }, 32), Vector3.zero, hat, null, false);
            LookDevKit.Cyl(hatG, "Band", new Vector3(0f, 0.03f, 0f), 0.152f, 0.04f, hollow, null, false, 32);

            // Koffer für den Häftling, mit Anhänger „Sibirien-Express – einfache Fahrt“
            if (withCase)
            {
                var c = BlockoutKit.Group(root.Find("ArmL"), "Case", new Vector3(-0.1f, -1.02f, 0.12f));
                LookDevKit.Box(c, "Body", Vector3.zero, new Vector3(0.5f, 0.34f, 0.14f), leather, null, false);
                LookDevKit.Box(c, "Handle", new Vector3(0f, 0.2f, 0f), new Vector3(0.14f, 0.05f, 0.03f), black, null, false);
                foreach (float x in new[] { -0.19f, 0.19f })
                    LookDevKit.Box(c, "Lock", new Vector3(x, 0.12f, 0.072f), new Vector3(0.05f, 0.04f, 0.01f), steel, null, false);
                var tag = BlockoutKit.Group(c, "Tag", new Vector3(0f, -0.04f, 0.075f));
                LookDevKit.Box(tag, "Board", Vector3.zero, new Vector3(0.4f, 0.17f, 0.008f), plate, null, false);
                LookDevKit.Box(tag, "Stripe", new Vector3(0f, -0.012f, 0.005f), new Vector3(0.38f, 0.01f, 0.002f), red, null, false);
                var l1 = LookDevKit.Label(tag, "Line1", "ui.signs.siberiaSign", new Vector3(0f, 0.035f, 0.007f), 0.44f, LabMaterials.Hex("#7A140E"), new Vector3(0f, 180f, 0f));
                var l2 = LookDevKit.Label(tag, "Line2", "ui.signs.siberiaSign2", new Vector3(0f, -0.045f, 0.007f), 0.34f, LabMaterials.Hex("#2A2119"), new Vector3(0f, 180f, 0f));
                Object.DestroyImmediate(l1.GetComponent<StationSign>());
                Object.DestroyImmediate(l2.GetComponent<StationSign>());
            }

            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            return root;
        }

        /// <summary>Zotteln über dem ganzen Mantel, dazu ein dicker Pelzkragen um Hals und Schultern.</summary>
        static void Fur(Transform root, Vector2[] cut, Material mat)
        {
            LookDevKit.Obj(root, "FurCoat", StasiFur.Shell("StasiFurCoat", cut, new Vector2(1.2f, 0.76f), 34f, 0.11f, 0.3f, 3), Vector3.zero, mat, null, false);
            LookDevKit.Obj(root, "FurCollar", StasiFur.Shell("StasiFurCollar", new[]
            {
                new Vector2(0.3f, 1.5f), new Vector2(0.27f, 1.6f), new Vector2(0.21f, 1.69f), new Vector2(0.165f, 1.76f)
            }, new Vector2(1.25f, 0.95f), 46f, 0.13f, 0.6f, 4), Vector3.zero, mat, null, false);
        }
    }
}
