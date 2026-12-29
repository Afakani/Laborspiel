using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Zwischensequenz in Sibirien (D229) hinter dem Rolltor: erst durch den Schneesturm auf die Mine zu, dann der Spieler
    /// als Bergmann mit Spitzhacke vor dem Kohlehaufen. Danach Endbildschirm. Die Kulisse liegt weit unter der Halle und ist
    /// sonst aus; Nebel, Umgebungslicht und Hallensonne werden nur für die Szene umgestellt.
    /// </summary>
    public class MineCinematic : MonoBehaviour
    {
        [SerializeField] GameObject set;
        [SerializeField] Camera cam;
        [SerializeField] Transform miner, minerArms;
        [SerializeField] ParticleSystem snow;
        [SerializeField] ParticleSystem chips;
        [SerializeField] CinemaOverlay overlay;

        // Kamerafahrten in der Kulisse (lokal): Anfang, Ende, Blickpunkt
        static readonly Vector3[] ShotWalk = { new Vector3(-0.5f, 1.7f, -15f), new Vector3(-0.2f, 1.7f, -8.2f), new Vector3(0.1f, 1.75f, 0f) };
        static readonly Vector3[] ShotWork = { new Vector3(0.2f, 1.55f, -8.4f), new Vector3(0.9f, 1.45f, -7.2f), new Vector3(2.7f, 1.3f, -2.4f) };

        GameOverKind kind;
        CanvasGroup hud;
        float t = -1f, stepPhase;
        int step, swings;
        bool fog;
        Color fogColor, ambient;
        float fogDensity;
        FogMode fogMode;
        UnityEngine.Rendering.AmbientMode ambientMode;
        Light hallSun;

        public bool Running => t >= 0f;

        public void Setup(GameObject setRoot, Camera camera, Transform minerTf, Transform armsTf, ParticleSystem snowPs, ParticleSystem chipsPs, CinemaOverlay cinemaOverlay)
        {
            set = setRoot;
            cam = camera;
            miner = minerTf;
            minerArms = armsTf;
            snow = snowPs;
            chips = chipsPs;
            overlay = cinemaOverlay;
        }

        public void Begin(GameOverKind endKind, CanvasGroup hudGroup)
        {
            if (Running) return;
            var c = GameManager.Instance.Config.siberia;
            kind = endKind;
            hud = hudGroup;
            t = stepPhase = 0f;
            step = swings = 0;
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) hallSun = l;
            if (hallSun != null) hallSun.enabled = false;
            SetWeather(c);
            set.SetActive(true);
            miner.gameObject.SetActive(false);
            cam.enabled = true;
            cam.fieldOfView = c.mineFov;
            var em = snow.emission;
            em.rateOverTime = 260f;
            // Es schneit schon, wenn die Blende aufgeht
            snow.Simulate(4f, true, true);
            snow.Play();
            overlay.Open(true, c.letterbox);
            overlay.Fade(Color.white, 1f);
            AudioService.Instance?.Play("blizzard", 1f, 0.9f);
            Pose(ShotWalk, 0f, 0f);
        }

        void SetWeather(SiberiaConfig c)
        {
            fog = RenderSettings.fog;
            fogColor = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            fogMode = RenderSettings.fogMode;
            ambient = RenderSettings.ambientLight;
            ambientMode = RenderSettings.ambientMode;
            ColorUtility.TryParseHtmlString(c.mineSkyColor, out var sky);
            ColorUtility.TryParseHtmlString(c.mineAmbientColor, out var amb);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = c.mineFogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = amb;
            cam.backgroundColor = sky;
        }

        void Restore()
        {
            RenderSettings.fog = fog;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogMode = fogMode;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            if (hallSun != null) hallSun.enabled = true;
            cam.enabled = false;
            set.SetActive(false);
            overlay.Close();
            if (hud != null) hud.alpha = 1f;
        }

        void Update()
        {
            if (!Running) return;
            var gm = GameManager.Instance;
            var c = gm.Config.siberia;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            t += dt;
            float work = t - c.mineWalkSec, end = c.mineWalkSec + c.mineWorkSec;

            if (work < 0f)
            {
                // Durch die eigenen Augen: Schritte im Schnee
                float before = stepPhase;
                stepPhase += dt * 1.7f;
                if (Mathf.FloorToInt(before) != Mathf.FloorToInt(stepPhase)) AudioService.Instance?.Play("step", 0.6f, 0.6f);
                Pose(ShotWalk, t / c.mineWalkSec, Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.05f);
                if (step == 0 && t >= 1.4f)
                {
                    step++;
                    overlay.Say(gm.Texts.Get("ui.hud.stasiSpeaker") + gm.Texts.Get("siberia.mine.guard"));
                }
            }
            else
            {
                if (!miner.gameObject.activeSelf)
                {
                    miner.gameObject.SetActive(true);
                    overlay.Say("");
                }
                Pose(ShotWork, work / c.mineWorkSec, 0f);
                Swing(work, c.mineSwingSec);
                if (step == 1 && work >= 2f)
                {
                    step++;
                    overlay.Say(gm.Texts.Get("ui.hud.subtitleSpeaker") + gm.Texts.Get("siberia.mine.director"));
                    var audio = AudioService.Instance;
                    if (audio != null && audio.SpeakDirector(gm.Texts.Get("siberia.mine.director"), false) <= 0f) audio.Play("director_grunt", 1f, 0.8f);
                }
            }

            if (t < c.fadeSec * 1.5f) overlay.Fade(Color.white, 1f - t / (c.fadeSec * 1.5f));
            else overlay.Fade(Color.black, (t - (end - c.fadeSec)) / c.fadeSec);

            if (t < end) return;
            t = -1f;
            Restore();
            DayCycle.Instance.GameOver(kind);
        }

        void Pose(Vector3[] shot, float k, float bob)
        {
            var pos = Vector3.Lerp(shot[0], shot[1], Mathf.Clamp01(k)) + Vector3.up * bob;
            cam.transform.localPosition = pos;
            cam.transform.localRotation = Quaternion.LookRotation(shot[2] - pos);
        }

        /// <summary>Langsam ausholen, schnell zuschlagen; beim Treffer Klang und Kohlesplitter.</summary>
        void Swing(float time, float sec)
        {
            float u = Mathf.Repeat(time / sec, 1f);
            float k = u < 0.68f ? Mathf.SmoothStep(0f, 1f, u / 0.6f) : 1f - Mathf.Pow(Mathf.Clamp01((u - 0.68f) / 0.12f), 2f);
            minerArms.localEulerAngles = new Vector3(Mathf.Lerp(-52f, -165f, k), 0f, 0f);
            int hits = Mathf.FloorToInt(time / sec + 0.2f);
            if (hits <= swings) return;
            swings = hits;
            chips.Emit(14);
            AudioService.Instance?.Play("pickaxe", Random.Range(0.92f, 1.06f), 0.8f);
        }
    }
}
