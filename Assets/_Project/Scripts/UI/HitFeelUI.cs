using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Game-Feel-Rückmeldung (D200): kurzer Hitstop (ca. 45 ms) und weich abklingender Lichtblitz bei
    /// Explosionen, Ultimativ-Serum, Vernichtung und perfektem Zentrifugen-Bremsen.
    /// Im Autopilot/Zeitraffer (Clock.TimeScale &gt; 1.1) bleibt der Hitstop aus.
    /// </summary>
    public class HitFeelUI : MonoBehaviour
    {
        public static HitFeelUI Instance { get; private set; }

        [SerializeField] Image flash;
        [SerializeField] float fadeSec = 0.2f;

        float hitstopLeft;
        float savedTimeScale = 1f;
        bool freezing;
        float flashAlpha;
        Color flashColor = Color.white;

        void Awake()
        {
            Instance = this;
            if (flash != null) flash.color = Color.clear;
        }

        void OnEnable()
        {
            EventBus.Risk += OnRisk;
            EventBus.UltimateSprayed += OnUltimate;
            EventBus.ToastKey += OnToastKey;
        }

        void OnDisable()
        {
            EventBus.Risk -= OnRisk;
            EventBus.UltimateSprayed -= OnUltimate;
            EventBus.ToastKey -= OnToastKey;
            RestoreTimeScale();
        }

        void OnDestroy()
        {
            RestoreTimeScale();
            if (Instance == this) Instance = null;
        }

        void OnRisk(RiskEvent e)
        {
            if (e == RiskEvent.Explosion || e == RiskEvent.ProcessingExplosion)
                Trigger(new Color(1f, 0.72f, 0.35f), 0.34f, 0.045f);
            else if (e == RiskEvent.BeltBroken || e == RiskEvent.CableTorn)
                Trigger(new Color(1f, 0.85f, 0.45f), 0.16f, 0.03f);
        }

        void OnUltimate(UltimateSerum u, bool first)
        {
            Trigger(new Color(1f, 0.88f, 0.38f), first ? 0.32f : 0.22f, 0.05f);
        }

        void OnToastKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (key == "toasts.stopped" || key == "toasts.emergencyStop")
                Trigger(new Color(1f, 0.25f, 0.18f), 0.22f, 0.04f);
            else if (key == "toasts.centrifugePerfect")
                Trigger(new Color(0.55f, 1f, 0.55f), 0.2f, 0.035f);
        }

        public static void Pulse(Color color, float alpha, float hitstopSec = 0.045f)
        {
            if (Instance != null) Instance.Trigger(color, alpha, hitstopSec);
        }

        public void Trigger(Color color, float alpha, float hitstopSec)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Clock.Paused) return;
            if (DayCycle.Instance != null && DayCycle.Instance.Mode != DayMode.Play) return;

            // Blitz-Stärke orientiert sich an der Kamerawackel-Einstellung (Komfort für empfindliche Spieler)
            float comfort = Mathf.Clamp01(GameSettings.Shake);
            if (comfort > 0.01f && flash != null)
            {
                flashColor = color;
                flashAlpha = Mathf.Max(flashAlpha, alpha * (0.35f + 0.65f * comfort));
                flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
            }

            // Hitstop nur in Echtzeit (nie im Autopilot-Zeitraffer)
            if (hitstopSec > 0f && gm.Clock.TimeScale <= 1.1f && !freezing && Time.timeScale > 0.05f)
            {
                savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                freezing = true;
                hitstopLeft = hitstopSec;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (freezing)
            {
                hitstopLeft -= dt;
                if (hitstopLeft <= 0f) RestoreTimeScale();
            }
            if (flashAlpha > 0f && flash != null)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - dt / Mathf.Max(0.05f, fadeSec));
                flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
            }
        }

        void RestoreTimeScale()
        {
            if (!freezing) return;
            freezing = false;
            hitstopLeft = 0f;
            Time.timeScale = savedTimeScale > 0.05f ? savedTimeScale : 1f;
        }
    }
}
