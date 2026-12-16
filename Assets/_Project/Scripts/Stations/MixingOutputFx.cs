using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Anzeige zum Auslass: Das fertige Serum springt in einem Bogen aus dem Kessel auf die Ablage, hüpft kurz,
    /// leuchtet in Serumfarbe und dreht sich, bis es entnommen wird (dann schrumpft es weg). Reine Anzeige.
    /// </summary>
    public class MixingOutputFx : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Transform vial;
        [SerializeField] Renderer vialRenderer;
        [Tooltip("Austritt am Stutzen und Ruhelage auf der Ablage (lokal)")]
        [SerializeField] Vector3 ejectFrom;
        [SerializeField] Vector3 restPos;
        [SerializeField] float flightTime = 0.55f;
        [SerializeField] float arcHeight = 0.45f;

        MaterialPropertyBlock mpb;
        ParticleSystem steamPs;
        ParticleSystem.MainModule steamMain;
        Vector3 baseScale;
        Color color = Color.white;
        bool had;
        float t, vanish;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            baseScale = vial.localScale;
            vial.gameObject.SetActive(false);
            BuildSteamFx();
        }

        void BuildSteamFx()
        {
            var go = new GameObject("OutputSteam");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = restPos + Vector3.up * 0.14f;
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
            sh.angle = 18f;
            sh.radius = 0.06f;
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
            if (gm == null) return;
            var s = gm.State;
            bool has = s.mixOutput != null;
            float dt = Time.deltaTime;
            if (has && !had)
            {
                color = SerumTexts.Color(s.mixOutput, gm.Config);
                vial.gameObject.SetActive(true);
                vial.localScale = baseScale;
                t = 0f;
                vanish = 0f;
                if (AudioService.Instance != null) AudioService.Instance.Play("latch", 0.9f, 1.2f);
            }
            else if (!has && had) vanish = 0.2f;
            had = has;

            if (has)
            {
                t += dt;
                if (t < flightTime)
                {
                    float u = t / flightTime;
                    vial.localPosition = Vector3.Lerp(ejectFrom, restPos, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * arcHeight);
                    vial.localRotation = Quaternion.Euler(u * 540f, u * 200f, u * 360f);
                    Tint(1.6f);
                }
                else
                {
                    float k = t - flightTime;
                    float bounce = k < 0.35f ? Mathf.Abs(Mathf.Sin(k * Mathf.PI / 0.35f)) * 0.08f * (1f - k / 0.35f) : 0f;
                    // Schwebt einladend pulsierend über der Ablage + farbiges Dampffähnchen (D211)
                    vial.localPosition = restPos + Vector3.up * (0.045f + bounce + 0.022f * Mathf.Sin(Time.time * 3.6f));
                    vial.localRotation = Quaternion.Euler(0f, Time.time * 75f, 0f);
                    Tint(1.4f + 0.7f * Mathf.Sin(Time.time * 4.5f));
                    if (steamPs != null)
                    {
                        steamMain.startColor = new Color(color.r, color.g, color.b, 0.55f);
                        if (!steamPs.isPlaying) steamPs.Play();
                    }
                }
            }
            else
            {
                if (steamPs != null && steamPs.isPlaying) steamPs.Stop();
                if (vanish > 0f)
                {
                    vanish -= dt;
                    vial.localScale = baseScale * Mathf.Max(0f, vanish / 0.2f);
                    if (vanish <= 0f) vial.gameObject.SetActive(false);
                }
            }
        }

        void Tint(float emission)
        {
            vialRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, color);
            mpb.SetColor(EmissionColor, color * emission * 2.5f);
            vialRenderer.SetPropertyBlock(mpb);
        }
    }
}
