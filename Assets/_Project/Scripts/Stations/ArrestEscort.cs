using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Festnahme im laufenden Spiel (D229, DayMode.Arrest) nach zu vielen verfehlten Plänen oder voller Wut: Der Direktor
    /// schreit, das Rolltor geht auf, zwei Stasi-Männer kommen zum Spieler und legen ihm Handschellen an. Danach kann er sich
    /// nur noch umsehen und mit W auf festem Weg den beiden zum Tor folgen. Hinter dem Tor übernimmt MineCinematic.
    /// Die Spieluhr steht dabei, deshalb läuft hier alles in Echtzeit. Zeiten und Tempo aus siberia.
    /// </summary>
    public class ArrestEscort : MonoBehaviour
    {
        enum Phase { Idle, Shout, Approach, Cuff, Walk }

        [SerializeField] Transform shutter;
        [SerializeField] Light gateLight;
        [SerializeField] ParticleSystem gateSnow;
        [SerializeField] Transform[] men = new Transform[0];
        [SerializeField] Transform[] legsL = new Transform[0];
        [SerializeField] Transform[] legsR = new Transform[0];
        [SerializeField] CinemaOverlay overlay;
        [SerializeField] MineCinematic mine;

        // Laufsteg, Büro und Treppe (Unity x/z): von hinten im Büro über den Steg bis zum Hallenboden
        static readonly Vector2[] Upper =
        {
            new Vector2(-11.6f, -12f), new Vector2(-12.6f, -9.6f), new Vector2(-12.72f, -7.8f), new Vector2(-13.1f, -6.6f), new Vector2(-13.1f, 4.1f),
            new Vector2(12.95f, 4.1f), new Vector2(12.95f, 3.1f), new Vector2(12.95f, -3.2f)
        };
        const float UpperY = 3.6f, PushFactor = 0.6f, GateInside = 0.7f, ClimbHeight = 0.55f;

        Phase phase;
        float t, gateT, menD, playerD, idle, waitT;
        int pushes;
        bool rage, cuffed, line1;
        ArrestPath path;
        Vector3 shutterPos, shutterScale;
        Vector3[] menLast;
        float[] stride;
        Transform[] arms, heads;
        BlackoutFx lights;
        bool spoken;
        FirstPersonController player;
        ViewModelHands hands;
        UpperDirectorController director;
        float shoutSec;
        CanvasGroup hud;

        SiberiaConfig C => GameManager.Instance.Config.siberia;
        TextDatabase Texts => GameManager.Instance.Texts;
        public bool Running => phase != Phase.Idle;
        /// <summary>Restweg des Spielers bis zum Tor in m (Test, Debug).</summary>
        public float Remaining => path != null ? path.Length - playerD : 0f;

        public void Setup(Transform shutterTf, Light light, ParticleSystem snow, Transform[] figures, Transform[] left, Transform[] right,
            CinemaOverlay cinemaOverlay, MineCinematic mineScene)
        {
            shutter = shutterTf;
            gateLight = light;
            gateSnow = snow;
            men = figures;
            legsL = left;
            legsR = right;
            overlay = cinemaOverlay;
            mine = mineScene;
        }

        void Awake()
        {
            shutterPos = shutter.localPosition;
            shutterScale = shutter.localScale;
            menLast = new Vector3[men.Length];
            stride = new float[men.Length];
            arms = new Transform[men.Length];
            heads = new Transform[men.Length];
            for (int i = 0; i < men.Length; i++)
            {
                arms[i] = men[i].Find("ArmR");
                heads[i] = men[i].Find("Head");
            }
            ResetGate();
        }

        void OnEnable()
        {
            EventBus.Arrest += BeginFailed;
            EventBus.DirectorRageArrest += BeginRage;
        }

        void OnDisable()
        {
            if (Running) Calm();
            EventBus.Arrest -= BeginFailed;
            EventBus.DirectorRageArrest -= BeginRage;
        }

        void BeginFailed() => Begin(false);
        void BeginRage() => Begin(true);

        void Begin(bool rageMode)
        {
            if (Running || mine.Running) return;
            player = FindAnyObjectByType<FirstPersonController>();
            hands = FindAnyObjectByType<ViewModelHands>();
            director = FindAnyObjectByType<UpperDirectorController>();
            var prompt = FindAnyObjectByType<PromptUI>();
            hud = prompt != null ? prompt.GetComponent<CanvasGroup>() : null;
            if (hud != null) hud.alpha = 0f;

            rage = rageMode;
            cuffed = line1 = spoken = false;
            lights = FindAnyObjectByType<BlackoutFx>();
            playerD = gateT = idle = waitT = 0f;
            pushes = 0;
            player.BeginEscort();
            path = BuildPath(player.transform.position);
            overlay.Open(false, C.letterbox);
            if (director != null && rage) director.StartRageCinematic();
            string line = Texts.Get(rage ? "siberia.directorRage" : "siberia.director");
            overlay.Say(Texts.Get("ui.hud.subtitleSpeaker") + line);
            // Erst ausreden lassen, dann geht das Licht aus
            float voiceSec = AudioService.Instance != null ? AudioService.Instance.SpeakDirector(line, false) : 0f;
            shoutSec = Mathf.Max(C.shoutSec, voiceSec);
            if (voiceSec <= 0f) AudioService.Instance?.Play("director_grunt", 1.12f, 1f);
            Enter(Phase.Shout);
        }

        void Enter(Phase p)
        {
            phase = p;
            t = 0f;
        }

        void Update()
        {
            if (!Running) return;
            // Ein langer Ruckler darf niemanden durch die Szene springen lassen
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            t += dt;
            if (phase != Phase.Shout) TickGate(dt);
            switch (phase)
            {
                case Phase.Shout: TickShout(dt); break;
                case Phase.Approach: TickApproach(dt); break;
                case Phase.Cuff: TickCuff(dt); break;
                case Phase.Walk: TickWalk(dt); break;
            }
        }

        // ---------- Abschnitte ----------

        void TickShout(float dt)
        {
            var look = director != null && rage ? director.transform.position + Vector3.up * 1.7f : GatePoint(1.6f);
            player.EscortTick(path.At(0f), 0f, dt, look, 4f);
            // Das Licht flackert und bricht ein, noch bevor das Tor aufgeht
            float dying = Mathf.Clamp01((t - shoutSec * 0.45f) / (shoutSec * 0.55f));
            Dim(dying <= 0f ? 0f : Mathf.PerlinNoise(t * 14f, 3f) < 0.35f + dying * 0.4f ? C.darkness : 0.1f);
            if (t < shoutSec) return;
            Dim(C.darkness);
            if (AudioService.Instance != null) AudioService.Instance.Dread = C.droneVolume;
            overlay.Say("");
            AudioService.Instance?.Play("crank", 0.6f);
            gateLight.enabled = true;
            var em = gateSnow.emission;
            em.rateOverTime = 45f;
            gateSnow.gameObject.SetActive(true);
            menD = path.Length;
            for (int i = 0; i < men.Length; i++)
            {
                men[i].gameObject.SetActive(true);
                PlaceMan(i, menD, -1f, 0f);
                menLast[i] = men[i].position;
            }
            Enter(Phase.Approach);
        }

        void TickApproach(float dt)
        {
            // Erst stehen sie reglos als Schatten im offenen Tor, dann kommen sie ohne Eile im Gleichschritt
            if (gateT >= C.openSec + C.stareSec)
                menD -= Mathf.Clamp(path.Length / C.approachMaxSec, C.approachSpeed, C.approachMaxSpeed) * dt;
            float stop = Mathf.Min(C.stopDist, path.Length);
            menD = Mathf.Max(menD, stop);
            for (int i = 0; i < men.Length; i++) PlaceMan(i, menD, -1f, dt);
            player.EscortTick(path.At(0f), 0f, dt, HeadOf(0), 3f);
            if (menD > stop + 0.01f) return;
            Enter(Phase.Cuff);
        }

        void TickCuff(float dt)
        {
            // Zuerst starren sie nur, dann fällt der Satz
            if (!spoken && t >= C.speakAtSec)
            {
                spoken = true;
                overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get(rage ? "siberia.lineRage" : "siberia.lines[0]"));
                if (!rage) AudioService.Instance?.PlayAnnounce("stasi_line0", C.voiceVolume);
            }
            // Der erste Mann tritt ganz nah heran, legt die Handschellen an und tritt wieder zurück
            float reach = Mathf.Clamp01((t - C.speakAtSec) / Mathf.Max(0.1f, C.cuffAtSec - C.speakAtSec - 0.5f)) * (1f - Mathf.Clamp01((t - C.cuffAtSec - 0.6f) / 0.5f));
            if (arms[0] != null) arms[0].localEulerAngles = new Vector3(-62f * Mathf.SmoothStep(0f, 1f, reach), 0f, 0f);
            float close = Mathf.SmoothStep(0f, 1f, reach);
            PlaceMan(0, menD - Mathf.Min(C.stepCloser, menD * 0.4f) * close, -1f, dt);
            for (int i = 1; i < men.Length; i++) PlaceMan(i, menD, -1f, dt);
            // Blick bleibt an seinem Gesicht, nur beim Klicken geht er kurz zu den Handschellen
            bool down = cuffed && t < C.cuffAtSec + 1.2f;
            player.EscortTick(path.At(0f), 0f, dt, HeadOf(0) + Vector3.down * (down ? 0.75f : 0.12f), 3f);
            if (!cuffed && t >= C.cuffAtSec)
            {
                cuffed = true;
                if (hands != null) hands.SetCuffed(true);
                AudioService.Instance?.Play("latch", 1.5f, 1f);
                AudioService.Instance?.Play("latch", 1.7f, 1f, 0.28f);
            }
            if (t < C.cuffSec) return;
            overlay.Say("");
            overlay.Prompt(Texts.Get("siberia.follow"));
            Enter(Phase.Walk);
        }

        void TickWalk(float dt)
        {
            bool forward = InputReader.Move.y > 0.1f;
            idle = forward ? 0f : idle + dt;
            bool pushed = idle >= C.idlePushSec;
            if (pushed && idle - dt < C.idlePushSec)
            {
                overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get($"siberia.push[{pushes++ % Texts.Count("siberia.push")}]"));
                waitT = 0f;
            }
            float speed = forward ? C.escortSpeed : pushed ? C.escortSpeed * PushFactor : 0f;
            playerD = Mathf.Min(path.Length, playerD + speed * dt);

            // Die Männer halten Vorsprung, warten aber und drehen sich um, wenn der Spieler stehen bleibt
            menD = Mathf.MoveTowards(menD, Mathf.Max(menD, playerD + C.leadDist), C.escortSpeed * 1.4f * dt);
            waitT = speed > 0f ? 0f : waitT + dt;
            for (int i = 0; i < men.Length; i++)
            {
                float d = menD + i * 0.35f;
                // Kurz vor der weißen Rückwand verschwinden sie im Schnee
                if (d >= path.Length - 0.45f) men[i].gameObject.SetActive(false);
                else PlaceMan(i, d, waitT > 1.2f ? -1f : 1f, dt);
            }

            var ahead = path.At(playerD + 2.5f) + path.Dir(playerD + 2.5f);
            player.EscortTick(path.At(playerD), speed, dt, ahead + Vector3.up * 1.6f, 1.6f);

            if (!line1 && t >= 2.5f)
            {
                line1 = true;
                overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get("siberia.lines[1]"));
                AudioService.Instance?.PlayAnnounce("stasi_line1", C.voiceVolume);
                t = 2.5f;
            }
            else if (line1 && t >= 8.5f && !pushed) overlay.Say("");

            // Am Tor wird alles weiß: Schneesturm
            float left = path.Length - playerD;
            float white = 1f - left / Mathf.Max(0.1f, C.fadeSec * C.escortSpeed);
            overlay.Fade(Color.white, white);
            if (white > 0f) Dim(C.darkness * (1f - white));
            if (left <= 0.02f) Finish();
        }

        /// <summary>Konsole: Abführen überspringen, gleich in die Mine.</summary>
        public void SkipToMine()
        {
            if (Running) Finish();
        }

        void Finish()
        {
            phase = Phase.Idle;
            Calm();
            ResetGate();
            if (director != null) director.EndRageCinematic();
            if (hands != null) hands.SetCuffed(false);
            // Die Handschellen-Steuerung endet erst nach der Mine
            mine.Begin(rage ? GameOverKind.Fired : GameOverKind.Siberia, hud, player);
        }

        void Dim(float k)
        {
            if (lights != null) lights.Dim = k;
        }

        void Calm()
        {
            Dim(0f);
            if (AudioService.Instance != null) AudioService.Instance.Dread = 0f;
        }

        // ---------- Tor und Männer ----------

        void ResetGate()
        {
            shutter.localPosition = shutterPos;
            shutter.localScale = shutterScale;
            gateLight.enabled = false;
            gateSnow.gameObject.SetActive(false);
            foreach (var m in men) m.gameObject.SetActive(false);
        }

        /// <summary>Rolltor rollt nach oben auf (wird kürzer, die Unterkante steigt).</summary>
        void TickGate(float dt)
        {
            gateT += dt;
            float open = Mathf.SmoothStep(0f, 1f, gateT / C.openSec);
            float sy = Mathf.Lerp(1f, 0.06f, open);
            shutter.localScale = new Vector3(shutterScale.x, shutterScale.y * sy, shutterScale.z);
            shutter.localPosition = shutterPos + Vector3.up * (C.gateHeight * (1f - sy) * 0.5f);
            gateLight.intensity = C.lightIntensity * open;
        }

        Vector3 HeadOf(int i) => men[i].position + Vector3.up * 1.85f * C.stasiScale;

        /// <summary>Mann i auf den Weg stellen: nebeneinander, Blick zum Tor (1) oder zum Spieler (-1), Beine nach Strecke.</summary>
        void PlaceMan(int i, float d, float facing, float dt)
        {
            var dir = path.Dir(d);
            float side = (i - 0.5f) * C.stasiSpacing;
            var pos = path.At(d) + Vector3.Cross(Vector3.up, dir) * side;
            float moved = Vector3.Distance(pos, menLast[i]);
            men[i].position = pos;
            menLast[i] = pos;
            var look = Quaternion.LookRotation(dir * facing);
            men[i].rotation = dt <= 0f ? look : Quaternion.Slerp(men[i].rotation, look, 1f - Mathf.Exp(-6f * dt));
            float before = stride[i];
            stride[i] += moved / C.strideM * Mathf.PI * 2f;
            bool walking = dt > 0f && moved / dt > 0.2f;
            float swing = walking ? Mathf.Sin(stride[i]) * C.legSwingDeg : 0f;
            legsL[i].localRotation = Quaternion.Slerp(legsL[i].localRotation, Quaternion.Euler(swing, 0f, 0f), 0.4f);
            legsR[i].localRotation = Quaternion.Slerp(legsR[i].localRotation, Quaternion.Euler(-swing, 0f, 0f), 0.4f);
            LookAtPlayer(i, dt);
            // Beide treten im selben Takt auf: ein einziger schwerer Schritt
            if (i == 0 && walking && Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(stride[i] / Mathf.PI))
                AudioService.Instance?.PlayAt("stasi_boot", pos, Random.Range(0.94f, 1f), 1f, 0f, false, 0.7f, 5f, 40f);
        }

        /// <summary>Der Kopf bleibt auf den Spieler gerichtet, egal wohin der Körper läuft (bis 80 Grad).</summary>
        void LookAtPlayer(int i, float dt)
        {
            var head = heads[i];
            if (head == null || player == null) return;
            var to = men[i].InverseTransformPoint(player.transform.position + Vector3.up * 1.6f) - head.localPosition;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            // Hinter ihm: Kopf nach vorn, sonst würde er sich den Hals umdrehen
            yaw = Mathf.Abs(yaw) > 130f ? 0f : Mathf.Clamp(yaw, -80f, 80f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -10f, 25f);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(pitch, yaw, 0f), dt <= 0f ? 1f : 1f - Mathf.Exp(-3f * dt));
        }

        // ---------- Weg ----------

        /// <summary>Punkt am Tor; inside = Meter in die Nische hinein (negativ: davor).</summary>
        Vector3 GatePoint(float y, float inside = 0f) =>
            LayoutConfig.ToUnity(C.gateX, y, C.gateZ) + Quaternion.Euler(0f, C.gateYaw, 0f) * new Vector3(0f, 0f, inside);

        /// <summary>Weg vom Spieler zum Tor: oben über Steg und Treppe, unten per Wegsuche um die Maschinen.</summary>
        public ArrestPath BuildPath(Vector3 from)
        {
            var corners = new List<Vector3> { from };
            bool onStairs = from.y > 0.3f && from.x > 11.8f && from.z > -2.6f && from.z < 3.4f;
            if (from.y > 2.4f || onStairs) AddUpper(corners, from);
            var last = corners[corners.Count - 1];
            var front = GatePoint(0f, -1.6f);
            var ground = FindGround(new Vector2(last.x, last.z), new Vector2(front.x, front.z));
            if (ground != null) corners.AddRange(ground);
            corners.Add(front);
            corners.Add(GatePoint(0f, GateInside));
            return new ArrestPath(corners);
        }

        /// <summary>Vom nächsten Punkt der Kette Büro, Laufsteg, Treppe bis zum Hallenboden.</summary>
        static void AddUpper(List<Vector3> corners, Vector3 from)
        {
            var p = new Vector2(from.x, from.z);
            int seg = 0;
            float bestD = float.MaxValue;
            var entry = Upper[0];
            for (int i = 0; i < Upper.Length - 1; i++)
            {
                var ab = Upper[i + 1] - Upper[i];
                var q = Upper[i] + ab * Mathf.Clamp01(Vector2.Dot(p - Upper[i], ab) / ab.sqrMagnitude);
                float d = (q - p).sqrMagnitude;
                if (d >= bestD) continue;
                bestD = d;
                seg = i;
                entry = q;
            }
            int lastSeg = Upper.Length - 2;
            // Höhe auf der Treppe: der Spieler steht schon richtig, sonst gilt die Höhe des Laufstegs
            corners.Add(new Vector3(entry.x, seg == lastSeg ? from.y : UpperY, entry.y));
            for (int i = seg + 1; i < Upper.Length; i++)
                corners.Add(new Vector3(Upper[i].x, i == Upper.Length - 1 ? 0f : UpperY, Upper[i].y));
        }

        /// <summary>
        /// Erst mit viel Abstand zu den Maschinen suchen, dann enger, zuletzt über niedrige Hindernisse hinweg (hinter dem
        /// Förderband ist man sonst eingeschlossen); notfalls bleibt der gerade Weg.
        /// </summary>
        static List<Vector3> FindGround(Vector2 from, Vector2 to)
        {
            var rects = WalkArea.Rects(GameManager.Instance.Config.layout);
            var area = new Rect(rects[0].x, 0f, 0f, 0f);
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (var r in rects)
            {
                xMin = Mathf.Min(xMin, r.x);
                xMax = Mathf.Max(xMax, r.z);
                zMin = Mathf.Min(zMin, -r.w);
                zMax = Mathf.Max(zMax, -r.y);
            }
            area = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
            Physics.SyncTransforms();
            foreach (var (radius, climb) in new[] { (0.75f, 0f), (0.45f, 0f), (0.28f, 0f), (0.28f, ClimbHeight) })
            {
                bool Free(Vector2 p)
                {
                    var q = new Vector2(p.x, -p.y);
                    if ((WalkArea.Clamp(rects, q) - q).sqrMagnitude > 1e-6f) return false;
                    return !Physics.CheckCapsule(new Vector3(p.x, climb + radius + 0.12f, p.y), new Vector3(p.x, climb + 1.9f, p.y), radius,
                        ~0, QueryTriggerInteraction.Ignore);
                }
                var found = ArrestPath.Find(from, to, area, 0.35f, Free);
                if (found != null) return OnGround(found, climb);
            }
            Debug.LogWarning("Festnahme: kein freier Weg zum Tor, die Männer gehen geradeaus.");
            return null;
        }

        /// <summary>Höhe dazu: 0 in der Halle, sonst die Oberkante dessen, worüber man steigt.</summary>
        static List<Vector3> OnGround(List<Vector2> flat, float climb)
        {
            var list = new List<Vector3> { new Vector3(flat[0].x, 0f, flat[0].y) };
            for (int i = 1; i < flat.Count; i++)
            {
                int n = climb > 0f ? Mathf.CeilToInt(Vector2.Distance(flat[i - 1], flat[i]) / 0.25f) : 1;
                for (int k = 1; k <= n; k++)
                {
                    var p = Vector2.Lerp(flat[i - 1], flat[i], k / (float)n);
                    float y = climb > 0f && Physics.Raycast(new Vector3(p.x, climb + 0.1f, p.y), Vector3.down, out var hit, climb + 0.1f, ~0, QueryTriggerInteraction.Ignore)
                        ? Mathf.Max(0f, hit.point.y) : 0f;
                    list.Add(new Vector3(p.x, y, p.y));
                }
            }
            return list;
        }
    }
}
