using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Spielgefühl (Juice) der Mischstation, alles nur Anzeige und Ton, keine Spielregeln:
    /// 1 Hebel: Einrast-Klick, Squash am Griff. 2 Dosis-Lampen und Zahlen pulsieren (siehe MixingStationVisuals, MixInfoCard).
    /// 3 Schüssel: Flüssigkeit wechselt live die Farbe, Blasen, Licht beim Start. 4 MISCHEN-Knopf wird eingedrückt,
    /// leichtes Kamerawackeln und ein Brummen, das bis zum fertigen Serum ansteigt.
    /// 5 Ergebnis: guter Mix mit Funken, Lichtblitz und hellem Ton; schlechter Mix mit wackelndem Pult, rotem Blinklicht, Zischen.
    /// 6 Flüssigkeit schwappt nach dem Mischen nach.
    /// </summary>
    public class MixingJuice : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Header("Teile (vom Labor-Bau verdrahtet)")]
        [SerializeField] Transform[] leverKnobs = new Transform[3];
        [SerializeField] Transform startButton;
        [SerializeField] ParticleSystem bubbles;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] ParticleSystem smoke;
        [SerializeField] Light bowlLight;
        [SerializeField] Light warnLight;
        [SerializeField] Renderer warnLamp;
        [SerializeField] Renderer preMixLiquid;
        [SerializeField] Transform preMixPivot;
        [SerializeField] ParticleSystem preMixBubbles;

        [Tooltip("Flüssigkeit ist eine flache Scheibe im Schauglas: Farbe und Helligkeit statt Füllhöhe")]
        [SerializeField] bool flatLiquid;

        [Header("Werte")]
        [Tooltip("Ein Mix mit Stabilität darunter gilt als schlecht (Pult wackelt, rotes Blinklicht)")]
        [SerializeField] float badStabilityBelow = 40f;
        [SerializeField] float sloshSeconds = 1.3f;
        [SerializeField] float failSeconds = 1.8f;
        [SerializeField] float buttonPressDepth = 0.03f;
        [SerializeField] float nearDistance = 6f;

        MixingStationVisuals visuals;
        MaterialPropertyBlock mpb;
        Vector3[] knobBase;
        float[] squash;
        int[] lastDose;
        Vector3 buttonBase, rootBase;
        float press, pressHold;

        Transform liquid;
        Renderer liquidRenderer;
        Vector3 liquidScale, liquidPos;
        Color liquidColor = Color.white;
        Color preMixColor = Color.white;
        float liquidFill, preMixFill;
        float slosh;

        bool wasMixing;
        float flash, stationShake, warn;
        AudioSource hum;
        InteractionSystem interaction;
        CameraShake camShake;
        FirstPersonController player;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            visuals = GetComponent<MixingStationVisuals>();
        }

        void Start()
        {
            squash = new float[leverKnobs.Length];
            lastDose = new int[leverKnobs.Length];
            knobBase = new Vector3[leverKnobs.Length];
            for (int i = 0; i < leverKnobs.Length; i++)
                if (leverKnobs[i] != null) knobBase[i] = leverKnobs[i].localScale;
            if (startButton != null) buttonBase = startButton.localPosition;
            rootBase = transform.localPosition;
            if (visuals != null && visuals.BowlLiquid != null)
            {
                liquidRenderer = visuals.BowlLiquid;
                liquid = liquidRenderer.transform;
                liquidScale = liquid.localScale;
                liquidPos = liquid.localPosition;
            }
            if (bowlLight != null) bowlLight.intensity = 0f;
            if (warnLight != null) warnLight.intensity = 0f;
            SetWarnLamp(false);
        }

        void OnEnable() => EventBus.SerumMixed += OnMixed;

        void OnDisable()
        {
            EventBus.SerumMixed -= OnMixed;
            if (hum != null) hum.Stop();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || liquid == null) return;
            var s = gm.State;
            var cfg = gm.Config;
            float dt = gm.Clock.DeltaTime;
            float t = gm.Clock.Time;
            bool mixing = MixingLogic.IsMixing(s);
            float progress = mixing ? 1f - Mathf.Clamp01(s.mixTimer / Mathf.Max(0.01f, cfg.mixing.mixTimeSec)) : 0f;

            if (interaction == null) interaction = FindAnyObjectByType<InteractionSystem>();
            bool near = IsNear();

            Levers(s, dt);
            Bowl(s, cfg, dt, t, mixing);
            UpdatePreMix(s, cfg, dt, t, mixing, progress);
            Button(dt, mixing, progress, near);
            Hum(gm, mixing, progress);
            Lights(dt, t, mixing, progress);
            FailFx(dt, near);
            wasMixing = mixing;
        }

        // ---------- 1 Hebel ----------
        void Levers(GameState s, float dt)
        {
            for (int i = 0; i < leverKnobs.Length; i++)
            {
                int dose = s.mix[i];
                if (dose > lastDose[i])
                {
                    squash[i] = 1f;
                    // Klick wird mit jeder Dosis höher: man hört, wie voll der Hebel ist
                    Play("latch", 0.85f + 0.05f * dose, 0.9f);
                    if (bubbles != null) bubbles.Emit(5);
                }
                else if (dose < lastDose[i] && dose == 0) Play("click", 0.8f, 0.7f);
                lastDose[i] = dose;

                squash[i] = Mathf.MoveTowards(squash[i], 0f, dt * 3.2f);
                if (leverKnobs[i] == null) continue;
                float e = squash[i] * squash[i];
                float wobble = Mathf.Sin(squash[i] * 9f) * squash[i] * 0.12f;
                var b = knobBase[i];
                leverKnobs[i].localScale = new Vector3(b.x * (1f + 0.4f * e - wobble), b.y * (1f - 0.35f * e + wobble), b.z * (1f + 0.4f * e - wobble));
            }
        }

        // ---------- 3 und 6 Schüssel ----------
        void Bowl(GameState s, GameConfig cfg, float dt, float t, bool mixing)
        {
            int total = s.mix.Total;
            bool show = mixing || total > 0 || slosh > 0f;
            if (!show)
            {
                if (liquid.gameObject.activeSelf) liquid.gameObject.SetActive(false);
                liquidFill = 0f;
                return;
            }
            if (!liquid.gameObject.activeSelf)
            {
                liquid.gameObject.SetActive(true);
                if (total > 0) liquidColor = MixColor(s.mix, cfg);
            }

            Color targetColor = liquidColor;
            float targetFill;
            if (mixing && s.mixPending.HasValue)
            {
                targetColor = MixColor(s.mixPending.Value, cfg);
                targetFill = 0.8f;
            }
            else if (total > 0)
            {
                targetColor = MixColor(s.mix, cfg);
                targetFill = Mathf.Clamp(0.22f + 0.07f * total, 0.22f, 0.8f);
            }
            else targetFill = 0.8f;   // Nachschwappen

            float k = 1f - Mathf.Exp(-8f * dt);
            liquidColor = Color.Lerp(liquidColor, targetColor, k);
            liquidFill = Mathf.Lerp(liquidFill, targetFill, k);

            // Füllstand von unten (Unity-Zylinder ist 2 m hoch, Skala y = halbe Höhe)
            float fill = Mathf.Max(0.05f, liquidFill);
            if (flatLiquid)
            {
                float wob = 0f;
                if (slosh > 0f)
                {
                    slosh = Mathf.Max(0f, slosh - dt);
                    wob = Mathf.Sin(t * 17f) * 0.06f * (slosh / sloshSeconds);
                }
                else if (mixing) wob = Mathf.Sin(t * 9f) * 0.03f;
                liquid.localPosition = liquidPos;
                liquid.localScale = liquidScale * (1f + wob);
                Tint(liquidRenderer, liquidColor, 0.3f + 0.5f * fill + (mixing ? 0.25f * Mathf.Sin(t * 8f) : 0f));
                if (bubbles != null)
                {
                    var fm = bubbles.main;
                    fm.startColor = Color.Lerp(Color.white, liquidColor, 0.5f);
                    var fe = bubbles.emission;
                    fe.rateOverTime = mixing ? 45f : 0f;
                }
                return;
            }
            float bottom = liquidPos.y - liquidScale.y;
            var sc = liquidScale;
            sc.y = liquidScale.y * fill;
            Vector3 pos = new Vector3(liquidPos.x, bottom + liquidScale.y * fill, liquidPos.z);
            Quaternion rot = Quaternion.identity;

            if (slosh > 0f)
            {
                slosh = Mathf.Max(0f, slosh - dt);
                float f = slosh / sloshSeconds;
                float amp = f * f;
                rot = Quaternion.Euler(Mathf.Sin(t * 13f) * 9f * amp, 0f, Mathf.Cos(t * 10f) * 9f * amp);
                sc.y *= 1f + Mathf.Sin(t * 17f) * 0.1f * amp;
                sc.x *= 1f + Mathf.Cos(t * 15f) * 0.05f * amp;
                sc.z *= 1f - Mathf.Cos(t * 15f) * 0.05f * amp;
            }
            else if (mixing)
            {
                // beim Rühren wellt die Oberfläche leicht
                sc.y *= 1f + Mathf.Sin(t * 9f) * 0.03f;
            }
            liquid.localPosition = pos;
            liquid.localScale = sc;
            liquid.localRotation = rot;
            Tint(liquidRenderer, liquidColor, 0.55f + (mixing ? 0.25f * Mathf.Sin(t * 8f) : 0f));

            if (bubbles != null)
            {
                var main = bubbles.main;
                main.startColor = Color.Lerp(Color.white, liquidColor, 0.5f);
                var em = bubbles.emission;
                em.rateOverTime = mixing ? 45f : 0f;
            }
        }

        // ---------- Gläsernes Live-Vor-Mischgefäß hinter dem MISCHEN-Knopf (D192) ----------
        void UpdatePreMix(GameState s, GameConfig cfg, float dt, float t, bool mixing, float progress)
        {
            if (preMixLiquid == null || preMixPivot == null) return;
            int total = s.mix.Total;
            bool hasPending = mixing && s.mixPending.HasValue;
            bool show = total > 0 || (hasPending && progress < 0.96f);

            float targetFill = 0f;
            Dose activeDose = s.mix;
            if (hasPending)
            {
                activeDose = s.mixPending.Value;
                float startFill = Mathf.Clamp(0.24f + 0.085f * activeDose.Total, 0.24f, 0.96f);
                targetFill = startFill * (1f - progress);
            }
            else if (total > 0)
            {
                targetFill = Mathf.Clamp(0.22f + 0.085f * total, 0.22f, 0.96f);
            }

            float k = 1f - Mathf.Exp(-9f * dt);
            preMixFill = Mathf.Lerp(preMixFill, show ? targetFill : 0f, k);

            bool visible = preMixFill > 0.02f;
            if (preMixLiquid.gameObject.activeSelf != visible)
                preMixLiquid.gameObject.SetActive(visible);

            if (!visible)
            {
                if (preMixBubbles != null)
                {
                    var em = preMixBubbles.emission;
                    em.rateOverTime = 0f;
                }
                return;
            }

            // Farbe & Helligkeit je nach Serum: stabil/C-04/golden -> heller & klarer; riskant/hochdosiert -> dunkler & intensiver
            Color rawCol = MixColor(activeDose, cfg);
            float stab01 = Mathf.Clamp01(Formula.Stability(activeDose, cfg) / 100f);
            float bright = Mathf.Lerp(0.42f, 1.28f, stab01);
            Color shaded = new Color(
                Mathf.Clamp01(rawCol.r * bright + (stab01 > 0.72f ? 0.14f : 0f)),
                Mathf.Clamp01(rawCol.g * bright + (stab01 > 0.72f ? 0.14f : 0f)),
                Mathf.Clamp01(rawCol.b * bright + (stab01 > 0.72f ? 0.14f : 0f)),
                1f);
            if (preMixFill < 0.08f) preMixColor = shaded;
            else preMixColor = Color.Lerp(preMixColor, shaded, k);

            float agitation = Mathf.Lerp(1.8f, 0.45f, stab01) + (mixing ? 1.2f : 0f);
            float bob = Mathf.Sin(t * (5.5f + agitation * 3.5f)) * (0.018f * agitation);
            preMixPivot.localScale = new Vector3(1f, Mathf.Clamp(preMixFill + bob, 0.02f, 1.0f), 1f);
            float glow = Mathf.Lerp(0.35f, 1.25f, stab01) + (mixing ? 0.35f * Mathf.Sin(t * 14f) : 0.12f * Mathf.Sin(t * 4f));
            Tint(preMixLiquid, preMixColor, glow);

            if (preMixBubbles != null)
            {
                var main = preMixBubbles.main;
                main.startColor = Color.Lerp(preMixColor, Color.white, 0.38f);
                var em = preMixBubbles.emission;
                em.rateOverTime = mixing ? 34f : Mathf.Lerp(6f, 24f, (1f - stab01) * 0.65f + Mathf.Clamp01(activeDose.Total / 8f) * 0.35f);
            }
        }

        static Color MixColor(Dose d, GameConfig cfg)
        {
            float tot = Mathf.Max(1, d.Total);
            Color c = Color.black;
            for (int i = 0; i < 3; i++)
            {
                if (!ColorUtility.TryParseHtmlString(cfg.substances[i].color, out var sc)) sc = Color.white;
                c += sc * (d[i] / tot);
            }
            c.a = 1f;
            return c;
        }

        // ---------- 4 MISCHEN-Knopf ----------
        void Button(float dt, bool mixing, float progress, bool near)
        {
            if (startButton == null) return;
            if (mixing && !wasMixing)
            {
                pressHold = 0.35f;
                Play("latch", 0.6f, 1f);
            }
            pressHold = Mathf.Max(0f, pressHold - dt);
            float target = pressHold > 0f ? 1f : 0f;
            // beim Halten der Taste sinkt der Knopf mit dem Haltebalken
            if (interaction != null && interaction.IsHoldingActive && interaction.Current is MixingLever l && l.Control == MixingLever.Kind.Start)
                target = Mathf.Max(target, interaction.Progress * 0.85f);
            press = Mathf.MoveTowards(press, target, dt * 9f);
            startButton.localPosition = buttonBase + new Vector3(0f, -buttonPressDepth * press, 0f);
        }

        void Hum(GameManager gm, bool mixing, float progress)
        {
            if (hum == null)
            {
                var audio = AudioService.Instance;
                var clip = audio != null ? audio.GetClip("hum_loop") : null;
                if (clip == null) return;
                hum = gameObject.AddComponent<AudioSource>();
                hum.clip = clip;
                hum.loop = true;
                hum.playOnAwake = false;
                hum.spatialBlend = 0f;
            }
            if (mixing)
            {
                float level = AudioService.Instance != null ? AudioService.Instance.SfxLevel : 0f;
                hum.volume = level * Mathf.Lerp(0.35f, 1f, progress);
                hum.pitch = Mathf.Lerp(0.8f, 1.5f, progress);
                if (!hum.isPlaying) hum.Play();
            }
            else if (hum.isPlaying) hum.Stop();
        }

        void Lights(float dt, float t, bool mixing, float progress)
        {
            if (mixing && !wasMixing) flash = Mathf.Max(flash, 0.6f);   // Glas leuchtet beim Start kurz auf
            flash = Mathf.Max(0f, flash - dt * 2.2f);
            if (bowlLight != null)
            {
                bowlLight.color = Color.Lerp(liquidColor, Color.white, flash > 0.6f ? 0.6f : 0.15f);
                float steady = mixing ? 0.5f + 0.25f * Mathf.Sin(t * 7f) + 0.5f * progress : 0f;
                bowlLight.intensity = steady + flash * 4f;
            }
        }

        // ---------- 5 Ergebnis ----------
        void OnMixed(Serum serum)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            slosh = sloshSeconds;

            bool special = serum.stage == SerumStage.Raw;
            float stability = Formula.Stability(serum.dose, gm.Config);
            bool bad = !special && stability < badStabilityBelow;
            if (bad)
            {
                warn = failSeconds;
                stationShake = 0.7f;
                Play("hiss", 0.9f, 1f);
                Play("warn", 0.75f, 1f);
                if (smoke != null) smoke.Emit(28);
                if (IsNear()) CamShake(0.3f);
            }
            else
            {
                flash = 1f;
                Play("ding", special ? 1.25f : 1f, 1f);
                if (sparks != null) sparks.Emit(special ? 70 : 40);
                if (IsNear()) CamShake(0.06f);
            }
        }

        void FailFx(float dt, bool near)
        {
            if (stationShake > 0f)
            {
                stationShake = Mathf.Max(0f, stationShake - dt);
                float f = stationShake / 0.7f;
                transform.localPosition = rootBase + new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f) * (0.05f * f);
            }
            else if (transform.localPosition != rootBase) transform.localPosition = rootBase;

            bool on = false;
            if (warn > 0f)
            {
                warn = Mathf.Max(0f, warn - dt);
                on = Mathf.Repeat(warn * 3.5f, 1f) > 0.45f;
            }
            if (warnLight != null) warnLight.intensity = on ? 5f : 0f;
            SetWarnLamp(on);
        }

        void SetWarnLamp(bool on)
        {
            if (warnLamp == null) return;
            warnLamp.GetPropertyBlock(mpb);
            var c = on ? new Color(1f, 0.12f, 0.1f) : new Color(0.22f, 0.04f, 0.04f);
            mpb.SetColor(BaseColor, c);
            mpb.SetColor(EmissionColor, on ? c * 3f : Color.black);
            warnLamp.SetPropertyBlock(mpb);
        }

        // ---------- Hilfen ----------
        bool IsNear()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            return player != null && (player.transform.position - transform.position).sqrMagnitude < nearDistance * nearDistance;
        }

        void CamShake(float amount)
        {
            if (camShake == null) camShake = FindAnyObjectByType<CameraShake>();
            if (camShake != null) camShake.Add(amount);
        }

        static void Play(string id, float pitch, float volume)
        {
            if (AudioService.Instance != null) AudioService.Instance.Play(id, pitch, volume);
        }

        void Tint(Renderer r, Color c, float emission)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, c);
            mpb.SetColor(EmissionColor, c * (emission * 2.5f));
            r.SetPropertyBlock(mpb);
        }

        void LateUpdate()
        {
            // Kamerawackeln beim Mischen: minimal, wird mit dem Fortschritt etwas stärker
            var gm = GameManager.Instance;
            if (gm == null || !MixingLogic.IsMixing(gm.State) || !IsNear()) return;
            float p = 1f - Mathf.Clamp01(gm.State.mixTimer / Mathf.Max(0.01f, gm.Config.mixing.mixTimeSec));
            CamShake(Mathf.Lerp(0.025f, 0.07f, p));
        }
    }
}
