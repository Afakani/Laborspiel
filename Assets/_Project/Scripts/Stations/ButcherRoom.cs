using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Schlachtungskammer am Bandende (D256): Glastür, Schlächter mit Axt, Spritzer auf der Scheibe und Scheibenwischer.
    /// Die Kammer meldet, wann das Tier durch die Tür will, wann ausgeholt und wann zugeschlagen wird; gebucht wird beim Schlag.
    /// Für jedes verarbeitete Tier hängt danach eine Wurst mehr an der Stange.
    /// </summary>
    public class ButcherRoom : MonoBehaviour
    {
        enum Phase { Rest, Windup, Ready, Strike, Recover }

        /// <summary>Lage der Axt: Stielende, Neigung um X und wie fest die linke Hand mit zugreift (0 hängt herab).</summary>
        [System.Serializable]
        public struct AxePose
        {
            public Vector3 pos;
            public float angle, grip;
            public AxePose(Vector3 pos, float angle, float grip) { this.pos = pos; this.angle = angle; this.grip = grip; }
        }

        /// <summary>Ein Arm aus zwei Knochen und Faust; die Faust sitzt am Stiel, der Ellbogen folgt.</summary>
        [System.Serializable]
        public struct Arm
        {
            public Transform upper, lower, fist;
            public Vector3 shoulder;
            public float length;
        }

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int AmountId = Shader.PropertyToID("_Amount");
        static readonly int WipeId = Shader.PropertyToID("_Wipe");
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int DripId = Shader.PropertyToID("_Drip");

        [SerializeField] Transform door;
        [SerializeField] Transform wiper;
        [SerializeField] Renderer splat;
        [SerializeField] Transform body;
        [SerializeField] Transform axe;
        [SerializeField] Transform head;
        [SerializeField] Arm right, left;
        [SerializeField] GameObject[] sausages = new GameObject[0];
        [SerializeField] float doorLift = 2.35f;
        // Haltungen der Axt im Raum des Oberkörpers: geschultert, über dem Kopf, zugeschlagen
        [SerializeField] AxePose rest = new AxePose(new Vector3(0.33f, 0.18f, 0.67f), -130f, 0f);
        [SerializeField] AxePose up = new AxePose(new Vector3(0f, 0.86f, 0f), -122f, 1f);
        [SerializeField] AxePose down = new AxePose(new Vector3(0f, 0.65f, 0f), 20f, 1f);
        [SerializeField] float coverSec = 0.1f;
        [SerializeField] Color splatColor = new Color(0.62f, 0.02f, 0.015f);
        [SerializeField] Color slimeColor = new Color(0.16f, 0.5f, 0.06f);

        Phase phase;
        float time;
        AxePose pose, poseFrom;
        float redTime = -1f;
        bool strikeWanted, hitReady, exploded, wipedBack;
        int sausageCount;
        Vector3 doorBase;
        Quaternion headBase;

        GameManager GM => GameManager.Instance;
        ButcherConfig C => GM.Config.butcher;

        /// <summary>Glastür 0 (zu) bis 1 (offen). Solange die Scheibe rot ist, bleibt sie zu.</summary>
        public float DoorOpen { get; private set; }
        public bool WantDoor { get; set; }
        /// <summary>Scheibe ist gerade bespritzt.</summary>
        public bool Red => redTime >= 0f;

        public void Setup(Transform doorPane, Transform wiperArm, Renderer splatQuad, Transform bodyT, Transform axeT, Transform headT, Arm rightArm, Arm leftArm, GameObject[] sausageRow)
        {
            door = doorPane;
            wiper = wiperArm;
            splat = splatQuad;
            body = bodyT;
            axe = axeT;
            head = headT;
            right = rightArm;
            left = leftArm;
            sausages = sausageRow;
            pose = rest;
            ApplyPose(0f);
        }

        void Awake()
        {
            doorBase = door.localPosition;
            headBase = head.localRotation;
            pose = rest;
            splat.enabled = false;
            foreach (var s in sausages) s.SetActive(false);
        }

        void OnEnable() => EventBus.Risk += OnRisk;
        void OnDisable() => EventBus.Risk -= OnRisk;

        /// <summary>Mut-Bonus verloren: Das Tier platzt, die Scheibe wird grün statt rot.</summary>
        void OnRisk(RiskEvent e)
        {
            if (e != RiskEvent.ProcessingExplosion || !Red) return;
            exploded = true;
            splat.material.SetColor(ColorId, slimeColor);
        }

        /// <summary>Axt heben, sobald das Tier hereinkommt.</summary>
        public void Raise()
        {
            if (phase != Phase.Rest && phase != Phase.Recover) return;
            strikeWanted = hitReady = false;
            Enter(Phase.Windup);
        }

        /// <summary>Zuschlagen, sobald die Axt oben ist.</summary>
        public void Strike()
        {
            Raise();
            strikeWanted = true;
        }

        /// <summary>Genau einmal wahr, wenn der Schlag sitzt und die Scheibe zu ist.</summary>
        public bool TakeHit()
        {
            bool h = hitReady;
            hitReady = false;
            return h;
        }

        /// <summary>Tier kommt doch nicht (Vorgang abgebrochen): Axt wieder auf die Schulter.</summary>
        public void Cancel()
        {
            if (phase == Phase.Windup || phase == Phase.Ready) Enter(Phase.Recover);
        }

        void Enter(Phase p)
        {
            phase = p;
            time = 0f;
            poseFrom = pose;
        }

        void Update()
        {
            if (GM == null) return;
            float dt = GM.Clock.DeltaTime;
            if (dt <= 0f) return;
            UpdateDoor(dt);
            UpdateSwing(dt);
            UpdateGlass(dt);
            Pose(dt);
        }

        void UpdateDoor(float dt)
        {
            float before = DoorOpen;
            DoorOpen = Mathf.MoveTowards(DoorOpen, WantDoor && !Red ? 1f : 0f, dt / Mathf.Max(0.05f, C.doorSec));
            if (before == DoorOpen) return;
            if (before <= 0f || before >= 1f) Sound("latch", 0.7f, 0.6f);
            door.localPosition = doorBase + Vector3.up * (Mathf.SmoothStep(0f, 1f, DoorOpen) * doorLift);
        }

        void UpdateSwing(float dt)
        {
            time += dt;
            switch (phase)
            {
                case Phase.Windup:
                    float k = Mathf.Clamp01(time / C.windupSec);
                    // Erst von der Schulter heben, dann über den Kopf in die Mitte, sonst ginge der Stiel durch die Kapuze
                    pose.pos = new Vector3(Mathf.Lerp(poseFrom.pos.x, up.pos.x, Ease((k - 0.35f) / 0.65f)),
                        Mathf.Lerp(poseFrom.pos.y, up.pos.y, Ease(k / 0.7f)), Mathf.Lerp(poseFrom.pos.z, up.pos.z, Ease(k)));
                    pose.angle = Mathf.Lerp(poseFrom.angle, up.angle, Ease(k)) + Mathf.Sin(k * Mathf.PI) * 14f;
                    pose.grip = Mathf.Lerp(poseFrom.grip, up.grip, Ease(k / 0.85f));
                    if (k >= 1f) Enter(Phase.Ready);
                    break;
                case Phase.Ready:
                    // Oben zittert die schwere Axt, dann geht es los
                    pose = up;
                    pose.angle += Mathf.Sin(time * 38f) * 1.3f;
                    if (!strikeWanted) time = 0f;
                    else if (time >= C.holdSec)
                    {
                        Sound("whoosh", 0.75f, 1f);
                        Enter(Phase.Strike);
                    }
                    break;
                case Phase.Strike:
                    float s = Mathf.Clamp01(time / C.strikeSec);
                    pose.pos = Vector3.Lerp(poseFrom.pos, down.pos, s * s);
                    pose.angle = Mathf.Lerp(poseFrom.angle, down.angle, s * s);
                    pose.grip = 1f;
                    if (s >= 1f && !Red) Hit();
                    if (redTime >= coverSec)
                    {
                        hitReady = true;
                        Enter(Phase.Recover);
                    }
                    break;
                case Phase.Recover:
                    float r = Mathf.Clamp01((time - 0.5f) / C.recoverSec);
                    // Axt vor dem Körper zur Seite, dann zurück auf die Schulter; die linke Hand lässt zuletzt los
                    pose.pos = new Vector3(Mathf.Lerp(poseFrom.pos.x, rest.pos.x, Ease(r / 0.45f)),
                        Mathf.Lerp(poseFrom.pos.y, rest.pos.y, Ease(r)), Mathf.Lerp(poseFrom.pos.z, rest.pos.z, Ease(r)));
                    pose.angle = Mathf.Lerp(poseFrom.angle, rest.angle, Ease(r));
                    pose.grip = Mathf.Lerp(poseFrom.grip, rest.grip, Ease((r - 0.35f) / 0.65f));
                    if (r >= 1f) Enter(Phase.Rest);
                    break;
                default:
                    pose = rest;
                    break;
            }
        }

        static float Ease(float k) => Mathf.SmoothStep(0f, 1f, k);

        void Hit()
        {
            strikeWanted = false;
            exploded = wipedBack = false;
            redTime = 0f;
            var m = splat.material;
            m.SetColor(ColorId, splatColor);
            m.SetFloat(SeedId, Random.value * 10f);
            m.SetFloat(WipeId, 0f);
            m.SetFloat(FadeId, 0f);
            splat.enabled = true;
            Sound("butcher_chop", 1f, 1f);
        }

        /// <summary>Scheibe: zuspritzen, herunterlaufen, dann wischt der Wischer einmal hin und einmal zurück.</summary>
        void UpdateGlass(float dt)
        {
            if (!Red) return;
            float before = redTime;
            redTime += dt;
            var m = splat.material;
            m.SetFloat(AmountId, Mathf.Clamp01(redTime / coverSec));
            m.SetFloat(DripId, redTime * 0.16f);
            float w = (redTime - C.redSec) / Mathf.Max(0.05f, C.wipeSec);
            if (w <= 0f) return;
            if (before <= C.redSec) Sound("wiper", 1f, 0.8f);
            if (w >= 1f && !wipedBack)
            {
                wipedBack = true;
                Sound("wiper", 1.12f, 0.8f);
            }
            // Hin: freiwischen. Zurück: Schlieren und Ecken verschwinden.
            float sweep = w < 1f ? Mathf.SmoothStep(0f, 180f, w) : Mathf.SmoothStep(180f, 0f, w - 1f);
            wiper.localRotation = Quaternion.Euler(0f, 0f, -sweep);
            if (w < 1f) m.SetFloat(WipeId, sweep);
            else
            {
                m.SetFloat(WipeId, 180f);
                m.SetFloat(FadeId, Mathf.Clamp01(w - 1f));
            }
            if (w < 2f) return;
            redTime = -1f;
            splat.enabled = false;
            wiper.localRotation = Quaternion.identity;
        }

        /// <summary>Nach dem Schlag hängt eine Wurst mehr; ist die Stange voll, fängt sie wieder bei einer an.</summary>
        void AddSausage()
        {
            sausageCount = sausageCount % sausages.Length + 1;
            for (int i = 0; i < sausages.Length; i++) sausages[i].SetActive(i < sausageCount);
        }

        void Pose(float dt)
        {
            float t = GM.Clock.Time;
            // Oberkörper geht mit: beim Ausholen nach hinten, beim Schlag nach vorn; in Ruhe steht er leicht vorgebeugt
            float lean = Mathf.Lerp(-10f, 14f, Mathf.InverseLerp(up.angle, down.angle, pose.angle));
            if (phase == Phase.Rest) lean = 4f;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(lean, 0f, 0f), Mathf.Min(1f, dt * 14f));
            // Schweres, langsames Atmen
            ApplyPose(Mathf.Sin(t * 1.3f));

            // In Ruhe folgt nur der Kopf dem Spieler, langsam und ohne Nicken; mit Axt in der Luft schaut er aufs Tier
            var look = headBase;
            var cam = Camera.main;
            bool idle = phase == Phase.Rest;
            if (idle && cam != null)
            {
                var local = head.parent.InverseTransformDirection(cam.transform.position - head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -50f, 50f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -15f, 25f);
                look = Quaternion.Euler(pitch + 5f, yaw, 0f) * headBase;
            }
            else if (phase != Phase.Recover) look = Quaternion.Euler(18f, 0f, 0f) * headBase;
            head.localRotation = Quaternion.Slerp(head.localRotation, look, Mathf.Min(1f, dt * (idle ? 1.6f : 7f)));
        }

        /// <summary>Axt setzen und beide Arme nachziehen: rechts immer am Stiel, links je nach Griff am Stiel oder herabhängend.</summary>
        void ApplyPose(float breath)
        {
            body.localScale = new Vector3(1f, 1f + breath * 0.007f, 1f + breath * 0.012f);
            var rot = Quaternion.Euler(pose.angle, 0f, 0f);
            axe.localPosition = pose.pos;
            axe.localRotation = rot;
            Reach(right, pose.pos + rot * new Vector3(0f, 0f, Mathf.Lerp(0.5f, 0.64f, pose.grip)), rot, 1f);
            var hang = left.shoulder + new Vector3(-0.1f, -0.74f, 0.1f);
            Reach(left, Vector3.Lerp(hang, pose.pos + rot * new Vector3(0f, 0f, 0.42f), pose.grip),
                Quaternion.Slerp(Quaternion.Euler(20f, 0f, 90f), rot, pose.grip), -1f);
        }

        static void Reach(Arm arm, Vector3 hand, Quaternion fistRot, float side)
        {
            var to = hand - arm.shoulder;
            float d = Mathf.Clamp(to.magnitude, 0.05f, arm.length * 2f - 0.002f);
            var dir = to.normalized;
            // Ellbogen: unten nach außen und hinten, über dem Kopf nach außen und vorn
            var hint = Vector3.Lerp(new Vector3(side * 0.7f, -1f, -0.3f), new Vector3(side, 0f, 0.6f), Mathf.InverseLerp(0f, 0.45f, to.y));
            var bend = Vector3.ProjectOnPlane(hint, dir).normalized;
            float along = d * 0.5f;
            var elbow = arm.shoulder + dir * along + bend * Mathf.Sqrt(Mathf.Max(0f, arm.length * arm.length - along * along));
            var wrist = arm.shoulder + dir * d;
            arm.upper.localPosition = arm.shoulder;
            arm.upper.localRotation = Quaternion.LookRotation(elbow - arm.shoulder, bend);
            arm.lower.localPosition = elbow;
            arm.lower.localRotation = Quaternion.LookRotation(wrist - elbow, bend);
            arm.fist.localPosition = wrist;
            arm.fist.localRotation = fistRot;
        }

        /// <summary>Von der Kammer nach dem Buchen gerufen: Wurst aufhängen, außer das Tier ist geplatzt.</summary>
        public void Delivered()
        {
            if (!exploded && sausages.Length > 0) AddSausage();
        }

        void Sound(string id, float pitch, float volume) =>
            AudioService.Instance?.PlayAt(id, door.position, pitch, volume * C.volume, 0f, false, 0.75f, 4f, 26f);
    }
}
