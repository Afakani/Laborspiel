using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Dynamische Animation der Verarbeitungskammer (D176):
    /// Walzen, Schwungrad, schwingende Einlass-Lamellen, pulsierende Warnleuchte, Dampfstöße und leichtes Rütteln.
    /// </summary>
    public class ProcessingFx : MonoBehaviour
    {
        [SerializeField] Transform rollerTop, rollerBot, flywheel, flapsGroup, bodyShake;
        [SerializeField] Renderer warnBulb;
        [SerializeField] ParticleSystem steam;

        Chamber chamber;
        Vector3 bodyBase;
        float busyTimer;

        public void Setup(Transform rTop, Transform rBot, Transform wheel, Transform flaps, Transform shakeRoot, Renderer bulb, ParticleSystem steamPs)
        {
            rollerTop = rTop;
            rollerBot = rBot;
            flywheel = wheel;
            flapsGroup = flaps;
            bodyShake = shakeRoot;
            warnBulb = bulb;
            steam = steamPs;
        }

        void Start()
        {
            if (bodyShake != null) bodyBase = bodyShake.localPosition;
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            float dt = gm.Clock.DeltaTime;
            if (dt <= 0f) return;

            if (chamber == null) chamber = FindAnyObjectByType<Chamber>();
            bool exiting = chamber != null && chamber.State == AnimalState.Exit;
            if (exiting) busyTimer = 2.0f;
            else busyTimer = Mathf.Max(0f, busyTimer - dt);

            bool active = busyTimer > 0f;
            float spin = active ? 340f : 45f;

            if (rollerTop != null) rollerTop.Rotate(spin * dt, 0f, 0f, Space.Self);
            if (rollerBot != null) rollerBot.Rotate(-spin * dt, 0f, 0f, Space.Self);
            if (flywheel != null) flywheel.Rotate(0f, 0f, -(active ? 260f : 35f) * dt, Space.Self);

            if (flapsGroup != null)
            {
                float targetAngle = exiting ? 38f : 0f;
                var cur = flapsGroup.localEulerAngles;
                float a = Mathf.LerpAngle(cur.x, targetAngle, Mathf.Min(1f, dt * 8f));
                flapsGroup.localEulerAngles = new Vector3(a, 0f, 0f);
            }

            if (bodyShake != null)
            {
                if (active)
                {
                    float s = 0.015f * Mathf.Clamp01(busyTimer);
                    bodyShake.localPosition = bodyBase + new Vector3(Mathf.Sin(Time.time * 47f) * s, Mathf.Cos(Time.time * 53f) * s * 0.6f, 0f);
                }
                else bodyShake.localPosition = bodyBase;
            }

            if (steam != null)
            {
                var em = steam.emission;
                em.rateOverTime = active ? 18f : 2f;
            }

            if (warnBulb != null)
            {
                float pulse = active ? (0.5f + 0.5f * Mathf.Sin(Time.time * 14f)) * 2.4f : 0.4f;
                if (warnBulb.material.HasProperty("_EmissionColor"))
                    warnBulb.material.SetColor("_EmissionColor", (active ? Color.red : new Color(1f, 0.65f, 0.1f)) * pulse);
            }
        }
    }
}
