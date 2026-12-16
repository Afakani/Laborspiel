using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Lampe am Bandmotor: grün im Betrieb, rot blinkend bei gerissenem Förderband (Prototyp motorLamp).</summary>
    public class BeltMotorFx : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer lamp;
        [SerializeField] Color okColor = new Color(0.27f, 0.82f, 0.31f);
        [SerializeField] Color brokenColor = new Color(1f, 0.16f, 0.1f);
        [SerializeField] float blinkFreq = 1.6f;

        MaterialPropertyBlock mpb;
        ParticleSystem smokePs, sparksPs;
        Light alarmLight;

        public void Setup(Renderer lampRenderer) => lamp = lampRenderer;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            BuildBrokenFx();
        }

        /// <summary>Dunkler Rauch, Funken &amp; Warnblinker am Bandmotor bei gerissenem Band (D211).</summary>
        void BuildBrokenFx()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");

            var sGo = new GameObject("MotorSmoke");
            sGo.transform.SetParent(transform, false);
            sGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            smokePs = sGo.AddComponent<ParticleSystem>();
            smokePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = smokePs.main;
            sm.playOnAwake = false;
            sm.loop = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
            sm.startColor = new Color(0.16f, 0.15f, 0.14f, 0.65f);
            sm.maxParticles = 40;
            var sem = smokePs.emission; sem.rateOverTime = 16f;
            var sr = sGo.GetComponent<ParticleSystemRenderer>();
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var sMat = new Material(shader);
            sMat.SetColor("_BaseColor", new Color(0.2f, 0.18f, 0.16f, 0.65f));
            sr.sharedMaterial = sMat;

            var fGo = new GameObject("MotorSparks");
            fGo.transform.SetParent(transform, false);
            fGo.transform.localPosition = new Vector3(0f, 0.65f, -0.1f);
            sparksPs = fGo.AddComponent<ParticleSystem>();
            sparksPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var fm = sparksPs.main;
            fm.playOnAwake = false;
            fm.loop = true;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            fm.gravityModifier = 1.1f;
            fm.startColor = new Color(1f, 0.82f, 0.25f, 1f);
            fm.maxParticles = 35;
            var fem = sparksPs.emission; fem.rateOverTime = 22f;
            var fr = fGo.GetComponent<ParticleSystemRenderer>();
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fMat = new Material(shader);
            fMat.SetColor("_BaseColor", new Color(1f, 0.88f, 0.35f, 1f));
            fr.sharedMaterial = fMat;

            var lGo = new GameObject("MotorAlarmLight");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0.2f, 1.05f, -0.15f);
            alarmLight = lGo.AddComponent<Light>();
            alarmLight.type = LightType.Point;
            alarmLight.color = brokenColor;
            alarmLight.range = 6.5f;
            alarmLight.intensity = 5.5f;
            alarmLight.shadows = LightShadows.None;
            alarmLight.enabled = false;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || lamp == null) return;
            bool broken = gm.State.beltBroken;
            bool on = !broken || Mathf.Repeat(gm.Clock.Time * blinkFreq * 1.4f, 1f) < 0.5f;
            var c = broken ? brokenColor : okColor;
            lamp.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(EmissionId, c * (on ? 2.4f : 0.1f));
            lamp.SetPropertyBlock(mpb);

            if (alarmLight != null) alarmLight.enabled = broken && on;
            if (smokePs != null)
            {
                if (broken && !smokePs.isPlaying) smokePs.Play();
                else if (!broken && smokePs.isPlaying) smokePs.Stop();
            }
            if (sparksPs != null)
            {
                if (broken && !sparksPs.isPlaying) sparksPs.Play();
                else if (!broken && sparksPs.isPlaying) sparksPs.Stop();
            }
        }
    }
}
