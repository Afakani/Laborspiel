using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>Teile für die Mutationen von Direktor und Kommissar (D244): Muskeln unter dem Ärmel, ein zweites Armpaar und Stielaugen.</summary>
    public static class HumanMutationModel
    {
        /// <param name="stalkFoot">Ansatz der Stielaugen am Kopf (rechte Seite)</param>
        public static HumanMutation Build(Transform root, Transform sizeRoot, Transform torso, Transform head, Transform armL, Transform armR, float sleeveLength,
            Material coat, Material skin, Vector3 stalkFoot)
        {
            var m = root.gameObject.AddComponent<HumanMutation>();
            m.Setup(sizeRoot, new[] { armL, armR }, sleeveLength);
            var white = BlockoutKit.Mat("LD_DirLens", LabMaterials.Hex("#EEF3F8"), 0f, 0.85f);
            var pupil = BlockoutKit.Mat("LD_DirPupil", LabMaterials.Hex("#111111"), 0f, 0.7f);

            foreach (float side in new[] { -1f, 1f })
            {
                var arm = side < 0f ? armL : armR;
                // Zweites Armpaar unter dem ersten, Kopie von Ärmel und Hand
                var extra = BlockoutKit.Group(torso, "ExtraArm", arm.localPosition + new Vector3(-0.06f * side, -0.3f, 0.06f));
                extra.localEulerAngles = new Vector3(0f, 0f, 28f * side);
                foreach (var name in new[] { "Sleeve", "Hand" })
                {
                    var from = arm.Find(name);
                    var copy = Object.Instantiate(from.gameObject, extra);
                    copy.name = name;
                    copy.transform.localPosition = from.localPosition;
                    copy.transform.localRotation = from.localRotation;
                    copy.transform.localScale = from.localScale;
                }
                extra.localScale = Vector3.one * 0.85f;

                // Bizeps, Schulter und Unterarm wölben sich unter dem Ärmel
                var muscle = BlockoutKit.Group(arm, "Muscles", new Vector3(0f, -0.2f, 0f));
                void Bulge(string name, Vector3 pos, Vector3 size) =>
                    BlockoutKit.Sphere(muscle, name, pos + Vector3.up * 0.2f, 0.1f, coat, false).transform.localScale = size;
                Bulge("Shoulder", new Vector3(0.02f * side, 0f, 0f), new Vector3(0.3f, 0.27f, 0.3f));
                Bulge("Biceps", new Vector3(0f, -0.21f, 0.05f), new Vector3(0.27f, 0.32f, 0.3f));
                Bulge("Forearm", new Vector3(0f, -0.42f, 0.02f), new Vector3(0.21f, 0.25f, 0.22f));
                m.AddPart("muscles", muscle);
                m.AddPart("extraArms", extra);

                // Auge am Stiel, wie bei einer Schnecke
                var stalk = BlockoutKit.Group(head, "EyeStalk", new Vector3(stalkFoot.x * side, stalkFoot.y, stalkFoot.z));
                stalk.localEulerAngles = new Vector3(10f, 0f, -16f * side);
                LookDevKit.Cyl(stalk, "Stalk", new Vector3(0f, 0.12f, 0f), 0.02f, 0.26f, skin, null, false, 12);
                BlockoutKit.Sphere(stalk, "Ball", new Vector3(0f, 0.29f, 0f), 0.068f, white, false);
                BlockoutKit.Sphere(stalk, "StalkPupil", new Vector3(-0.012f * side, 0.285f, 0.052f), 0.027f, pupil, false);
                m.AddPart("extraEyes", stalk);
            }
            return m;
        }
    }
}
