using System.Collections.Generic;
using UnityEngine;
using L = PlanErfuellt.EditorTools.LookDevMaterials;
using M = PlanErfuellt.EditorTools.LabMaterials;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Baut den lustig-ernsten 3D-Direktor oben auf dem Laufsteg und die Schneiderpuppe (D176/D183/D185, neu modelliert in D240):
    /// Tellermütze, Uniform mit Bauch über dem Gürtel, viel zu viele Orden (einer ist ein Spiegelei), Hängebacken, buschiger
    /// Schnauzbart, winzige Brille auf der Knollennase, Lider zum Blinzeln, Wut-Ader und Dampf aus den Ohren. Formen in DirectorModel.
    /// </summary>
    public static class LookDevUpperDirector
    {
        public static void Build(Transform systems)
        {
            var old = systems.Find("UpperDirector");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("UpperDirector").transform;
            root.SetParent(systems, false);
            root.position = new Vector3(-5.5f, 3.63f, 4.0f);
            root.rotation = Quaternion.Euler(0f, 180f, 0f);
            root.localScale = Vector3.one * 1.18f;
            Figure(root, false);
        }

        /// <summary>Teile der Puppe, die nur zum lebenden Direktor gehören (der Schnauzbart bleibt).</summary>
        static readonly string[] LivingParts = { "Nose", "Bridge", "GlassRim", "GlassArm", "Eye", "Eyelid", "BrowL", "BrowR", "Mouth", "AngerVein", "AngerSteam", "EarL", "EarR" };

        /// <summary>Schneiderpuppe in voller Uniform für die Umkleide (D230): Holzkopf ohne Gesicht, aber mit Schnauzbart.</summary>
        public static void Dummy(Transform root) => Figure(root, true);

        static void Figure(Transform root, bool dummy)
        {
            var uniform = BlockoutKit.Mat("LD_DirUniform", M.Hex("#36402B"), 0f, 0.24f);
            var coatDark = BlockoutKit.Mat("LD_DirCoatDark", M.Hex("#242B1E"), 0f, 0.22f);
            var capGreen = BlockoutKit.Mat("LD_DirCapGreen", M.Hex("#2F3A26"), 0f, 0.28f);
            var pants = BlockoutKit.Mat("LD_DirPants", M.Hex("#1E221A"), 0f, 0.18f);
            var trim = BlockoutKit.Mat("LD_DirTrim", M.Hex("#A8261E"), 0f, 0.3f);
            var gold = BlockoutKit.Mat("LD_DirGold", M.Hex("#D8A437"), 0.55f, 0.62f);
            var boot = BlockoutKit.Mat("LD_DirBoot", M.Hex("#15110F"), 0f, 0.72f);
            var leather = BlockoutKit.Mat("LD_DirLeather", M.Hex("#3A2316"), 0f, 0.5f);
            var ribbon = BlockoutKit.Mat("LD_DirRibbon", M.Hex("#2C4A78"), 0f, 0.25f);
            var yolk = BlockoutKit.Mat("LD_DirYolk", M.Hex("#F0A21C"), 0f, 0.75f);
            var face = dummy ? BlockoutKit.Mat("LD_DirDummyWood", M.Hex("#8F6338"), 0f, 0.35f) : BlockoutKit.Mat("LD_DirFace", M.Hex("#ECC298"), 0f, 0.28f);
            var hair = BlockoutKit.Mat("LD_DirHairDark", M.Hex("#3A3632"), 0f, 0.3f);
            var pupil = BlockoutKit.Mat("LD_DirPupil", M.Hex("#111111"), 0f, 0.7f);
            var white = BlockoutKit.Mat("LD_DirLens", M.Hex("#EEF3F8"), 0f, 0.85f);
            var mouthDark = BlockoutKit.Mat("LD_DirMouthDark", M.Hex("#4A0D0D"), 0f, 0.2f);
            var veinMat = BlockoutKit.Emissive("LD_DirVein", M.Hex("#E01818"), 1.3f, false);

            // Zwischengelenk für Nebenwirkungen des Serums, der Körper selbst gehört dem UpperDirectorController
            var sway = dummy ? root : BlockoutKit.Group(root, "Sway", Vector3.zero);
            var body = BlockoutKit.Group(sway, "Body", Vector3.zero);
            GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3? pos = null, Vector3? euler = null, bool shadows = false) =>
                LookDevKit.Obj(parent, name, mesh, pos ?? Vector3.zero, mat, euler, false, shadows);

            // Beine: Reithose mit Generalsstreifen & blank geputzte Marschstiefel
            Transform Leg(string name, float side)
            {
                var leg = BlockoutKit.Group(body, name, new Vector3(0.19f * side, 0.74f, 0f));
                Part(leg, "Breeches", DirectorModel.BreechesMesh(side), pants, shadows: true);
                Part(leg, "Stripe", DirectorModel.StripeMesh(side), trim);
                Part(leg, "Boot", DirectorModel.BootMesh(), boot, shadows: true);
                return leg;
            }
            var legL = Leg("LegL", -1f);
            var legR = Leg("LegR", 1f);

            // Uniformrock mit Bauch über dem Gürtel, ausgestellter Schoß, Koppel und Schulterriemen
            Part(body, "Coat", DirectorModel.CoatMesh(), uniform, shadows: true);
            Part(body, "Skirt", DirectorModel.SkirtMesh(), coatDark, shadows: true);
            Part(body, "Belt", DirectorModel.BeltMesh(), leather);
            Part(body, "Strap", DirectorModel.StrapMesh(), leather);
            Part(body, "Piping", DirectorModel.PipingMesh(), trim);
            Part(body, "Collar", DirectorModel.CollarMesh(), coatDark);
            foreach (float side in new[] { -1f, 1f })
                LookDevKit.Box(body, "CollarTab", new Vector3(0.14f * side, 1.685f, 0.258f), new Vector3(0.1f, 0.055f, 0.014f), trim, new Vector3(-6f, 32f * side, 0f), false);

            // Kleinteile je Material zu einem Mesh: Knöpfe, viel zu viele Orden, Epauletten mit Fransen
            var goldParts = new List<CombineInstance>();
            var redParts = new List<CombineInstance>();
            var blueParts = new List<CombineInstance>();
            void Add(List<CombineInstance> list, Mesh mesh, Matrix4x4 m) => list.Add(new CombineInstance { mesh = mesh, transform = m });
            var star = DirectorModel.StarMesh();
            var disc = LookDevKit.Cylinder(0.024f, 0.012f, 14);
            var button = LookDevKit.Cylinder(0.021f, 0.018f, 12);
            var ribbonBox = LookDevKit.Box(new Vector3(0.044f, 0.036f, 0.008f));
            var flat = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            foreach (float y in new[] { 1.5f, 1.37f, 1.23f, 1.08f })
            foreach (float x in new[] { -0.07f, 0.07f })
                Add(goldParts, button, DirectorModel.OnFront(x, y, 0.008f) * flat);
            Add(goldParts, LookDevKit.Box(new Vector3(0.15f, 0.1f, 0.02f)), DirectorModel.OnFront(0f, 0.91f, 0.03f));
            Add(redParts, star, DirectorModel.OnFront(0f, 0.91f, 0.042f, 0f, 0.036f));
            for (int row = 0; row < 5; row++)
            for (int i = 0; i < 4; i++)
            {
                float x = -0.125f - i * 0.058f, y = 1.5f - row * 0.088f;
                Add((i + row) % 3 == 0 ? blueParts : redParts, ribbonBox, DirectorModel.OnFront(x, y + 0.03f, 0.022f));
                bool isStar = (i + row * 2) % 3 != 1;
                Add(goldParts, isStar ? star : disc, DirectorModel.OnFront(x, y - 0.006f, 0.026f, 0f, isStar ? 0.029f : 1f) * (isStar ? Matrix4x4.identity : flat));
            }
            // Rechts der große Stern und das Spiegelei am Band
            Add(goldParts, star, DirectorModel.OnFront(0.2f, 1.45f, 0.012f, 0f, 0.082f));
            Add(redParts, star, DirectorModel.OnFront(0.2f, 1.45f, 0.024f, 0f, 0.058f));
            Add(blueParts, LookDevKit.Box(new Vector3(0.06f, 0.05f, 0.01f)), DirectorModel.OnFront(0.21f, 1.335f, 0.02f));
            var egg = DirectorModel.OnFront(0.21f, 1.265f, 0.026f);
            var eggGo = Part(body, "EggMedal", DirectorModel.EggWhiteMesh(), white, egg.GetPosition(), egg.rotation.eulerAngles);
            BlockoutKit.Sphere(eggGo.transform, "Yolk", new Vector3(0.004f, 0.002f, 0.008f), 0.022f, yolk, false);

            foreach (float side in new[] { -1f, 1f })
            {
                var m = Matrix4x4.TRS(new Vector3(0.46f * side, 1.7f, 0.01f), Quaternion.Euler(0f, 0f, -9f * side), Vector3.one);
                Add(goldParts, LookDevKit.Box(new Vector3(0.25f, 0.022f, 0.19f)), m);
                Add(redParts, LookDevKit.Box(new Vector3(0.215f, 0.03f, 0.15f)), m * Matrix4x4.Translate(new Vector3(0f, 0.006f, 0f)));
                Add(goldParts, star, m * Matrix4x4.TRS(new Vector3(0f, 0.024f, 0f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one * 0.045f));
                var fringe = LookDevKit.Cylinder(0.0085f, 0.075f, 6);
                for (int i = 0; i < 9; i++)
                    Add(goldParts, fringe, m * Matrix4x4.Translate(new Vector3(0.122f * side, -0.036f, -0.085f + i * 0.02125f)));
                for (int i = 0; i < 5; i++)
                foreach (float z in new[] { -0.09f, 0.09f })
                    Add(goldParts, fringe, m * Matrix4x4.Translate(new Vector3((0.1f - i * 0.022f) * side, -0.036f, z)));
            }
            Part(body, "GoldParts", DirectorModel.Combine("Dir_GoldParts", goldParts), gold);
            Part(body, "RedParts", DirectorModel.Combine("Dir_RedParts", redParts), trim);
            Part(body, "BlueParts", DirectorModel.Combine("Dir_BlueParts", blueParts), ribbon);

            // Arme mit Ärmelfalten, Aufschlägen und richtigen Händen
            GameObject handL = null, handR = null;
            Transform Arm(string name, float side, out GameObject hand)
            {
                var arm = BlockoutKit.Group(body, name, new Vector3(0.5f * side, 1.54f, 0.02f));
                Part(arm, "Sleeve", DirectorModel.SleeveMesh(), uniform, shadows: true);
                LookDevKit.Cyl(arm, "Cuff", new Vector3(0f, -0.515f, 0.032f), 0.106f, 0.085f, trim, null, false, 20);
                LookDevKit.Cyl(arm, "CuffRing", new Vector3(0f, -0.475f, 0.032f), 0.111f, 0.014f, gold, null, false, 20);
                // etwas größer, vom Handgelenk aus
                hand = Part(arm, "Hand", DirectorModel.HandMesh(side), face, new Vector3(0f, 0.168f, -0.01f));
                hand.transform.localScale = Vector3.one * 1.3f;
                return arm;
            }
            var armL = Arm("ArmL", -1f, out handL);
            var armR = Arm("ArmR", 1f, out handR);

            // Kopf: Hängebacken, Knollennase, kleine Augen unter schweren Lidern
            var head = BlockoutKit.Group(body, "Head", new Vector3(0f, 1.975f, 0.04f));
            var faceGo = Part(head, "Face", DirectorModel.FaceMesh(), face, shadows: true);
            var noseGo = Part(head, "Nose", DirectorModel.NoseMesh(), face);
            var earL = Part(head, "EarL", DirectorModel.EarMesh(-1f), face);
            var earR = Part(head, "EarR", DirectorModel.EarMesh(1f), face);
            var lids = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var eye = BlockoutKit.Group(head, "Eye", new Vector3(0.092f * side, 0.05f, 0.198f));
                BlockoutKit.Sphere(eye, "Ball", Vector3.zero, 0.052f, white, false);
                BlockoutKit.Sphere(eye, "Pupil", new Vector3(-0.006f * side, -0.008f, 0.034f), 0.024f, pupil, false);
                lids[i] = Part(head, "Eyelid", DirectorModel.LidMesh(), face, eye.localPosition).transform;
            }

            // Viel zu kleine Nickelbrille vorn auf der Nase, er schaut streng darüber hinweg
            LookDevKit.Box(head, "Bridge", new Vector3(0f, 0.004f, 0.347f), new Vector3(0.09f, 0.008f, 0.008f), gold, null, false);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(head, "GlassRim", LookDevKit.Ring(0.036f, 0.043f, 0.008f, 28), gold, new Vector3(0.077f * side, -0.022f, 0.33f), new Vector3(90f, 0f, 0f));
                var from = new Vector3(0.12f * side, -0.018f, 0.33f);
                var to = new Vector3(0.258f * side, 0.03f, 0f);
                LookDevKit.Box(head, "GlassArm", (from + to) / 2f, new Vector3(0.007f, 0.007f, (to - from).magnitude), gold, Quaternion.LookRotation(to - from).eulerAngles, false);
            }

            // Tellermütze: rotes Band, weit ausladender Teller, Lackschirm, Goldkordel & Stern
            var cap = BlockoutKit.Group(head, "OfficerCap", new Vector3(0f, 0.19f, 0.01f));
            cap.localEulerAngles = new Vector3(-8f, 0f, 0f);
            LookDevKit.Cyl(cap, "CapBand", new Vector3(0f, 0.015f, 0f), 0.262f, 0.09f, trim, null, false, 40);
            LookDevKit.Cyl(cap, "CapLining", new Vector3(0f, -0.031f, 0f), 0.25f, 0.006f, leather, null, false, 32);
            Part(cap, "CapCrown", DirectorModel.CapCrownMesh(), capGreen, null, new Vector3(-5f, 0f, 0f), true);
            Part(cap, "CapPiping", DirectorModel.CapPipingMesh(), trim, null, new Vector3(-5f, 0f, 0f));
            Part(cap, "CapVisor", DirectorModel.VisorMesh(), boot, new Vector3(0f, -0.02f, 0f));
            Part(cap, "CapCord", LookDevKit.Ring(0.255f, 0.272f, 0.016f, 40), gold, new Vector3(0f, -0.018f, 0f));
            Part(cap, "CapStar", star, gold, new Vector3(0f, 0.062f, 0.272f), new Vector3(-14f, 0f, 0f)).transform.localScale = Vector3.one * 0.062f;
            Part(cap, "CapStarRed", star, trim, new Vector3(0f, 0.062f, 0.282f), new Vector3(-14f, 0f, 0f)).transform.localScale = Vector3.one * 0.04f;

            Part(head, "Moustache", DirectorModel.MoustacheMesh(), hair);

            // Buschige Brauen (kippen bei Wut steil nach innen)
            var browL = BlockoutKit.Group(head, "BrowL", new Vector3(-0.095f, 0.128f, 0.232f));
            Part(browL, "Bar", DirectorModel.BrowMesh(), hair);
            var browR = BlockoutKit.Group(head, "BrowR", new Vector3(0.095f, 0.128f, 0.232f));
            Part(browR, "Bar", DirectorModel.BrowMesh(), hair);

            // Mund unter dem Bart (reißt beim Brüllen weit auf), Zähne mit einem Goldzahn
            var mouth = BlockoutKit.Group(head, "Mouth", new Vector3(0f, -0.168f, 0.222f));
            var open = BlockoutKit.Sphere(mouth, "Open", Vector3.zero, 0.05f, mouthDark, false);
            open.transform.localScale = new Vector3(0.13f, 0.034f, 0.05f);
            LookDevKit.Box(mouth, "Teeth", new Vector3(0f, 0.008f, 0.02f), new Vector3(0.074f, 0.007f, 0.01f), white, null, false);
            LookDevKit.Box(mouth, "GoldTooth", new Vector3(0.022f, -0.001f, 0.027f), new Vector3(0.042f, 0.028f, 0.016f), gold, null, false);

            // Pulsierende rote Wut-Ader an der Schläfe (sichtbar ab Wut > 35 %)
            var vein = BlockoutKit.Group(head, "AngerVein", new Vector3(0.185f, 0.11f, 0.165f));
            vein.localEulerAngles = new Vector3(0f, 45f, 0f);
            LookDevKit.Box(vein, "V1", Vector3.zero, new Vector3(0.055f, 0.016f, 0.015f), veinMat, new Vector3(0f, 0f, 45f), false);
            LookDevKit.Box(vein, "V2", Vector3.zero, new Vector3(0.055f, 0.016f, 0.015f), veinMat, new Vector3(0f, 0f, -45f), false);
            vein.gameObject.SetActive(false);

            // Dampf aus den Ohren bei hoher Wut
            var steam = LookDevChamberFx.Emitter(head, "AngerSteam", new Vector3(0f, 0.02f, 0f), L.Steam,
                new Color(1f, 0.92f, 0.9f, 0.7f), 0.7f, 1.2f, 0.45f, 0.95f, 0.1f, 0.24f, 0.15f, ParticleSystemShapeType.Box, new Vector3(0.6f, 0.05f, 0.05f), 0f);

            // Vor Outfit, damit die neuen Ärmelteile beim Umfärben der Uniform mitmachen
            var mutation = dummy ? null : HumanMutationModel.Build(root, root, body, head, armL, armR, 0.5f, uniform, face, new Vector3(0.1f, 0.36f, 0.02f));
            Outfit(root, uniform, coatDark, capGreen, pants, trim);
            if (dummy)
            {
                foreach (var t in head.GetComponentsInChildren<Transform>(true))
                    if (t != null && System.Array.IndexOf(LivingParts, t.name) >= 0) Object.DestroyImmediate(t.gameObject);
                return;
            }

            var skinRenderers = new[]
            {
                faceGo.GetComponent<Renderer>(), noseGo.GetComponent<Renderer>(),
                earL.GetComponent<Renderer>(), earR.GetComponent<Renderer>(),
                handL.GetComponent<Renderer>(), handR.GetComponent<Renderer>(),
                lids[0].GetComponent<Renderer>(), lids[1].GetComponent<Renderer>()
            };

            // Grüne Wolke aus dem Hosenboden, er dreht sie dem Spieler zu (HumanSide.FartAt)
            var cloud = LookDevChamberFx.Emitter(body, "FartCloud", new Vector3(0f, 0.85f, -0.3f), L.Steam,
                new Color(0.5f, 0.85f, 0.16f, 0.85f), 1.6f, 3.4f, 0.4f, 2.2f, 0.3f, 0.6f, -0.04f, ParticleSystemShapeType.Cone, new Vector3(0.12f, 0f, 0f), 2.8f);
            cloud.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            var cone = cloud.shape;
            cone.angle = 50f;
            var slow = cloud.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.limit = 0.25f;
            slow.dampen = 0.06f;
            mutation.SetupSway(sway, head, cloud);
            var neck = SpiceParts(body, head, mutation, face, hair, gold, trim);
            // Der Giraffenhals läuft mit dem Gesicht rot an
            System.Array.Resize(ref skinRenderers, skinRenderers.Length + 1);
            skinRenderers[skinRenderers.Length - 1] = neck;
            var ctrl = root.gameObject.AddComponent<UpperDirectorController>();
            ctrl.Setup(body, head, armL, armR, legL, legR, browL, browR, mouth, vein.gameObject, steam, skinRenderers, lids);
            Props(root, body, head, armR, ctrl, mutation, boot, leather, gold, trim, white, pupil);
            root.gameObject.AddComponent<DirectorPoke>();
        }

        /// <summary>Weitere Folgen des Serums im Kaviar (D266): Riesennase, Rauschebart, Giraffenhals, Sprungfeder, Propeller.</summary>
        static Renderer SpiceParts(Transform body, Transform head, HumanMutation mutation, Material skin, Material hair, Material gold, Material red)
        {
            GameObject Obj(Transform p, string name, Mesh mesh, Material mat, Vector3 pos, Vector3? euler = null) => LookDevKit.Obj(p, name, mesh, pos, mat, euler, false, false);
            var noseRed = BlockoutKit.Mat("LD_DirNoseRed", M.Hex("#D9604A"), 0f, 0.55f);
            var steel = BlockoutKit.Mat("LD_DirSpring", M.Hex("#9AA0A6"), 0.8f, 0.6f);

            var nose = BlockoutKit.Group(head, "SpiceNose", new Vector3(0f, -0.02f, 0.25f));
            BlockoutKit.Sphere(nose, "Bulb", new Vector3(0f, -0.03f, 0.2f), 0.2f, noseRed, false).transform.localScale = new Vector3(0.3f, 0.29f, 0.46f);
            foreach (float side in new[] { -1f, 1f })
                BlockoutKit.Sphere(nose, "Wing", new Vector3(0.105f * side, -0.07f, 0.1f), 0.1f, noseRed, false).transform.localScale = new Vector3(0.15f, 0.14f, 0.2f);
            mutation.AddPart("bigNose", nose);

            // Bart aus spitz zulaufenden Strähnen bis über den Gürtel
            var beard = BlockoutKit.Group(head, "SpiceBeard", new Vector3(0f, -0.16f, 0.2f));
            var lock1 = LookDevKit.Lathe("DirBeardLock", new[] { new Vector2(0.001f, -0.95f), new Vector2(0.035f, -0.8f), new Vector2(0.075f, -0.5f), new Vector2(0.095f, -0.18f), new Vector2(0.075f, 0f), new Vector2(0.001f, 0.05f) }, 10);
            for (int i = 0; i < 9; i++)
            {
                float a = (i - 4) / 4f;
                var strand = Obj(beard, "Lock", lock1, hair, new Vector3(a * 0.19f, Mathf.Abs(a) * 0.07f, 0.1f - Mathf.Abs(a) * 0.12f + (i % 2) * 0.035f), new Vector3(-33f + Mathf.Abs(a) * 8f, 0f, a * 13f));
                strand.transform.localScale = new Vector3(1f, 1.05f - Mathf.Abs(a) * 0.4f, 0.8f);
            }
            mutation.AddPart("beard", beard);

            // Hals und Feder sind 1 m hoch, HumanMutation streckt sie bis zum Kopf
            var neckFoot = new Vector3(0f, 1.7f, 0.03f);
            var neck = BlockoutKit.Group(body, "SpiceNeck", neckFoot);
            var neckSkin = LookDevKit.Cyl(neck, "Neck", new Vector3(0f, 0.5f, 0f), 0.13f, 1f, skin, null, false, 20);
            mutation.AddPart("longNeck", neck);
            var spring = BlockoutKit.Group(body, "SpiceSpring", neckFoot);
            var coil = new List<CombineInstance>();
            var bit = LookDevKit.Cylinder(0.02f, 0.075f, 6);
            const int Turns = 6, Steps = 14;
            for (int i = 0; i < Turns * Steps; i++)
            {
                float a = i * Mathf.PI * 2f / Steps;
                coil.Add(new CombineInstance { mesh = bit, transform = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.14f, i / (float)(Turns * Steps), Mathf.Sin(a) * 0.14f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(90f, 0f, 0f), Vector3.one) });
            }
            Obj(spring, "Coil", DirectorModel.Combine("Dir_SpiceSpring", coil), steel, Vector3.zero);
            mutation.AddPart("spring", spring);

            var prop = BlockoutKit.Group(head, "SpicePropeller", new Vector3(0f, 0.34f, 0f));
            LookDevKit.Cyl(prop, "Shaft", new Vector3(0f, 0.08f, 0f), 0.02f, 0.2f, gold, null, false, 10);
            BlockoutKit.Sphere(prop, "Hub", new Vector3(0f, 0.18f, 0f), 0.045f, gold, false);
            foreach (float side in new[] { -1f, 1f })
                LookDevKit.Box(prop, "Blade", new Vector3(0.28f * side, 0.18f, 0f), new Vector3(0.5f, 0.014f, 0.11f), red, new Vector3(16f * side, 0f, 0f), false);
            mutation.AddPart("propeller", prop);
            return neckSkin.GetComponent<Renderer>();
        }

        /// <summary>Requisiten für DirectorActs (D242): Wurfgeschosse, Telefon ohne Anschluss, Schnarchblase, Folgen des Serums im Kaviar.</summary>
        static void Props(Transform root, Transform body, Transform head, Transform armR, UpperDirectorController ctrl, HumanMutation mutation,
            Material boot, Material leather, Material gold, Material trim, Material white, Material black)
        {
            var paper = BlockoutKit.Mat("LD_KomPaper", M.Hex("#E9DFC4"), 0f, 0.1f);
            var phoneRed = BlockoutKit.Mat("LD_DirPhone", M.Hex("#B3140F"), 0f, 0.8f);
            var sweat = BlockoutKit.Transparent("LD_DirSweat", new Color(0.7f, 0.88f, 1f, 0.6f), 0.95f);
            var udderPink = BlockoutKit.Mat("LD_DirUdder", M.Hex("#E89A9E"), 0f, 0.4f);
            var horn = BlockoutKit.Mat("LD_DirHorn", M.Hex("#E3D6B8"), 0f, 0.45f);
            var beakYellow = BlockoutKit.Mat("LD_DirBeak", M.Hex("#E8961E"), 0f, 0.5f);
            GameObject Part(Transform p, string name, Mesh mesh, Material mat, Vector3 pos, Vector3? euler = null) => LookDevKit.Obj(p, name, mesh, pos, mat, euler, false, false);

            // Wurfgeschosse als ausgeschaltete Vorlagen
            var store = BlockoutKit.Group(root, "Throwables", Vector3.zero);
            var tBoot = BlockoutKit.Group(store, "ThrowBoot", Vector3.zero);
            Part(tBoot, "Boot", DirectorModel.BootMesh(), boot, new Vector3(0f, 0.55f, -0.05f));
            var tFile = BlockoutKit.Group(store, "ThrowFile", Vector3.zero);
            LookDevKit.Box(tFile, "Cover", Vector3.zero, new Vector3(0.26f, 0.34f, 0.075f), trim, null, false);
            LookDevKit.Box(tFile, "Pages", new Vector3(0.006f, 0f, 0f), new Vector3(0.262f, 0.32f, 0.055f), paper, null, false);
            LookDevKit.Box(tFile, "Label", new Vector3(-0.131f, 0.05f, 0f), new Vector3(0.004f, 0.14f, 0.045f), white, null, false);
            var tTin = BlockoutKit.Group(store, "ThrowTin", Vector3.zero);
            LookDevKit.Cyl(tTin, "Tin", Vector3.zero, 0.13f, 0.08f, gold, null, false, 28);
            LookDevKit.Cyl(tTin, "Lid", new Vector3(0f, 0.043f, 0f), 0.122f, 0.012f, black, null, false, 28);
            Part(tTin, "Star", DirectorModel.StarMesh(), trim, new Vector3(0f, 0.052f, 0f), new Vector3(-90f, 0f, 0f)).transform.localScale = Vector3.one * 0.06f;
            foreach (Transform t in store) t.gameObject.SetActive(false);
            var hand = BlockoutKit.Group(armR, "ThrowHand", new Vector3(0f, -0.74f, 0.05f));

            // Hörer am Ohr mit baumelndem Kabel: Der Stecker steckt nirgends
            var phone = BlockoutKit.Group(head, "Phone", new Vector3(0.29f, -0.04f, 0.07f));
            LookDevKit.Box(phone, "Handle", new Vector3(0.035f, 0f, 0f), new Vector3(0.04f, 0.26f, 0.05f), phoneRed, new Vector3(24f, 0f, 0f), false);
            BlockoutKit.Sphere(phone, "Ear", new Vector3(0.01f, 0.12f, -0.05f), 0.055f, phoneRed, false);
            BlockoutKit.Sphere(phone, "Mic", new Vector3(0.01f, -0.12f, 0.055f), 0.055f, phoneRed, false);
            for (int i = 0; i < 16; i++)
                BlockoutKit.Sphere(phone, "Cord", new Vector3(0.05f + Mathf.Sin(i * 1.9f) * 0.022f, -0.17f - i * 0.03f, 0.07f + Mathf.Cos(i * 1.9f) * 0.022f), 0.013f, black, false);
            LookDevKit.Box(phone, "Plug", new Vector3(0.05f, -0.68f, 0.07f), new Vector3(0.05f, 0.06f, 0.035f), white, null, false);
            foreach (float x in new[] { -0.012f, 0.012f })
                LookDevKit.Box(phone, "Pin", new Vector3(0.05f + x, -0.725f, 0.07f), new Vector3(0.007f, 0.035f, 0.007f), gold, null, false);
            foreach (var p in new[] { new Vector3(-0.42f, 0.2f, 0.16f), new Vector3(-0.2f, 0.17f, 0.2f), new Vector3(-0.48f, 0.05f, 0.12f) })
                BlockoutKit.Sphere(phone, "Sweat", p, 0.02f, sweat, false).transform.localScale = new Vector3(0.03f, 0.05f, 0.03f);
            phone.gameObject.SetActive(false);

            var bubble = BlockoutKit.Group(head, "NapBubble", new Vector3(0.03f, -0.075f, 0.33f));
            BlockoutKit.Sphere(bubble, "Bubble", new Vector3(0.03f, -0.03f, 0.08f), 0.11f, sweat, false);
            bubble.gameObject.SetActive(false);

            // Laktation: Euter unter dem Bauch
            var udder = BlockoutKit.Group(body, "SpiceUdder", new Vector3(0f, 0.8f, 0.44f));
            Part(udder, "Udder", DirectorModel.UdderMesh(), udderPink, Vector3.zero);
            // Stabilität: Schnabel über der Nase
            var beak = BlockoutKit.Group(head, "SpiceBeak", new Vector3(0f, -0.05f, 0.27f));
            Part(beak, "Beak", DirectorModel.BeakMesh(), beakYellow, Vector3.zero);
            BlockoutKit.Sphere(beak, "Wattle", new Vector3(0f, -0.19f, 0.07f), 0.05f, trim, false).transform.localScale = new Vector3(0.07f, 0.14f, 0.05f);
            // Hörner gehören zum Euter, sitzen aber am Kopf: eigener Knoten, den das Euter mitschaltet
            foreach (float side in new[] { -1f, 1f })
                Part(udder, "Horn", DirectorModel.HornMesh(side), horn, new Vector3(0f, 1.175f, -0.4f));
            mutation.AddPart("udder", udder);
            mutation.AddPart("beak", beak);

            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            ctrl.SetupProps(phone.gameObject, bubble);
            root.gameObject.AddComponent<DirectorActs>().Setup(hand,
                new[] { tBoot.gameObject, tFile.gameObject, tTin.gameObject }, mutation);
        }

        /// <summary>Ordnet alle Stoffteile über ihr Material den Kleidungsstücken zu (sideRooms.wardrobe).</summary>
        static void Outfit(Transform root, Material uniform, Material coatDark, Material cap, Material pants, Material trim)
        {
            var pieces = new System.Collections.Generic.List<DirectorOutfit.Piece>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                string part = m == uniform || m == coatDark ? "coat" : m == cap ? "cap" : m == pants ? "pants" : m == trim ? "trim" : null;
                if (part != null) pieces.Add(new DirectorOutfit.Piece { part = part, shade = m == coatDark ? 0.68f : 1f, renderer = r, original = m });
            }
            root.gameObject.AddComponent<DirectorOutfit>().Setup(uniform, pieces.ToArray());
        }
    }
}
