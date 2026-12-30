using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Ego-Steuerung wie im Prototyp (updatePlay): WASD laufen, Maus (gefangen) oder Q/E/Pfeile drehen,
    /// Kopfwippen und leichtes Neigen. Springen mit der Leertaste (Benutzen liegt auf F). Kollision über CharacterController (Kammer, Stationen),
    /// zusätzlich auf die begehbare Fläche (WalkArea: Halle, Türen, Nebenzimmer) begrenzt.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] Transform cameraRig;
        [SerializeField] Camera cam;

        CharacterController cc;
        InteractionSystem interaction;
        PlayerConfig P;
        System.Collections.Generic.List<Vector4> walkRects;
        ChamberLayout chamber;
        float eyeHeight;
        float yaw, pitch;
        float bobPhase, bobAmp, roll, sideSpeed;
        float lastAspect = -1f;
        float vy;
        bool grounded = true;
        int blockedFrame;

        /// <summary>Faktor auf die Laufgeschwindigkeit (Infektion: schnell/bleischwer).</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        float stunLeft, stunFactor = 1f;

        /// <summary>Kurz benommen: langsamer laufen (Wurf des Direktors, D242).</summary>
        public void Stun(float seconds, float factor)
        {
            stunLeft = seconds;
            stunFactor = factor;
        }
        /// <summary>Zusätzliche Effekte durch Selbst-Verkostung eigener Seren (D201).</summary>
        public float TastingSpeedMultiplier { get; set; } = 1f;
        public float TastingHeightOffset { get; set; }
        public float TastingWobbleDeg { get; set; }
        public float TastingWobbleFreq { get; set; } = 1.6f;
        public float TastingFovOffset { get; set; }
        /// <summary>Steuerung invertiert (Infektion).</summary>
        public bool InvertControls { get; set; }
        /// <summary>Schwanken der Kamera in Grad (Infektion „Der Boden schwankt“) und Frequenz.</summary>
        public float WobbleDeg { get; set; }
        public float WobbleFreq { get; set; } = 1f;
        /// <summary>Zusätzlicher Kameraversatz (Kamerawackeln bei Explosion, Bandriss …).</summary>
        public Vector3 ShakeOffset { get; set; }
        /// <summary>Läuft der Spieler gerade (für Leerlauf-Erkennung und Hände)?</summary>
        public bool IsMoving { get; private set; }
        public float BobPhase => bobPhase;
        public Camera Camera => cam;
        public Transform CameraRig => cameraRig;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            interaction = GetComponent<InteractionSystem>();
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) { enabled = false; return; }
            P = gm.Config.player;
            walkRects = WalkArea.Rects(gm.Config.layout);
            chamber = gm.Config.layout.chamber;
            var start = gm.Config.layout.playerStart;
            eyeHeight = start.eyeHeight;
            Teleport(LayoutConfig.ToUnity(start.x, 0f, start.z), 0f, 0f);
        }

        /// <summary>Spieler setzen (Spielstart, Debug).</summary>
        public void Teleport(Vector3 pos, float yawDeg, float pitchDeg)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            vy = 0f;
            yaw = yawDeg;
            pitch = pitchDeg;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ---------- Festnahme (D229) ----------

        /// <summary>In Handschellen: ArrestEscort bewegt den Spieler, er selbst kann sich nur umsehen.</summary>
        public bool Escorted { get; private set; }
        float lastLook;
        const float LookFreeSec = 1.2f;

        public void BeginEscort()
        {
            Escorted = true;
            lastLook = -LookFreeSec;
            vy = 0f;
            sideSpeed = 0f;
            cc.enabled = false;
        }

        /// <summary>Zurück zum Startplatz und Steuerung freigeben.</summary>
        public void EndEscort()
        {
            Escorted = false;
            IsMoving = false;
            var start = GameManager.Instance.Config.layout.playerStart;
            Teleport(LayoutConfig.ToUnity(start.x, 0f, start.z), 0f, 0f);
        }

        /// <summary>Spieler setzen und den Blick zum Ziel ziehen, solange die Maus ruht (pull = Stärke).</summary>
        public void EscortTick(Vector3 pos, float speed, float dt, Vector3 lookAt, float pull)
        {
            transform.position = pos;
            IsMoving = speed > 0.01f;
            if (Time.unscaledTime - lastLook > LookFreeSec)
            {
                var to = lookAt - (pos + Vector3.up * eyeHeight);
                float k = 1f - Mathf.Exp(-pull * dt);
                float flat = new Vector2(to.x, to.z).magnitude;
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, k);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(-Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, -P.lookUpMaxDeg, P.lookDownMaxDeg), k);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (!IsMoving) return;
            float prevSin = Mathf.Sin(bobPhase);
            bobPhase += dt * P.bob.phaseSpeed * speed / P.walkSpeed;
            if (prevSin >= -0.75f && Mathf.Sin(bobPhase) < -0.75f) AudioService.Instance?.Play("step", 1f, 0.28f);
        }

        void EscortLook()
        {
            UpdateCursor(true);
            if (Cursor.lockState != CursorLockMode.Locked) return;
            var d = InputReader.LookDelta;
            if (d.sqrMagnitude < 0.01f) return;
            lastLook = Time.unscaledTime;
            yaw += d.x * P.mouseSensitivityDeg * GameSettings.Mouse;
            pitch = Mathf.Clamp(pitch - d.y * P.mouseSensitivityDeg * GameSettings.Mouse, -P.lookUpMaxDeg, P.lookDownMaxDeg);
        }

        void Update()
        {
            if (Escorted)
            {
                EscortLook();
                return;
            }
            var gm = GameManager.Instance;
            float dt = gm.Clock.DeltaTime;
            bool control = gm.PlayerControlEnabled;

            // Maus frei, solange ein Panel, die Pause oder ein Bildschirm außerhalb der Schicht (Menü, Bestellung,
            // Sendung) offen ist
            var dc = DayCycle.Instance;
            bool menu = (dc != null && dc.Mode != DayMode.Play) || (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen);
            UpdateCursor(control && !menu);
            if (!control || dt <= 0f)
            {
                if (!control) vy = 0f;
                blockedFrame = Time.frameCount;
                IsMoving = false;
                sideSpeed = 0f;
                return;
            }

            float inv = InvertControls ? -1f : 1f;
            // Sprinten mit Shift (eigener Faktor aus player.sprintMultiplier), zusätzlich zu Infektions- & Verkostungseffekten
            stunLeft = Mathf.Max(0f, stunLeft - dt);
            float mf = (stunLeft > 0f ? stunFactor : 1f) * SpeedMultiplier * TastingSpeedMultiplier * (InputReader.SprintHeld ? P.sprintMultiplier : 1f);

            // Drehen: nur per Maus (Q/E-Drehen auf Wunsch entfernt, D207)
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                var d = InputReader.LookDelta;
                yaw += d.x * P.mouseSensitivityDeg * GameSettings.Mouse * inv;
                pitch = Mathf.Clamp(pitch - d.y * P.mouseSensitivityDeg * GameSettings.Mouse, -P.lookUpMaxDeg, P.lookDownMaxDeg);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Laufen
            bool locked = interaction != null && interaction.MovementLocked;
            var m = locked ? Vector2.zero : InputReader.Move;
            m.x *= inv;
            if (m.sqrMagnitude > 1f) m.Normalize();
            var vel = (transform.forward * m.y + transform.right * m.x) * (P.walkSpeed * mf);

            // Springen und Fallen: Boden ist y = 0 (ohne Kollider), Möbel und Maschinen tragen über ihre Kollider
            bool onFloor = transform.position.y <= 0.001f;
            if (onFloor && vy <= 0f)
            {
                vy = 0f;
                grounded = true;
            }
            // Leertaste, die gerade ein Panel geschlossen hat, löst keinen Sprung aus
            if (grounded && !locked && Time.frameCount > blockedFrame + 1 && InputReader.JumpPressed)
            {
                vy = Mathf.Sqrt(2f * P.gravity * P.jumpHeight);
                grounded = false;
            }
            if (!onFloor || vy > 0f) vy -= P.gravity * dt;
            var flags = cc.Move((vel + Vector3.up * vy) * dt);
            bool below = (flags & CollisionFlags.Below) != 0;
            if (below && vy < 0f) vy = -1f;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
            grounded = below || transform.position.y <= 0.001f;
            ClampToArea();
            IsMoving = vel.sqrMagnitude > 0.01f;
            sideSpeed = m.x * P.walkSpeed * mf;
            if (IsMoving)
            {
                float prevSin = Mathf.Sin(bobPhase);
                bobPhase += dt * P.bob.phaseSpeed * mf;
                // Leise Schrittgeräusche synchron zum Tiefpunkt des Kopfwippens (04_Game_Feel.pdf, D204)
                if (grounded && prevSin >= -0.75f && Mathf.Sin(bobPhase) < -0.75f)
                    AudioService.Instance?.Play("step", 1f, 0.28f);
            }
        }

        void LateUpdate()
        {
            if (P == null) return;
            var gm = GameManager.Instance;
            // Die Spieluhr steht während der Festnahme
            float dt = Escorted ? Time.unscaledDeltaTime : gm.Clock.DeltaTime;
            float t = Escorted ? Time.unscaledTime : gm.Clock.Time;
            var b = P.bob;

            bobAmp = Mathf.Lerp(bobAmp, IsMoving ? 1f : 0f, Mathf.Min(1f, dt * b.fadeSpeed));
            roll = Mathf.Lerp(roll, -sideSpeed * b.rollPerSpeedDeg, Mathf.Min(1f, dt * b.rollSmoothing));
            cameraRig.localPosition = new Vector3(
                Mathf.Cos(bobPhase * 0.5f) * b.ampX * bobAmp,
                eyeHeight + TastingHeightOffset + Mathf.Sin(bobPhase) * b.ampY * bobAmp + Mathf.Sin(t * b.breatheFreq) * b.breatheAmp,
                0f) + ShakeOffset;
            float wobble = WobbleDeg * Mathf.Sin(t * WobbleFreq * Mathf.PI * 2f)
                + TastingWobbleDeg * Mathf.Sin(t * TastingWobbleFreq * Mathf.PI * 2f);
            cameraRig.localRotation = Quaternion.Euler(pitch + wobble * 0.3f, 0f, roll + wobble);

            // Sichtfeld wie im Prototyp: bei schmalen Fenstern weiter, höchstens fovMax (+ Verkostungs-FOV-Pumpen)
            float baseFov = Mathf.Min(P.fovMax, P.fov * Mathf.Max(1f, P.fovAspectRef / cam.aspect));
            if (!Mathf.Approximately(cam.aspect, lastAspect) || Mathf.Abs(TastingFovOffset) > 0.01f)
            {
                lastAspect = cam.aspect;
                cam.fieldOfView = Mathf.Clamp(baseFov + TastingFovOffset, 45f, 112f);
            }
            else if (!Mathf.Approximately(cam.fieldOfView, baseFov))
            {
                cam.fieldOfView = baseFov;
            }
        }

        void ClampToArea()
        {
            var p = transform.position;
            // Spielerbereich (Halle, Türen, Nebenzimmer) in Prototyp-Koordinaten: z_unity = -z_proto
            var q = WalkArea.Clamp(walkRects, new Vector2(p.x, -p.z));
            float x = q.x;
            float z = -q.y;

            // Kammer: Mindestabstand zur Mitte wie im Prototyp (collide), genauer als der Kapsel-Kollider allein
            var c = chamber;
            var center = LayoutConfig.ToUnity(c.x, 0f, c.z);
            var off = new Vector2(x - center.x, z - center.z);
            float d = off.magnitude;
            if (d < c.playerCollisionRadius && d > 0.001f)
            {
                off *= c.playerCollisionRadius / d;
                x = center.x + off.x;
                z = center.z + off.y;
            }
            // nicht unter den Boden (y = 0) fallen
            float y = Mathf.Max(0f, p.y);
            if (!Mathf.Approximately(x, p.x) || !Mathf.Approximately(z, p.z) || p.y < 0f)
            {
                cc.enabled = false;
                transform.position = new Vector3(x, y, z);
                cc.enabled = true;
            }
            if (p.y <= 0f && vy < 0f) vy = 0f;
        }

        /// <summary>Hat das Spiel die Maus selbst freigegeben (Panel, Pause, Menü)? Dann wird sie danach automatisch wieder gefangen.</summary>
        static bool releasedByGame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => releasedByGame = false;

        static void UpdateCursor(bool control)
        {
            if (!control)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                releasedByGame = true;
                return;
            }
            // Zurück aus Panel/Pause/Menü: sofort wieder fangen (kein Extra-Klick). Nach Alt+Tab fängt ein Klick ins Bild.
            if (Cursor.lockState != CursorLockMode.Locked && (releasedByGame || InputReader.CapturePressed))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (!releasedByGame) InputReader.CursorLockedFrame = Time.frameCount;
            }
            releasedByGame = false;
        }
    }
}
