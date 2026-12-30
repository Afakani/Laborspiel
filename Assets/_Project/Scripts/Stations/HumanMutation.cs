using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lustige Mutation an einem Menschen (Direktor oder Kommissar, D244): schrumpfen, Riesenkopf, Gummiarme, Muskelarme, Zusatzarme,
    /// Stielaugen oder Tierteile. Es ist immer nur eine zu sehen, auch im Gruselmodus. Den Riesenkopf setzt die Figur selbst über HeadScale um.
    /// </summary>
    public class HumanMutation : MonoBehaviour
    {
        [SerializeField] Transform sizeRoot;
        [SerializeField] Transform[] arms = new Transform[0];
        [SerializeField] float sleeveLength = 0.5f;
        /// <summary>Teile je Mutation (gleiche Reihenfolge, eine Id darf mehrfach vorkommen).</summary>
        [SerializeField] string[] partIds = new string[0];
        [SerializeField] Transform[] parts = new Transform[0];

        string wanted;
        float k;
        Vector3[] partSize;
        Quaternion[] partRot;
        readonly List<(Transform t, Vector3 pos, bool sleeve)> armParts = new List<(Transform, Vector3, bool)>();

        HumanMutationsConfig C => GameManager.Instance.Config.humanMutations;

        /// <summary>Was gerade zu sehen ist (Id) oder null.</summary>
        public string Current { get; private set; }
        public float HeadScale => Current == "bigHead" ? Mathf.LerpUnclamped(1f, C.bigHeadScale, Pop) : 1f;
        public float VoicePitch => Current == "tiny" ? C.tinyVoicePitch : 1f;
        /// <summary>1 = normale Arme.</summary>
        public float ArmScale => Current == "longArms" ? Mathf.LerpUnclamped(1f, C.longArmScale, Pop) : 1f;
        /// <summary>Wächst mit etwas Überschwingen heraus.</summary>
        float Pop => k + Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * 0.35f;

        public void Setup(Transform size, Transform[] armPivots, float sleeve)
        {
            sizeRoot = size;
            arms = armPivots;
            sleeveLength = sleeve;
        }

        public void AddPart(string id, Transform part)
        {
            partIds = new List<string>(partIds) { id }.ToArray();
            parts = new List<Transform>(parts) { part }.ToArray();
            part.gameObject.SetActive(false);
        }

        /// <summary>Mutation zeigen, null = wieder normal. Eine alte schrumpft zuerst weg.</summary>
        public void Show(string id, bool atOnce = false)
        {
            wanted = id;
            if (!atOnce) return;
            Switch(id);
            k = id != null ? 1f : 0f;
        }

        void Awake()
        {
            partSize = System.Array.ConvertAll(parts, p => p.localScale);
            partRot = System.Array.ConvertAll(parts, p => p.localRotation);
            foreach (var arm in arms)
                foreach (Transform c in arm)
                    armParts.Add((c, c.localPosition, c.name == "Sleeve"));
        }

        void Switch(string id)
        {
            Current = id;
            k = 0f;
            for (int i = 0; i < parts.Length; i++) parts[i].gameObject.SetActive(partIds[i] == id);
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || Current == null && wanted == null) return;
            float step = gm.Clock.DeltaTime / Mathf.Max(0.1f, C.growSec);
            if (Current != wanted)
            {
                k -= step * 2f;
                if (k <= 0f) Switch(wanted);
            }
            else k = Mathf.Min(1f, k + step);
            k = Mathf.Max(0f, k);

            sizeRoot.localScale = Vector3.one * (Current == "tiny" ? Mathf.LerpUnclamped(1f, C.tinyScale, Pop) : 1f);
            float stretch = ArmScale;
            foreach (var (t, pos, sleeve) in armParts)
            {
                if (t == null) continue;
                if (sleeve) t.localScale = new Vector3(1f, stretch, 1f);
                else t.localPosition = pos + Vector3.down * ((stretch - 1f) * sleeveLength);
            }
            float time = gm.State.playTime;
            for (int i = 0; i < parts.Length; i++)
            {
                if (partIds[i] != Current) continue;
                float size = Pop;
                if (Current == "muscles") size *= 1f + Mathf.Max(0f, Mathf.Sin(time * 5f + i * 2.4f)) * 0.22f;
                else if (Current == "extraArms") parts[i].localRotation = partRot[i] * Quaternion.Euler(-55f + Mathf.Sin(time * 4f + i * 2f) * 40f, 0f, 0f);
                else if (Current == "extraEyes") parts[i].localRotation = partRot[i] * Quaternion.Euler(Mathf.Sin(time * 3f + i * 1.7f) * 16f, 0f, Mathf.Sin(time * 2.3f + i * 2.6f) * 16f);
                parts[i].localScale = partSize[i] * Mathf.Max(0.001f, size);
            }
        }
    }
}
