using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Spielende in Sibirien hinter dem Rolltor (D229, D263, gekürzt in D264). Erst ein Schwenk von oben links über Wald, Berg und
    /// Matschweg. Dann steht der Spieler am Ende des Wegs: Er kann sich umsehen, aber nur mit W geradeaus gehen. Eine der beiden
    /// Wachen öffnet die Metalltür, dahinter ist nur Schwärze. Drinnen: die Zwangsarbeiter, dann hackt man
    /// selbst Kohle und wird angetrieben, bis es schwarz wird. Danach Endbildschirm.
    /// Die Kulisse liegt weit unter der Halle und ist sonst aus; Nebel, Umgebungslicht und Hallensonne gelten nur für die Szene.
    /// </summary>
    public class MineCinematic : MonoBehaviour
    {
        enum Phase { Idle, Overview, Forest, Cave, Work, End }

        [SerializeField] MineSet set;
        [SerializeField] Camera cam;
        [SerializeField] CinemaOverlay overlay;

        const float Eye = 1.7f, StrideM = 0.85f;

        Phase phase;
        GameOverKind kind;
        CanvasGroup hud;
        FirstPersonController player;
        AudioListener ear;
        float t, z, yaw, pitch, walked, sway, nextSound, doorT, swing, shake, shove;
        int line;
        bool said, guardDone;
        WeatherState weather;
        Light hallSun;

        SiberiaConfig C => GameManager.Instance.Config.siberia;
        TextDatabase Texts => GameManager.Instance.Texts;
        public bool Running => phase != Phase.Idle;
        /// <summary>Name des laufenden Abschnitts (Test, Debug).</summary>
        public string PhaseName => phase.ToString();
        public Camera Camera => cam;

        public void Setup(MineSet mineSet, Camera camera, CinemaOverlay cinemaOverlay)
        {
            set = mineSet;
            cam = camera;
            overlay = cinemaOverlay;
        }

        /// <summary>Beginnt im Wald. Der Spieler bleibt in Handschellen (Escorted), bis der Endbildschirm kommt.</summary>
        public void Begin(GameOverKind endKind, CanvasGroup hudGroup, FirstPersonController escorted)
        {
            if (Running) return;
            kind = endKind;
            hud = hudGroup;
            player = escorted;
            ear = FindAnyObjectByType<AudioListener>();
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional && !l.transform.IsChildOf(transform)) hallSun = l;
            if (hallSun != null) hallSun.enabled = false;
            weather = WeatherState.Save();
            cam.enabled = true;
            cam.fieldOfView = C.mineFov;
            z = set.StartZ;
            yaw = pitch = walked = sway = doorT = 0f;
            guardDone = false;
            set.Restart();
            SetWeather(C.mineFogDensityOverview);
            overlay.Open(true, C.letterbox);
            overlay.Fade(Color.white, 1f);
            Enter(Phase.Overview);
            Play("mine_howl", 0.9f, 0.9f, 2f);
            TickOverview();
        }

        void Enter(Phase p)
        {
            phase = p;
            t = 0f;
            said = false;
            bool outside = p == Phase.Overview || p == Phase.Forest;
            set.Show(outside);
            var audio = AudioService.Instance;
            if (audio == null) return;
            audio.Night = outside ? C.mineNightVolume : 0f;
            audio.Dread = p == Phase.Cave || p == Phase.Work ? C.droneVolume : 0f;
        }

        void SetWeather(float density, bool inside = false)
        {
            ColorUtility.TryParseHtmlString(C.mineSkyColor, out var sky);
            ColorUtility.TryParseHtmlString(C.mineAmbientColor, out var amb);
            if (inside)
            {
                sky = Color.black;
                amb *= 0.35f;
            }
            WeatherState.Apply(sky, density, amb);
            cam.backgroundColor = sky;
        }

        void Update()
        {
            if (!Running) return;
            // Ein langer Ruckler darf niemanden durch die Szene springen lassen
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            t += dt;
            sway += dt;
            switch (phase)
            {
                case Phase.Overview: TickOverview(); break;
                case Phase.Forest: TickForest(dt); break;
                case Phase.Cave: TickCave(dt); break;
                case Phase.Work: TickWork(dt); break;
                case Phase.End: TickEnd(dt); break;
            }
        }

        // ---------- Wald ----------

        /// <summary>Von oben links nach rechts: Bäume, Berg, dazwischen der Matschweg zum Schacht. Dann harter Schnitt.</summary>
        void TickOverview()
        {
            float k = Mathf.SmoothStep(0f, 1f, t / C.mineOverviewSec);
            var pos = Vector3.Lerp(set.OverFrom, set.OverTo, k);
            cam.transform.localPosition = pos;
            cam.transform.localRotation = Quaternion.LookRotation(Vector3.Lerp(set.OverLookFrom, set.OverLookTo, k) - pos);
            set.TickLamp(sway);
            overlay.Fade(Color.white, 1f - t / (C.fadeSec * 1.5f));
            if (t < C.mineOverviewSec) return;
            SetWeather(C.mineFogDensity);
            overlay.Open(false, C.letterbox);
            overlay.Prompt(Texts.Get("siberia.mine.walk"));
            Enter(Phase.Forest);
            nextSound = 2f;
            PoseForest();
        }

        void TickForest(float dt)
        {
            Look(dt);
            bool forward = InputReader.Move.y > 0.1f;
            float gone = z;
            float limit = doorT >= 1f ? set.GateZ : set.DoorStopZ;
            if (forward) z = Mathf.Min(limit, z + C.mineWalkSpeed * dt);
            gone = z - gone;
            float before = walked;
            walked += gone;
            if (Mathf.FloorToInt(before / StrideM) != Mathf.FloorToInt(walked / StrideM)) Play("step", Random.Range(0.5f, 0.62f), 0.7f);
            if (walked > 1.5f) overlay.Prompt("");
            PoseForest();

            float progress = Mathf.InverseLerp(set.StartZ, set.GateZ, z);
            var eye = cam.transform.position;
            int opened = set.Eyes.Tick(eye, progress, dt);
            if (opened >= 0 && opened % 2 == 1) PlayFrom("mine_twig", set.Eyes.PairPosition(opened), 1f);
            set.TickLamp(sway);
            set.Watch(eye, dt);
            // Kommt man näher, schließt die eine Wache auf
            if (z >= set.DoorZ - C.mineDoorDist)
            {
                if (!said)
                {
                    said = true;
                    overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get("siberia.mine.guard"));
                    Play("latch", 0.6f, 1f);
                    PlayFrom("mine_creak", eye + Vector3.forward * (set.DoorZ - z), 0.75f);
                }
                doorT = Mathf.Min(1f, doorT + dt / C.mineDoorSec);
                set.OpenDoor(doorT);
                if (doorT >= 1f && !guardDone)
                {
                    guardDone = true;
                    Play("boom", 0.7f, 0.35f);
                }
            }
            if (t >= nextSound)
            {
                nextSound = t + Random.Range(4f, 8f);
                float a = Random.Range(40f, 320f) * Mathf.Deg2Rad;
                string id = new[] { "mine_howl", "mine_twig", "mine_creak" }[Random.Range(0, 3)];
                PlayFrom(id, eye + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 9f, Random.Range(0.85f, 1.05f));
            }
            // Wie am Rolltor, nur schwarz: Das Loch verschluckt alles
            float left = set.GateZ - z, dark = 1f - left / (C.fadeSec * C.mineWalkSpeed);
            if (dark > 0f) overlay.Fade(Color.black, dark);
            if (left > 0.02f) return;
            overlay.Open(true, C.letterbox);
            overlay.Fade(Color.black, 1f);
            SetWeather(C.mineFogDensityInside, true);
            swing = 0f;
            Play("mine_creak", 0.8f, 1f);
            Enter(Phase.Cave);
        }

        void Look(float dt)
        {
            var d = InputReader.LookDelta;
            var p = GameManager.Instance.Config.player;
            float k = p.mouseSensitivityDeg * GameSettings.Mouse;
            yaw = Mathf.Clamp(yaw + d.x * k, -C.mineLookDeg, C.mineLookDeg);
            pitch = Mathf.Clamp(pitch - d.y * k, -p.lookUpMaxDeg, p.lookDownMaxDeg);
            // Kurz vor dem Loch zieht es den Blick hinein
            float pull = Mathf.Clamp01(1f - (set.GateZ - z) / 4f);
            yaw = Mathf.Lerp(yaw, 0f, pull * 4f * dt);
            pitch = Mathf.Lerp(pitch, 0f, pull * 4f * dt);
        }

        void PoseForest()
        {
            float bob = Mathf.Abs(Mathf.Sin(walked / StrideM * Mathf.PI)) * 0.05f;
            cam.transform.localPosition = new Vector3(0f, Eye + bob, z);
            cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.Sin(sway * 1.3f) * 0.3f, yaw + Mathf.Sin(sway * 0.9f) * 0.3f, 0f);
        }

        // ---------- Im Berg ----------

        /// <summary>Takt für alle; sec = Dauer eines Schlags. Liefert true im Moment des Treffers.</summary>
        bool Beat(float sec, float dt)
        {
            float before = swing;
            swing += dt / sec;
            return Mathf.FloorToInt(before + 0.2f) != Mathf.FloorToInt(swing + 0.2f);
        }

        void TickCave(float dt)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / C.mineCaveSec);
            PoseInside(set.CaveFrom + (set.CaveTo - set.CaveFrom) * k, set.CaveLook);
            // Alle schlagen im selben Takt zu, niemand spricht
            if (Beat(C.mineSwingSec, dt)) Play("pickaxe", 0.78f, 0.9f);
            set.Swing(Mathf.Repeat(swing, 1f));
            set.CaveLamp(1f, sway);
            Ambient("mine_drip", "mine_creak", "mine_drip");
            if (!said && t >= 0.4f)
            {
                said = true;
                overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get("siberia.mine.cave"));
            }
            overlay.Fade(Color.black, 1f - t / C.fadeSec);
            if (t < C.mineCaveSec) return;
            overlay.Say("");
            line = 0;
            shake = shove = 0f;
            cam.fieldOfView = C.mineWorkFov;
            set.ShowWork(true);
            Enter(Phase.Work);
            TickWork(0f);
        }

        /// <summary>Durch die eigenen Augen: Spitzhacke in die Kohle, der Aufseher und der Direktor treiben an, der Takt wird schneller.</summary>
        void TickWork(float dt)
        {
            float k = Mathf.Clamp01(t / C.mineWorkSec);
            if (Beat(C.mineSwingSec * Mathf.Lerp(1f, C.mineWorkFaster, k), dt))
            {
                Play("pickaxe", Random.Range(0.92f, 1.04f), 1f);
                set.Chips();
                shake = 1f;
            }
            shake = Mathf.MoveTowards(shake, 0f, dt * 5f);
            shove = Mathf.MoveTowards(shove, 0f, dt * 2f);
            float phase = Mathf.Repeat(swing, 1f);
            PoseInside(set.WorkEye + new Vector3(0f, -0.05f * shake, 0.04f * shake + 0.16f * shove), set.WorkLook + Vector3.up * (0.12f * Mathf.Sin(phase * Mathf.PI) - 0.35f * shove));
            set.PlaceHands(cam.transform, phase, 0f);
            set.Swing(phase);
            set.CaveLamp(1f, sway);
            // Zu wenig, schneller, zu wenig
            float[] at = { 0.05f, 0.33f, 0.7f };
            if (line < at.Length && k >= at[line])
            {
                if (line == 1)
                {
                    string text = Texts.Get("siberia.mine.director");
                    overlay.Say(Texts.Get("ui.hud.subtitleSpeaker") + text);
                    if (AudioService.Instance != null && AudioService.Instance.SpeakDirector(text, false) <= 0f) Play("director_grunt", 0.9f, 0.8f);
                }
                else
                {
                    // Der Aufseher stößt einen nach vorn
                    overlay.Say(Texts.Get("ui.hud.stasiSpeaker") + Texts.Get($"siberia.mine.work[{line / 2}]"));
                    shove = 1f;
                    Play("boom", 1.3f, 0.35f);
                }
                line++;
            }
            overlay.Fade(Color.black, (t - (C.mineWorkSec - C.fadeSec)) / C.fadeSec);
            if (t < C.mineWorkSec) return;
            overlay.Say("");
            set.ShowWork(false);
            Enter(Phase.End);
        }

        /// <summary>Schon schwarz, aber die Schläge gehen weiter.</summary>
        void TickEnd(float dt)
        {
            overlay.Fade(Color.black, 1f);
            if (Beat(C.mineSwingSec * C.mineWorkFaster, dt)) Play("pickaxe", 0.85f, 0.7f);
            if (t < C.fadeSec * 1.5f) return;
            phase = Phase.Idle;
            Restore();
            DayCycle.Instance.GameOver(kind);
        }

        void PoseInside(Vector3 pos, Vector3 look)
        {
            cam.transform.position = set.Inside.TransformPoint(pos);
            cam.transform.rotation = Quaternion.LookRotation(set.Inside.TransformVector(look - pos)) * Quaternion.Euler(0f, 0f, Mathf.Sin(sway * 0.8f) * 1.2f);
        }

        void Restore()
        {
            weather.Restore();
            if (hallSun != null) hallSun.enabled = true;
            cam.enabled = false;
            set.Hide();
            overlay.Close();
            if (player != null) player.EndEscort();
            if (hud != null) hud.alpha = 1f;
        }

        void OnDisable()
        {
            if (!Running) return;
            phase = Phase.Idle;
            weather.Restore();
            if (AudioService.Instance == null) return;
            AudioService.Instance.Night = AudioService.Instance.Dread = 0f;
        }

        // ---------- Klang ----------

        void Ambient(params string[] ids)
        {
            if (t < nextSound && nextSound - t < 4f) return;
            nextSound = t + Random.Range(1.1f, 2.6f);
            Play(ids[Random.Range(0, ids.Length)], Random.Range(0.8f, 1.1f), 0.7f);
        }

        static void Play(string id, float pitch, float volume, float delay = 0f) => AudioService.Instance?.Play(id, pitch, volume, delay);

        /// <summary>Klang aus einer Richtung: Das Ohr steht noch in der Halle, deshalb wird die Stelle dorthin umgerechnet.</summary>
        void PlayFrom(string id, Vector3 world, float pitch)
        {
            if (ear == null || AudioService.Instance == null) return;
            var local = cam.transform.InverseTransformPoint(world);
            AudioService.Instance.PlayAt(id, ear.transform.TransformPoint(local), pitch, 1f, 0f, false, 0.9f, 6f, 40f);
        }
    }
}
