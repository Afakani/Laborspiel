using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Anzeige der großen Abfüll-Kapsel rechts neben der Mischmaschine (D213):
    /// Füllt sich während des Mischens live von unten nach oben in der Mischfarbe,
    /// leuchtet und dampft einladend wenn das Serum fertig ist, und leert sich wieder beim Entnehmen.
    /// </summary>
    public class MixingOutputFx : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Transform liquidPivot;
        [SerializeField] Renderer liquidRenderer;
        [SerializeField] Vector3 steamOrigin = new Vector3(2.62f, 2.08f, -0.35f);

        MaterialPropertyBlock mpb;
        ParticleSystem steamPs;
        ParticleSystem.MainModule steamMain;
        Color color = Color.white;
        float fillLevel;
        bool wasReady;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (liquidPivot != null) liquidPivot.localScale = new Vector3(1f, 0.001f, 1f);
            if (liquidRenderer != null) liquidRenderer.gameObject.SetActive(false);
            BuildSteamFx();
        }

        void BuildSteamFx()
        {
            var go = new GameObject("OutputSteam");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = steamOrigin;
            steamPs = go.AddComponent<ParticleSystem>();
            steamPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            steamMain = steamPs.main;
            steamMain.playOnAwake = false;
            steamMain.loop = true;
            steamMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            steamMain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            steamMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            steamMain.gravityModifier = -0.08f;
            steamMain.maxParticles = 32;
            var em = steamPs.emission;
            em.rateOverTime = 12f;
            var sh = steamPs.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 20f;
            sh.radius = 0.12f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f));
            r.sharedMaterial = mat;
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || liquidPivot == null || liquidRenderer == null) return;
            var s = gm.State;
            var cfg = gm.Config;
            float dt = Time.deltaTime;

            bool ready = s.mixOutput != null;
            bool mixing = !ready && MixingLogic.IsMixing(s);

            if (ready && !wasReady)
            {
                color = SerumTexts.Color(s.mixOutput, cfg);
                if (AudioService.Instance != null) AudioService.Instance.Play("latch", 0.9f, 1.2f);
            }
            else if (mixing)
            {
                color = SerumTexts.Color(new Serum(s.mix, SerumStage.Raw), cfg);
            }
            wasReady = ready;

            float targetFill = 0f;
            if (ready)
            {
                targetFill = 1f;
            }
            else if (mixing)
            {
                float total = Mathf.Max(0.1f, cfg.mixing.mixTimeSec);
                float prog = 1f - Mathf.Clamp01(s.mixTimer / total);
                targetFill = Mathf.Lerp(0.06f, 0.94f, prog);
            }

            float speed = ready ? 3.5f : mixing ? 4.5f : 5.5f;
            fillLevel = Mathf.MoveTowards(fillLevel, targetFill, dt * speed);

            bool visible = fillLevel > 0.01f;
            if (liquidRenderer.gameObject.activeSelf != visible)
                liquidRenderer.gameObject.SetActive(visible);

            if (visible)
            {
                float bubble = (ready || mixing) ? Mathf.Sin(Time.time * (mixing ? 9f : 4.2f)) * 0.018f : 0f;
                liquidPivot.localScale = new Vector3(1f, Mathf.Clamp(fillLevel + bubble, 0.01f, 1.02f), 1f);
                float glow = ready
                    ? 1.35f + 0.55f * Mathf.Sin(Time.time * 4.5f)
                    : 0.9f + 0.35f * Mathf.Sin(Time.time * 8f);
                Tint(glow);
            }

            if (steamPs != null)
            {
                if (ready)
                {
                    steamMain.startColor = new Color(color.r, color.g, color.b, 0.55f);
                    if (!steamPs.isPlaying) steamPs.Play();
                }
                else if (steamPs.isPlaying)
                {
                    steamPs.Stop();
                }
            }
        }

        void Tint(float emission)
        {
            liquidRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, color);
            mpb.SetColor(EmissionColor, color * emission * 2.1f);
            liquidRenderer.SetPropertyBlock(mpb);
        }
    }
}
