using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// 3D-Zustand der Mischstation (GDD 6.2): Rührer dreht beim Mischen, Schüssel in Farbe der Mischung,
    /// Tankfüllstände zeigen das Lager, Fläschchen im Regal in Serumfarbe.
    /// </summary>
    public class MixingStationVisuals : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Transform stirrer;
        [SerializeField] Renderer bowlLiquid;
        [SerializeField] Transform[] tankLiquids = new Transform[3];
        [SerializeField] Renderer[] vials = new Renderer[6];
        [SerializeField] float emissionStrength = 0.5f;
        [Header("Hebel (3 Stück) mit je einer Lampenreihe")]
        [SerializeField] Transform[] leverHandles = new Transform[3];
        [SerializeField] Renderer[] doseLamps = new Renderer[3 * MixingControls.LampsPerLever];
        [SerializeField] Renderer startLamp;
        [SerializeField] float leverRestDeg = 25f;
        [Header("Zug-Animation")]
        [Tooltip("Winkel, bis zu dem der Hebel beim Ziehen zum Spieler kippt")]
        [SerializeField] float leverPulledDeg = -60f;
        [SerializeField] float leverSpring = 260f;
        [SerializeField] float leverDamping = 16f;
        [Tooltip("Höchstens so lange zieht der Hebel nach dem Auslösen zum Anschlag, bevor er zurückfedert (s)")]
        [SerializeField] float leverKickTime = 0.4f;

        /// <summary>Flüssigkeit in der Rührschüssel (wird von MixingJuice gesteuert).</summary>
        public Renderer BowlLiquid => bowlLiquid;

        float[] leverAngle;
        float[] lampPop;
        float[] tankFill;
        float[] leverVel;
        float[] leverKick;
        int[] lastDose;
        InteractionSystem interaction;
        Color[] substanceColors;

        MaterialPropertyBlock mpb;
        Vector3[] tankBaseScale, tankBasePos;
        string vialKey;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            leverAngle = new float[leverHandles.Length];
            leverVel = new float[leverHandles.Length];
            lampPop = new float[leverHandles.Length];
            leverKick = new float[leverHandles.Length];
            lastDose = new int[leverHandles.Length];
            for (int i = 0; i < leverAngle.Length; i++) leverAngle[i] = leverRestDeg;
            tankFill = new float[tankLiquids.Length];
            for (int i = 0; i < tankFill.Length; i++) tankFill[i] = -1f;
            tankBaseScale = new Vector3[tankLiquids.Length];
            tankBasePos = new Vector3[tankLiquids.Length];
            for (int i = 0; i < tankLiquids.Length; i++)
            {
                tankBaseScale[i] = tankLiquids[i].localScale;
                tankBasePos[i] = tankLiquids[i].localPosition;
            }
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var s = gm.State;
            var cfg = gm.Config;

            bool mixing = MixingLogic.IsMixing(s);
            if (mixing) stirrer.Rotate(0f, cfg.mixing.stirSpeedDeg * gm.Clock.DeltaTime, 0f, Space.Self);

            // Füllstand: voller Tank bei sliderMax Einheiten; unten bleibt der Boden stehen
            for (int i = 0; i < tankLiquids.Length; i++)
            {
                float want = Mathf.Clamp((s.substances[i] - s.mix[i]) / (float)cfg.mixing.sliderMax, 0.02f, 1f);   // Hebel gezogen: Tank wird sofort leerer
                // Pegel sinkt und steigt weich statt zu springen
                tankFill[i] = tankFill[i] < 0f ? want : Mathf.Lerp(tankFill[i], want, 1f - Mathf.Exp(-6f * gm.Clock.DeltaTime));
                float k = tankFill[i];
                var sc = tankBaseScale[i];
                tankLiquids[i].localScale = new Vector3(sc.x, sc.y * k, sc.z);
                tankLiquids[i].localPosition = tankBasePos[i] - new Vector3(0f, sc.y * (1f - k), 0f);
            }

            RefreshVials(s, cfg);
            RefreshLevers(s, cfg, gm.Clock.DeltaTime);
        }

        /// <summary>Hebel kippen beim Halten zum Spieler, schlagen beim Zug ganz durch und federn in die Ruhelage zurück
        /// (je nach Dosis etwas weiter vorn); Lampen zeigen die Dosis in Stoff-Farbe.</summary>
        void RefreshLevers(GameState s, GameConfig cfg, float dt)
        {
            if (leverHandles.Length == 0 || leverHandles[0] == null) return;
            if (substanceColors == null)
            {
                substanceColors = new Color[3];
                for (int i = 0; i < 3; i++)
                    if (!ColorUtility.TryParseHtmlString(cfg.substances[i].color, out substanceColors[i])) substanceColors[i] = Color.white;
            }
            int lamps = MixingControls.LampsPerLever;
            if (interaction == null) interaction = FindAnyObjectByType<InteractionSystem>();
            var held = interaction != null && interaction.IsHoldingActive ? interaction.Current as MixingLever : null;
            dt = Mathf.Min(dt, 0.05f);
            for (int i = 0; i < leverHandles.Length; i++)
            {
                int dose = s.mix[i];
                // Ruhelage je nach Dosis (hinten = 0, vorn = Anschlag)
                float rest = Mathf.Lerp(leverRestDeg, -leverRestDeg * 0.4f, Mathf.Clamp01(dose / (float)cfg.mixing.sliderMax));
                if (dose > lastDose[i]) { leverKick[i] = leverKickTime; lampPop[i] = 1f; }   // Zug ausgelöst: ganz durchziehen
                lampPop[i] = Mathf.MoveTowards(lampPop[i], 0f, dt * 2.5f);
                lastDose[i] = dose;
                float target = rest;
                if (leverKick[i] > 0f)
                {
                    leverKick[i] -= dt;
                    target = leverPulledDeg;
                    if (leverAngle[i] <= leverPulledDeg + 4f) leverKick[i] = 0f;   // unten angekommen: zurückfedern
                }
                else if (held != null && held.Control == MixingLever.Kind.Lever && held.Index == i)
                {
                    // Beim Halten folgt der Hebel dem Haltebalken zum Spieler hin
                    float p = interaction.Progress;
                    target = Mathf.Lerp(rest, leverPulledDeg, 1f - (1f - p) * (1f - p));
                }
                // Feder mit leichtem Nachschwingen
                leverVel[i] += (target - leverAngle[i]) * leverSpring * dt;
                leverVel[i] *= Mathf.Exp(-leverDamping * dt);
                leverAngle[i] += leverVel[i] * dt;
                leverHandles[i].localRotation = Quaternion.Euler(leverAngle[i], 0f, 0f);
                for (int k = 0; k < lamps; k++)
                {
                    var lamp = doseLamps[i * lamps + k];
                    if (k < dose)
                    {
                        // Lampen atmen leicht in der Farbe des Hebels, die neueste blitzt kurz auf
                        float pulse = 0.85f + 0.2f * Mathf.Sin(Time.time * 4f + k * 0.7f + i);
                        float pop = k == dose - 1 ? lampPop[i] * 1.3f : 0f;
                        Tint(lamp, Color.Lerp(substanceColors[i], Color.white, pop * 0.5f), pulse + pop);
                    }
                    else Tint(lamp, new Color(0.38f, 0.34f, 0.28f), 0.15f);
                }
            }
            if (startLamp != null)
            {
                bool ready = MixingLogic.CanMix(s, cfg);
                Tint(startLamp, ready ? new Color(0.95f, 0.1f, 0.08f) : new Color(0.3f, 0.05f, 0.05f), ready ? 1f : 0.1f);   // roter Pilztaster
            }
        }

        void RefreshVials(GameState s, GameConfig cfg)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var serum in s.serums) sb.Append(serum.dose.Key).Append(serum.stage).Append(serum.ultimateId).Append('|');
            string key = sb.ToString();
            if (key == vialKey) return;
            vialKey = key;
            for (int i = 0; i < vials.Length; i++)
            {
                bool on = i < s.serums.Count;
                vials[i].gameObject.SetActive(on);
                if (on) Tint(vials[i], SerumTexts.Color(s.serums[i], cfg));
            }
        }

        void Tint(Renderer r, Color c, float emission = -1f)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, c);
            mpb.SetColor(EmissionColor, c * (emission < 0f ? emissionStrength : emission * 2.5f));
            r.SetPropertyBlock(mpb);
        }
    }
}
