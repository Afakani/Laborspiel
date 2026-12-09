using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Gas- und Sprüh-Animation in Kammer B-12 (D188):
    /// Beim Sprühen schießen drei Druck-Sprühstrahlen aus den Deckendüsen nach unten, eine farbige
    /// Gaswolke wirbelt ums Tier, die drei Düsen-Lichtkegel und Spotlichter flammen intensiv in Serumfarbe auf
    /// und die Düsenringe glühen mit. Während der Vernichtung (ChamberFire) tritt das Gas zurück.
    /// </summary>
    public class ChamberGas : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer gas;
        [SerializeField] Renderer[] nozzleRings = new Renderer[0];
        [SerializeField] Renderer[] nozzleCones = new Renderer[0];
        [SerializeField] Light[] nozzleLights = new Light[0];
        [SerializeField] ParticleSystem[] sprayJets = new ParticleSystem[0];
        [SerializeField] ParticleSystem sprayCloud;

        MaterialPropertyBlock mpb;
        Color color = new Color(0.43f, 1f, 0.29f);
        readonly Color idleGreen = new Color(0.43f, 1f, 0.29f);
        float flash;
        float jetTimer;

        /// <summary>Feuer-Anteil 0..1 (ChamberFire): Gas tritt zurück, Düsenringe glühen orange.</summary>
        public float FireAmount { get; set; }

        void Awake() => mpb = new MaterialPropertyBlock();
        void OnEnable() => EventBus.SerumSprayed += OnSprayed;
        void OnDisable() => EventBus.SerumSprayed -= OnSprayed;

        void OnSprayed(Color c)
        {
            color = c;
            var gm = GameManager.Instance;
            flash = gm != null ? Mathf.Max(1.6f, gm.Config.animal.gasFlashSec) : 1.8f;
            jetTimer = 1.35f;

            // Sofortiger Druck-Sprühstoß aus allen 3 Deckendüsen + farbige Gaswolke
            var burstCol = new Color(c.r, c.g, c.b, 0.85f);
            foreach (var ps in sprayJets)
            {
                if (ps == null) continue;
                var main = ps.main;
                main.startColor = burstCol;
                ps.Emit(18);
            }
            if (sprayCloud != null)
            {
                var main = sprayCloud.main;
                main.startColor = new Color(c.r, c.g, c.b, 0.55f);
                sprayCloud.Emit(24);
            }
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var v = gm.Config.animalVisuals;
            float dt = gm.Clock.DeltaTime;
            float total = Mathf.Max(1.6f, gm.Config.animal.gasFlashSec);
            flash = Mathf.Max(0f, flash - dt);
            jetTimer = Mathf.Max(0f, jetTimer - dt);

            float k = total > 0f ? flash / total : 0f;
            float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 24f);
            float alpha = Mathf.Lerp(v.gasIdleAlpha, Mathf.Min(0.55f, v.gasFlashAlpha * 1.35f), k) * (1f - FireAmount);

            // Anhaltender Sprühnebel aus den 3 Düsen während jetTimer > 0
            float jetRate = jetTimer > 0f && FireAmount < 0.1f ? 42f * (jetTimer / 1.35f) : 0f;
            foreach (var ps in sprayJets)
            {
                if (ps == null) continue;
                var em = ps.emission;
                em.rateOverTime = jetRate;
            }
            if (sprayCloud != null)
            {
                var em = sprayCloud.emission;
                em.rateOverTime = jetTimer > 0f && FireAmount < 0.1f ? 22f * (jetTimer / 1.35f) : 0f;
            }

            ColorUtility.TryParseHtmlString(gm.Config.chamberFire.nozzleColor, out var fireColor);
            var activeCol = Color.Lerp(idleGreen, color, Mathf.Clamp01(k * 1.4f));
            var ringColor = Color.Lerp(color, fireColor, FireAmount);
            var c = color;
            c.a = alpha;
            if (gas != null)
            {
                gas.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(EmissionId, color * (0.45f + 1.8f * k * pulse));
                gas.SetPropertyBlock(mpb);
            }

            foreach (var r in nozzleRings)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, ringColor);
                mpb.SetColor(EmissionId, ringColor * (1f + 3.2f * Mathf.Max(k * pulse, FireAmount)));
                r.SetPropertyBlock(mpb);
            }

            // Lichtkegel & Spotlichter flammen beim Sprühen in Serumfarbe auf
            foreach (var cone in nozzleCones)
            {
                if (cone == null) continue;
                var cc = activeCol;
                cc.a = Mathf.Lerp(0.18f, 0.58f, k) * (1f - FireAmount);
                cone.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, cc);
                mpb.SetColor(EmissionId, activeCol * (0.4f + 2.2f * k * pulse));
                cone.SetPropertyBlock(mpb);
                float sx = 1f + 0.22f * k * pulse;
                cone.transform.localScale = new Vector3(sx, 1f, sx);
            }
            foreach (var l in nozzleLights)
            {
                if (l == null) continue;
                l.color = Color.Lerp(activeCol, fireColor, FireAmount);
                l.intensity = Mathf.Lerp(9f, 28f, k * pulse);
            }
        }
    }
}
