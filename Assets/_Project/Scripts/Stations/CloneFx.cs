using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Klon-Animation an der Klonröhre (D188):
    /// Beim Auslösen von Klonen (EventBus.LeverPulled(1)) flammt der Energiestrahl in der Glasröhre auf,
    /// drei Scan-Ringe fahren zügig von oben nach unten, die Kontrolllampe und das Klon-Licht pulsieren
    /// und beim Aufsetzen des Tiers auf das Förderband schießt eine Dampf-/Funkenwolke aus dem Sockel.
    /// </summary>
    public class CloneFx : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer beamRenderer;
        [SerializeField] Transform beamTransform;
        [SerializeField] Transform[] scanRings = new Transform[0];
        [SerializeField] Renderer lampRenderer;
        [SerializeField] Light cloneLight;
        [SerializeField] ParticleSystem baseBurst;

        const float AnimDuration = 1.9f;
        const float RingTopY = 6.2f;
        const float RingBotY = 0.65f;

        MaterialPropertyBlock mpb;
        float timer;
        bool burstFired;

        public void Setup(Renderer beam, Transform beamTf, Transform[] rings, Renderer lamp, Light light, ParticleSystem burst)
        {
            beamRenderer = beam;
            beamTransform = beamTf;
            scanRings = rings;
            lampRenderer = lamp;
            cloneLight = light;
            baseBurst = burst;
        }

        void Awake() => mpb = new MaterialPropertyBlock();
        void OnEnable() => EventBus.LeverPulled += OnLever;
        void OnDisable() => EventBus.LeverPulled -= OnLever;

        void OnLever(int idx)
        {
            if (idx != 1) return;
            timer = AnimDuration;
            burstFired = false;
            AudioService.Instance?.Play("hum_loop", 1.35f, 0.5f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool active = timer > 0f;
            if (active) timer = Mathf.Max(0f, timer - dt);

            float progress = active ? 1f - (timer / AnimDuration) : 0f;
            float env = active ? Mathf.Sin(progress * Mathf.PI) : 0f;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 22f);

            // Dampf- und Funkenstoß beim Aufsetzen auf das Förderband
            if (active && !burstFired && progress >= 0.42f)
            {
                burstFired = true;
                if (baseBurst != null) baseBurst.Emit(26);
                AudioService.Instance?.Play("ding", 0.92f, 0.55f);
            }

            // Energiestrahl in der Glasröhre
            Color cyan = new Color(0.24f, 0.96f, 0.78f);
            if (beamRenderer != null)
            {
                float alpha = active ? Mathf.Lerp(0.06f, 0.48f, env) * pulse : 0.05f;
                var c = cyan;
                c.a = alpha;
                beamRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(EmissionId, cyan * (active ? 0.6f + 2.8f * env * pulse : 0.25f));
                beamRenderer.SetPropertyBlock(mpb);
            }
            if (beamTransform != null)
            {
                float w = active ? 1f + env * 0.45f * pulse : 0.72f;
                beamTransform.localScale = new Vector3(w, 1f, w);
            }

            // 3 Scan-Ringe fahren zügig die Röhre herunter (im Leerlauf langsames Gleiten)
            for (int i = 0; i < scanRings.Length; i++)
            {
                var r = scanRings[i];
                if (r == null) continue;
                float phase = active
                    ? Mathf.Repeat(progress * 2.4f + i / 3f, 1f)
                    : Mathf.Repeat(Time.time * 0.14f + i / 3f, 1f);
                float y = Mathf.Lerp(RingTopY, RingBotY, phase);
                r.localPosition = new Vector3(0f, y, 0f);
                float s = active ? 1f + 0.12f * Mathf.Sin(Time.time * 24f + i) : 0.92f;
                r.localScale = new Vector3(s, 1f, s);
            }

            // Klon-Licht & Kontrolllampe
            if (cloneLight != null)
            {
                cloneLight.enabled = active;
                cloneLight.intensity = active ? 14f * env * pulse : 0f;
            }
            if (lampRenderer != null)
            {
                Color lc = active ? cyan : new Color(0.25f, 0.85f, 0.35f);
                lampRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, lc);
                mpb.SetColor(EmissionId, lc * (active ? 3.5f * pulse : 0.9f));
                lampRenderer.SetPropertyBlock(mpb);
            }
        }
    }
}
