using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Führt die Ego-Effekte beim Selbst-Verkosten eigener Seren aus (D201/D205):
    /// Wachstum (Augenhöhe &amp; schwerer Schritt), Übelkeit/Kotzen (3D-Partikelstrahl + 10 s Regenbogen-Kotzpfützen
    /// am Boden), Regenbogen-Bildschirm, FOV-Pumpen, Kuh-Halluzinationen und Direktor-Spruch.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class PlayerSerumEffects : MonoBehaviour
    {
        public static PlayerSerumEffects Instance { get; private set; }

        class Puddle
        {
            public GameObject root;
            public Renderer[] blobs;
            public float[] hueOffsets;
            public float age;
            public float baseScale;
        }

        const float PuddleLifetime = 10f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        FirstPersonController fpc;
        CameraShake shake;
        ParticleSystem pukePs;
        ParticleSystem.MainModule pukeMain;
        Image overlay;
        Material puddleMat;
        MaterialPropertyBlock mpb;
        readonly List<Puddle> puddles = new List<Puddle>();

        TastingEffect current;
        float timeLeft;
        float totalDuration;
        int pukeLeft;
        float pukeTimer;
        float cowTimer;
        float curHeight;
        float curSpeed = 1f;
        float curWobble;
        float curFov;

        public bool Active => timeLeft > 0f;

        void Awake()
        {
            Instance = this;
            fpc = GetComponent<FirstPersonController>();
            shake = GetComponent<CameraShake>();
            mpb = new MaterialPropertyBlock();
        }

        void Start()
        {
            BuildPukeEmitter();
            FindOverlay();
        }

        void OnDestroy()
        {
            ClearPuddles();
            if (puddleMat != null) Destroy(puddleMat);
            if (Instance == this) Instance = null;
        }

        public void SetOverlay(Image img) => overlay = img;

        void FindOverlay()
        {
            if (overlay != null) return;
            var go = GameObject.Find("TastingOverlay");
            if (go != null) overlay = go.GetComponent<Image>();
        }

        public void Apply(TastingEffect fx)
        {
            if (fx.soberCure)
            {
                ClearImmediate();
                AudioService.Instance?.Play("ding", 0.9f, 0.7f);
                return;
            }
            if (fx.neutralized)
            {
                AudioService.Instance?.Play("click", 0.85f, 0.7f);
                return;
            }

            current = fx;
            totalDuration = Mathf.Max(4f, fx.duration);
            timeLeft = totalDuration;
            pukeLeft = fx.pukeBursts;
            pukeTimer = fx.pukeBursts > 0 ? 0.55f : 0f;
            cowTimer = fx.cowHallucination ? 1.8f : 0f;

            // Sofortiges akustisches & haptisches Feedback beim Schlucken
            AudioService.Instance?.Play("bubble", fx.effA >= 2 ? 0.72f : 1.05f, 0.95f);
            if (fx.ultimate) AudioService.Instance?.Play("fanfare", 1.05f, 0.75f);
            if (fx.effA >= 3 && shake != null) shake.Add(0.55f);
            if (fx.directorScold)
                EventBus.RaiseDirectorSpeak(GameManager.Instance.Texts.Get("director.floor"));
        }

        public void ClearImmediate()
        {
            timeLeft = 0f;
            pukeLeft = 0;
            curHeight = 0f;
            curSpeed = 1f;
            curWobble = 0f;
            curFov = 0f;
            ApplyToController();
            if (overlay != null) overlay.color = Color.clear;
            ClearPuddles();
        }

        void ClearPuddles()
        {
            for (int i = 0; i < puddles.Count; i++)
                if (puddles[i].root != null) Destroy(puddles[i].root);
            puddles.Clear();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (DayCycle.Instance != null && DayCycle.Instance.Mode != DayMode.Play)
            {
                if (timeLeft > 0f || puddles.Count > 0) ClearImmediate();
                return;
            }

            float dt = gm.Clock.DeltaTime;
            if (dt <= 0f) return;

            UpdatePuddles(dt, gm.Clock.Time);

            float t = gm.Clock.Time;
            if (timeLeft > 0f)
            {
                timeLeft = Mathf.Max(0f, timeLeft - dt);
                // Weiches Ein- und Ausblenden in den ersten 0.8 s und letzten 2.0 s
                float fadeIn = Mathf.Clamp01((totalDuration - timeLeft) / 0.8f);
                float fadeOut = Mathf.Clamp01(timeLeft / 2.0f);
                float env = fadeIn * fadeOut;

                curHeight = Mathf.Lerp(curHeight, current.heightOffset * env, Mathf.Min(1f, dt * 4f));
                curSpeed = Mathf.Lerp(curSpeed, Mathf.Lerp(1f, current.speedMult, env), Mathf.Min(1f, dt * 4f));
                curWobble = Mathf.Lerp(curWobble, current.wobbleDeg * env, Mathf.Min(1f, dt * 4f));
                curFov = current.fovPump > 0f ? Mathf.Sin(t * 3.4f) * current.fovPump * env : Mathf.Lerp(curFov, 0f, Mathf.Min(1f, dt * 5f));

                // Kotz-Schübe
                if (pukeLeft > 0)
                {
                    pukeTimer -= dt;
                    if (pukeTimer <= 0f)
                    {
                        EmitPuke(current.rainbowPuke, current.effB);
                        pukeLeft--;
                        pukeTimer = Mathf.Max(1.15f, (totalDuration - 2.2f) / Mathf.Max(1, current.pukeBursts));
                    }
                }

                // Kuh-Halluzinationen bei extremem Laktat/4x4
                if (current.cowHallucination)
                {
                    cowTimer -= dt;
                    if (cowTimer <= 0f)
                    {
                        AudioService.Instance?.Play("moo", Random.Range(0.7f, 1.45f), 0.75f);
                        cowTimer = Random.Range(2.4f, 4.2f);
                    }
                }

                UpdateOverlay(t, env);
            }
            else if (Mathf.Abs(curHeight) > 0.002f || Mathf.Abs(curSpeed - 1f) > 0.002f || curWobble > 0.01f || Mathf.Abs(curFov) > 0.01f)
            {
                curHeight = Mathf.Lerp(curHeight, 0f, Mathf.Min(1f, dt * 5f));
                curSpeed = Mathf.Lerp(curSpeed, 1f, Mathf.Min(1f, dt * 5f));
                curWobble = Mathf.Lerp(curWobble, 0f, Mathf.Min(1f, dt * 5f));
                curFov = Mathf.Lerp(curFov, 0f, Mathf.Min(1f, dt * 5f));
                if (overlay != null) overlay.color = Color.clear;
            }

            ApplyToController();
        }

        void ApplyToController()
        {
            if (fpc == null) return;
            fpc.TastingHeightOffset = curHeight;
            fpc.TastingSpeedMultiplier = curSpeed;
            fpc.TastingWobbleDeg = curWobble;
            fpc.TastingWobbleFreq = current.wobbleFreq > 0.1f ? current.wobbleFreq : 1.6f;
            fpc.TastingFovOffset = curFov;
        }

        void UpdateOverlay(float t, float env)
        {
            FindOverlay();
            if (overlay == null) return;
            if (current.rainbowIntensity > 0.01f)
            {
                float hue = (t * (0.45f + current.effB * 0.12f)) % 1f;
                var c = Color.HSVToRGB(hue, 0.85f, 1f);
                float pulse = 0.8f + 0.2f * Mathf.Sin(t * 6.5f);
                c.a = current.rainbowIntensity * env * pulse;
                overlay.color = c;
            }
            else if (current.goldenGlow)
            {
                overlay.color = new Color(1f, 0.86f, 0.32f, 0.22f * env);
            }
            else if (current.nauseaGreen > 0.01f)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(t * 4.5f);
                overlay.color = new Color(0.45f, 0.88f, 0.25f, current.nauseaGreen * env * pulse);
            }
            else if (current.effA >= 4)
            {
                overlay.color = new Color(0.28f, 0.85f, 0.32f, 0.14f * env);
            }
            else
            {
                overlay.color = Color.clear;
            }
        }

        void EmitPuke(bool rainbow, int level)
        {
            if (pukePs != null)
            {
                if (rainbow)
                {
                    var g = new Gradient();
                    g.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(1f, 0.2f, 0.25f), 0f),
                            new GradientColorKey(new Color(1f, 0.88f, 0.15f), 0.25f),
                            new GradientColorKey(new Color(0.25f, 1f, 0.35f), 0.5f),
                            new GradientColorKey(new Color(0.2f, 0.75f, 1f), 0.75f),
                            new GradientColorKey(new Color(0.85f, 0.25f, 1f), 1f)
                        },
                        new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 1f) });
                    pukeMain.startColor = new ParticleSystem.MinMaxGradient(g);
                }
                else
                {
                    pukeMain.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.55f, 0.82f, 0.22f, 0.92f),
                        new Color(0.88f, 0.92f, 0.52f, 0.92f));
                }
                pukePs.Emit(22 + level * 8);
            }
            if (shake != null) shake.Add(0.32f + level * 0.1f);
            SpawnRainbowPuddle(level);
            AudioService.Instance?.Play("bubble", Random.Range(0.58f, 0.76f), 0.95f);
            AudioService.Instance?.Play("hiss", Random.Range(0.7f, 0.95f), 0.6f, 0.06f);
        }

        /// <summary>Erzeugt eine schillernde Regenbogen-Kotzpfütze am Boden vor dem Spieler für 10 Sekunden (D205).</summary>
        void SpawnRainbowPuddle(int level)
        {
            if (puddleMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                puddleMat = new Material(shader);
                puddleMat.SetFloat("_Smoothness", 0.92f);
                puddleMat.SetFloat("_Metallic", 0.08f);
                puddleMat.EnableKeyword("_EMISSION");
            }

            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 pos = transform.position + fwd * Random.Range(0.75f, 1.35f) + right * Random.Range(-0.28f, 0.28f);
            pos.y = transform.position.y + 0.014f;

            var root = new GameObject("RainbowPukePuddle");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            root.transform.localScale = Vector3.zero;

            // Haupt-Pfütze + 4 bunte Regenbogen-Spritzer für organische Klecks-Form
            const int blobCount = 5;
            var blobs = new Renderer[blobCount];
            var hues = new float[blobCount];
            float baseHue = Random.value;
            for (int i = 0; i < blobCount; i++)
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(cyl.GetComponent<Collider>());
                cyl.transform.SetParent(root.transform, false);
                float r = i == 0 ? 0.34f : Random.Range(0.11f, 0.22f);
                float dist = i == 0 ? 0f : Random.Range(0.18f, 0.42f);
                float ang = i * 72f * Mathf.Deg2Rad + Random.Range(-0.25f, 0.25f);
                cyl.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, i * 0.0012f, Mathf.Sin(ang) * dist);
                cyl.transform.localScale = new Vector3(r * 2f, 0.006f, r * Random.Range(1.65f, 2.25f));
                cyl.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                var rend = cyl.GetComponent<Renderer>();
                rend.sharedMaterial = puddleMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                blobs[i] = rend;
                hues[i] = (baseHue + i * 0.18f) % 1f;
            }

            puddles.Add(new Puddle
            {
                root = root,
                blobs = blobs,
                hueOffsets = hues,
                age = 0f,
                baseScale = 0.85f + Mathf.Clamp(level, 1, 4) * 0.16f
            });
        }

        void UpdatePuddles(float dt, float t)
        {
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i];
                if (p.root == null) { puddles.RemoveAt(i); continue; }
                p.age += dt;
                if (p.age >= PuddleLifetime)
                {
                    Destroy(p.root);
                    puddles.RemoveAt(i);
                    continue;
                }
                float grow = Mathf.Clamp01(p.age / 0.22f);
                float fade = p.age > PuddleLifetime - 1.5f ? Mathf.Clamp01((PuddleLifetime - p.age) / 1.5f) : 1f;
                float s = p.baseScale * grow * fade;
                p.root.transform.localScale = new Vector3(s, 1f, s);

                // Regenbogenfarben laufen lebendig über alle Kleckse durch
                for (int b = 0; b < p.blobs.Length; b++)
                {
                    if (p.blobs[b] == null) continue;
                    float hue = (p.hueOffsets[b] + t * 0.35f) % 1f;
                    var col = Color.HSVToRGB(hue, 0.92f, 1f);
                    p.blobs[b].GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, col);
                    mpb.SetColor(EmissionId, col * (0.45f * fade));
                    p.blobs[b].SetPropertyBlock(mpb);
                }
            }
        }

        void BuildPukeEmitter()
        {
            if (fpc == null || fpc.CameraRig == null) return;
            var go = new GameObject("PukeEmitter");
            go.transform.SetParent(fpc.CameraRig, false);
            go.transform.localPosition = new Vector3(0f, -0.22f, 0.38f);
            go.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            pukePs = go.AddComponent<ParticleSystem>();
            pukePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pukeMain = pukePs.main;
            pukeMain.playOnAwake = false;
            pukeMain.loop = false;
            pukeMain.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            pukeMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            pukeMain.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            pukeMain.gravityModifier = 1.35f;
            pukeMain.simulationSpace = ParticleSystemSimulationSpace.World;
            pukeMain.maxParticles = 160;

            var em = pukePs.emission;
            em.enabled = false;

            var shape = pukePs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.04f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = mat;
        }
    }
}
