using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lustige Mutation an einem Menschen (Direktor oder Kommissar, D244): schrumpfen, Riesenkopf, Gummiarme, Muskelarme, Zusatzarme,
    /// Stielaugen oder Tierteile. Es ist immer nur eine zu sehen, auch im Gruselmodus. Den Riesenkopf setzt die Figur selbst über HeadScale um.
    /// Der Direktor bekommt dazu eine Nebenwirkung in der Bewegung oder der Hautfarbe (D266).
    /// </summary>
    public class HumanMutation : MonoBehaviour
    {
        [SerializeField] Transform sizeRoot;
        [SerializeField] Transform[] arms = new Transform[0];
        [SerializeField] float sleeveLength = 0.5f;
        /// <summary>Teile je Mutation (gleiche Reihenfolge, eine Id darf mehrfach vorkommen).</summary>
        [SerializeField] string[] partIds = new string[0];
        [SerializeField] Transform[] parts = new Transform[0];

        [Header("Nur beim Direktor (D266)")]
        [SerializeField] Transform sway;
        [SerializeField] Transform head;
        [SerializeField] ParticleSystem fartCloud;
        [SerializeField] int fartPuffs = 34;

        string wanted;
        string side;
        int lastBeat = -1;
        Vector3 headRest;
        /// <summary>Größe der Figur ohne Mutation (der Direktor ist größer als 1).</summary>
        Vector3 sizeRest;
        float k;
        Vector3[] partSize;
        Quaternion[] partRot;
        readonly List<(Transform t, Vector3 pos, bool sleeve)> armParts = new List<(Transform, Vector3, bool)>();

        HumanMutationsConfig C => GameManager.Instance.Config.humanMutations;

        /// <summary>Was gerade zu sehen ist (Id) oder null.</summary>
        public string Current { get; private set; }
        public float HeadScale => Current == "bigHead" ? Mathf.LerpUnclamped(1f, C.bigHeadScale, Pop) : 1f;
        public float VoicePitch => Current == "tiny" ? C.tinyVoicePitch : 1f;
        /// <summary>Hält die Nebenwirkung an, solange er liegt oder schläft.</summary>
        public bool Still { get; set; }
        /// <summary>Hautfarbe der Nebenwirkung, Deckkraft = Stärke.</summary>
        public Color SkinTint
        {
            get
            {
                if (side != HumanSide.Rainbow || Current == null) return Color.clear;
                var c = Color.HSVToRGB(Mathf.Repeat(GameManager.Instance.State.playTime * C.rainbowSpeed, 1f), 0.7f, 0.9f);
                c.a = 0.85f * Mathf.Clamp01(k);
                return c;
            }
        }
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

        /// <summary>Gelenke für Nebenwirkungen: sway bewegt den ganzen Körper, head hebt sich bei langem Hals und Sprungfeder.</summary>
        public void SetupSway(Transform swayNode, Transform headNode, ParticleSystem cloud)
        {
            fartCloud = cloud;
            sway = swayNode;
            head = headNode;
        }

        public void AddPart(string id, Transform part)
        {
            partIds = new List<string>(partIds) { id }.ToArray();
            parts = new List<Transform>(parts) { part }.ToArray();
            part.gameObject.SetActive(false);
        }

        /// <summary>Mutation zeigen, null = wieder normal. Eine alte schrumpft zuerst weg.</summary>
        public void Show(string id, bool atOnce = false, string sideEffect = null)
        {
            wanted = id;
            if (id != null) side = sideEffect;
            lastBeat = -1;
            if (!atOnce) return;
            Switch(id);
            k = id != null ? 1f : 0f;
            Apply();
        }

        void Awake()
        {
            sizeRest = sizeRoot.localScale;
            if (head != null) headRest = head.localPosition;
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
            Apply();
        }

        /// <summary>Hebt den Kopf: Giraffenhals ruhig, Sprungfeder federt ständig.</summary>
        float HeadLift(float time) => Current switch
        {
            "longNeck" => C.neckLift * Pop,
            "spring" => C.springLift * Pop * (1f + Mathf.Sin(time * 7f) * 0.35f),
            _ => 0f
        };

        void Apply()
        {
            float time = GameManager.Instance.State.playTime;
            sizeRoot.localScale = Vector3.Scale(sizeRest, Current == "round"
                ? Vector3.LerpUnclamped(Vector3.one, new Vector3(C.roundScale, 0.94f, C.roundScale), Pop)
                : Vector3.one * (Current == "tiny" ? Mathf.LerpUnclamped(1f, C.tinyScale, Pop) : 1f));
            if (sway != null) Sway(time);
            float lift = HeadLift(time);
            if (head != null) head.localPosition = headRest + Vector3.up * lift;
            float stretch = ArmScale;
            foreach (var (t, pos, sleeve) in armParts)
            {
                if (t == null) continue;
                if (sleeve) t.localScale = new Vector3(1f, stretch, 1f);
                else t.localPosition = pos + Vector3.down * ((stretch - 1f) * sleeveLength);
            }
            for (int i = 0; i < parts.Length; i++)
            {
                if (partIds[i] != Current) continue;
                float size = Pop;
                if (Current == "muscles") size *= 1f + Mathf.Max(0f, Mathf.Sin(time * 5f + i * 2.4f)) * 0.22f;
                else if (Current == "extraArms") parts[i].localRotation = partRot[i] * Quaternion.Euler(-55f + Mathf.Sin(time * 4f + i * 2f) * 40f, 0f, 0f);
                else if (Current == "extraEyes") parts[i].localRotation = partRot[i] * Quaternion.Euler(Mathf.Sin(time * 3f + i * 1.7f) * 16f, 0f, Mathf.Sin(time * 2.3f + i * 2.6f) * 16f);
                else if (Current == "bigNose") parts[i].localRotation = partRot[i] * Quaternion.Euler(Mathf.Sin(time * 6f) * 5f, Mathf.Sin(time * 4.3f) * 7f, 0f);
                else if (Current == "beard") parts[i].localRotation = partRot[i] * Quaternion.Euler(Mathf.Sin(time * 2.1f) * 4f, 0f, Mathf.Sin(time * 1.6f) * 5f);
                else if (Current == "propeller") parts[i].localRotation = partRot[i] * Quaternion.Euler(0f, time * 1100f % 360f, 0f);
                parts[i].localScale = partSize[i] * Mathf.Max(0.001f, size);
                // Hals und Feder reichen genau bis zum Kopf (Teile sind 1 m hoch gebaut)
                if (Current == "longNeck" || Current == "spring") parts[i].localScale = new Vector3(partSize[i].x, Mathf.Max(0.001f, lift + 0.1f), partSize[i].z);
            }
        }

        /// <summary>Ganzkörper-Bewegung: schweben, Kreisel, Schluckauf oder Pups-Antrieb. Endet immer in der Ruhelage.</summary>
        void Sway(float time)
        {
            float on = Still ? 0f : Mathf.Clamp01(k);
            var pos = Vector3.zero;
            var rot = Vector3.zero;
            var size = Vector3.one;
            if (Current == "propeller")
            {
                pos.y = (C.hoverHeight + Mathf.Sin(time * 2.2f) * 0.07f) * on;
                rot = new Vector3(Mathf.Sin(time * 1.3f) * 5f, 0f, Mathf.Sin(time * 1.7f) * 7f) * on;
            }
            if (Current != null && on > 0f && side != null && side != HumanSide.Rainbow)
            {
                int beat = (int)(time / C.sideEverySec);
                // u läuft während der Einlage von 0 nach 1, danach Pause bis zum nächsten Takt
                float u = time % C.sideEverySec / HumanSide.Length(side);
                float cueAt = side == HumanSide.Fart ? HumanSide.FartAt : 0f;
                if (beat != lastBeat && u >= cueAt)
                {
                    lastBeat = beat;
                    if (u < cueAt + 0.3f) Cue();
                }
                if (u < 1f)
                {
                    float arc = Mathf.Sin(u * Mathf.PI);
                    if (side == HumanSide.Spin) rot.y += Mathf.SmoothStep(0f, 1f, u) * 1080f;
                    else if (side == HumanSide.Hiccup)
                    {
                        pos.y += arc * 0.22f * on;
                        size = new Vector3(1f - arc * 0.1f, 1f + arc * 0.14f, 1f - arc * 0.1f);
                    }
                    else if (side == HumanSide.Fart)
                    {
                        // Hintern zum Zuschauer drehen, abheben, zurückdrehen
                        float turn = Mathf.SmoothStep(0f, 1f, u / HumanSide.FartAt) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.25f);
                        float push = Mathf.Sin(Mathf.Clamp01((u - HumanSide.FartAt) / 0.42f) * Mathf.PI);
                        rot.y += turn * 150f * on;
                        rot.x += (turn * 14f + push * 14f) * on;
                        pos.y += push * 0.5f * on;
                    }
                }
            }
            sway.localPosition = pos;
            sway.localEulerAngles = rot;
            sway.localScale = size;
        }

        void Cue()
        {
            var audio = AudioService.Instance;
            var at = transform.position + Vector3.up * 1.5f;
            if (side == HumanSide.Spin) audio?.PlayAt("whoosh", at, 0.8f, 0.9f);
            else if (side == HumanSide.Hiccup) audio?.PlayAt("director_grunt", at, 1.9f, 0.9f);
            else if (side == HumanSide.Fart)
            {
                audio?.PlayAt("act_fart", at, 0.8f, 1f);
                if (fartCloud != null) fartCloud.Emit(fartPuffs);
            }
        }
    }
}
