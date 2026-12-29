using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lustig-ernster 3D-Direktor / Sowjet-Diktator oben auf dem Laufsteg und im Büro oben links (D176/D183/D185):
    /// Wechselt zwischen Büro und gelbem Geländer, schaut ernst auf den Spieler herunter, reißt beim Brüllen/Knurren
    /// den Mund auf, fuchtelt anklagend mit den Armen, läuft mit steigender Wut immer stärker knallrot im Gesicht an,
    /// dampft aus den Ohren und gibt je nach Wut immer häufiger wütende Knurr-/Grummel-Geräusche von sich.
    /// </summary>
    public class UpperDirectorController : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform head;
        [SerializeField] Transform armL, armR, legL, legR;
        [SerializeField] Transform browL, browR;
        [SerializeField] Transform mouth;
        [SerializeField] GameObject angerVein;
        [SerializeField] ParticleSystem angerSteam;
        [SerializeField] Renderer[] skinRenderers = new Renderer[0];

        // Wegpunkte oben auf dem Laufsteg (Unity-Weltkoordinaten, y = 3.63, Front-Laufsteg bei z = 4.0)
        static readonly Vector3[] Spots =
        {
            new Vector3(-5.5f, 3.63f, 4.0f),    // Start: sichtbar vorn am Geländer
            new Vector3(5.2f, 3.63f, 4.0f),     // Front-Laufsteg rechts
            new Vector3(-13.1f, 3.63f, -4.8f),  // linkes Geländer
            new Vector3(-11.8f, 3.67f, -11.8f)  // im erweiterten Büro oben links vor dem Schreibtisch
        };

        static readonly Color SkinNormal = new Color(0.93f, 0.76f, 0.60f);
        static readonly Color SkinFlush = new Color(0.92f, 0.36f, 0.26f);
        static readonly Color SkinFurious = new Color(0.84f, 0.05f, 0.05f);

        Material skinMat;
        Transform player;
        int spotIdx;
        float stayTimer = 9f;
        float speakTimer;
        float gruntTimer = 8f;
        float gruntAnimTimer;
        float happyTimer;
        float walkPhase;
        bool rageCinematic;
        Transform officerCap;
        Vector3 capBasePos;

        /// <summary>Zufriedene Jubel-Reaktion, wenn Kaviar oben auf dem Schreibtisch abgegeben wird (D195).</summary>
        public void CelebrateCaviar()
        {
            happyTimer = 3.5f;
            AudioService.Instance?.Play("ding", 0.85f, 0.7f);
        }

        /// <summary>Wütende Reaktion, wenn der Spieler den Direktor oben auf dem Geländer anboxt (D227).</summary>
        public void OnPoked()
        {
            speakTimer = 4.8f;
            gruntAnimTimer = 1.2f;
            stayTimer = Mathf.Max(stayTimer, 5f);
        }

        /// <summary>Stellt den Direktor für die Wut-Cutscene vorn ans Geländer und dreht ihn voll auf (D194).</summary>
        public Vector3 StartRageCinematic()
        {
            rageCinematic = true;
            transform.position = Spots[0];
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            speakTimer = 10f;
            if (officerCap == null && head != null)
            {
                officerCap = head.Find("OfficerCap");
                if (officerCap != null) capBasePos = officerCap.localPosition;
            }
            return transform.position;
        }

        public void EndRageCinematic()
        {
            rageCinematic = false;
            if (officerCap != null) officerCap.localPosition = capBasePos;
        }

        public void Setup(Transform bodyTf, Transform headTf, Transform lArm, Transform rArm, Transform lLeg, Transform rLeg,
            Transform lBrow, Transform rBrow, Transform mouthTf, GameObject veinGo, ParticleSystem steamPs, Renderer[] skins)
        {
            body = bodyTf;
            head = headTf;
            armL = lArm;
            armR = rArm;
            legL = lLeg;
            legR = rLeg;
            browL = lBrow;
            browR = rBrow;
            mouth = mouthTf;
            angerVein = veinGo;
            angerSteam = steamPs;
            skinRenderers = skins;
        }

        void Awake()
        {
            if (skinRenderers != null && skinRenderers.Length > 0 && skinRenderers[0] != null)
            {
                skinMat = new Material(skinRenderers[0].sharedMaterial);
                foreach (var r in skinRenderers)
                    if (r != null) r.sharedMaterial = skinMat;
            }
            transform.position = Spots[0];
        }

        void OnEnable() => EventBus.DirectorSpeak += OnSpeak;
        void OnDisable() => EventBus.DirectorSpeak -= OnSpeak;

        void OnSpeak(string _)
        {
            speakTimer = 4.2f;
            if (spotIdx == 3) spotIdx = 2;
            var gm = GameManager.Instance;
            float anger01 = gm != null && gm.State != null ? Mathf.Clamp01(gm.State.anger / Mathf.Max(1f, gm.Config.anger.max)) : 0f;
            PlayGrunt(anger01);
        }

        void PlayGrunt(float anger01)
        {
            gruntAnimTimer = 0.65f;
            var audio = AudioService.Instance;
            if (audio == null) return;
            float pitch = Mathf.Lerp(0.96f, 1.12f, anger01) + Random.Range(-0.04f, 0.04f);
            float vol = Mathf.Lerp(0.55f, 1.0f, anger01);
            audio.Play("director_grunt", pitch, vol);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            float dt = rageCinematic ? Time.unscaledDeltaTime : gm.Clock.DeltaTime;
            if (dt <= 0f) return;

            if (rageCinematic)
            {
                float rt = Time.unscaledTime;
                transform.position = Spots[0];
                transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (legL != null) legL.localEulerAngles = Vector3.zero;
                if (legR != null) legR.localEulerAngles = Vector3.zero;
                if (body != null) body.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(rt * 22f) * 3.5f);
                // Wildes anklagendes Zeigen & Fuchteln
                if (armL != null) armL.localEulerAngles = new Vector3(-55f + Mathf.Sin(rt * 18f) * 26f, 0f, 18f);
                if (armR != null) armR.localEulerAngles = new Vector3(-102f + Mathf.Sin(rt * 20f) * 14f, 0f, -10f);
                if (mouth != null) mouth.localScale = new Vector3(1.25f, 2.2f + Mathf.Abs(Mathf.Sin(rt * 22f)) * 2.8f, 1f);
                if (skinMat != null)
                {
                    if (skinMat.HasProperty("_BaseColor")) skinMat.SetColor("_BaseColor", SkinFurious);
                    if (skinMat.HasProperty("_EmissionColor")) skinMat.SetColor("_EmissionColor", SkinFurious * (0.55f + 0.25f * Mathf.Sin(rt * 18f)));
                }
                if (browL != null) browL.localEulerAngles = new Vector3(0f, 0f, -38f);
                if (browR != null) browR.localEulerAngles = new Vector3(0f, 0f, 38f);
                if (angerVein != null)
                {
                    if (!angerVein.activeSelf) angerVein.SetActive(true);
                    angerVein.transform.localScale = Vector3.one * (1.35f + Mathf.Sin(rt * 28f) * 0.35f);
                }
                if (angerSteam != null)
                {
                    var em = angerSteam.emission;
                    em.rateOverTime = 38f;
                }
                if (head != null)
                    head.localEulerAngles = new Vector3(10f, Mathf.Sin(rt * 48f) * 7f, Mathf.Cos(rt * 36f) * 3f);
                if (officerCap != null)
                    officerCap.localPosition = capBasePos + new Vector3(0f, Mathf.Abs(Mathf.Sin(rt * 14f)) * 0.09f, 0f);
                return;
            }

            if (player == null)
            {
                var fps = FindAnyObjectByType<FirstPersonController>();
                if (fps != null) player = fps.transform;
            }

            float anger01 = Mathf.Clamp01(gm.State.anger / Mathf.Max(1f, gm.Config.anger.max));
            speakTimer = Mathf.Max(0f, speakTimer - dt);
            gruntAnimTimer = Mathf.Max(0f, gruntAnimTimer - dt);
            happyTimer = Mathf.Max(0f, happyTimer - dt);

            // Je wütender der Direktor wird, desto öfter knurrt/grummelt er (D185)
            gruntTimer -= dt;
            if (gruntTimer <= 0f)
            {
                if (anger01 >= 0.08f) PlayGrunt(anger01);
                float minGap = Mathf.Lerp(15f, 1.7f, Mathf.Pow(anger01, 0.75f));
                float maxGap = Mathf.Lerp(22f, 3.2f, Mathf.Pow(anger01, 0.75f));
                gruntTimer = Random.Range(minGap, maxGap);
            }

            var target = Spots[spotIdx];
            var cur = transform.position;
            var next = NextWaypoint(cur, target);
            var delta = next - cur;
            delta.y = 0f;
            float dist = delta.magnitude;
            bool walking = dist > 0.14f;

            if (walking)
            {
                float speed = Mathf.Lerp(1.6f, 2.9f, anger01);
                transform.position = cur + delta.normalized * Mathf.Min(dist, speed * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Mathf.Min(1f, dt * 6f));
                walkPhase += dt * (4.5f + anger01 * 2.5f);
            }
            else
            {
                stayTimer -= dt;
                if (stayTimer <= 0f && speakTimer <= 0f)
                {
                    spotIdx = (spotIdx + 1) % Spots.Length;
                    stayTimer = spotIdx == 3 ? 10f : 8f;
                }
                if (player != null)
                {
                    var toP = player.position - transform.position;
                    toP.y = 0f;
                    if (toP.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP.normalized), Mathf.Min(1f, dt * 4.5f));
                }
            }

            // Watschelnder Gang & anklagendes Gestikulieren
            float legSwing = walking ? Mathf.Sin(walkPhase) * 24f : 0f;
            if (legL != null) legL.localEulerAngles = new Vector3(legSwing, 0f, 0f);
            if (legR != null) legR.localEulerAngles = new Vector3(-legSwing, 0f, 0f);
            if (body != null)
                body.localEulerAngles = new Vector3(0f, 0f, walking ? Mathf.Sin(walkPhase) * 4.2f : 0f);

            bool happy = happyTimer > 0f;
            bool yelling = !happy && (speakTimer > 0f || gruntAnimTimer > 0f);
            float wave = yelling ? Mathf.Sin(Time.time * (11f + anger01 * 7f)) * (22f + anger01 * 24f) : (walking ? -legSwing * 0.45f : 0f);
            if (happy)
            {
                float cheer = Mathf.Sin(Time.time * 12f) * 18f;
                if (armL != null) armL.localEulerAngles = new Vector3(-135f + cheer, 0f, 18f);
                if (armR != null) armR.localEulerAngles = new Vector3(-135f - cheer, 0f, -18f);
                if (body != null) body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.10f, 0f);
            }
            else
            {
                if (body != null) body.localPosition = Vector3.zero;
                if (armL != null) armL.localEulerAngles = new Vector3(yelling ? -32f + wave * 0.6f : wave, 0f, 12f);
                if (armR != null) armR.localEulerAngles = new Vector3(yelling ? -72f - anger01 * 28f - wave : -wave, 0f, -12f);
            }

            // Mund reißt beim Brüllen/Knurren weit auf
            if (mouth != null)
            {
                float open = yelling ? 1.4f + Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 2.8f : 0.7f + anger01 * 0.6f;
                mouth.localScale = new Vector3(1f, open, 1f);
            }

            // Diegetische Wut: Gesicht läuft stufenlos tief knallrot an, Brauen steil, Ader pulsiert, Dampf aus den Ohren
            if (skinMat != null)
            {
                Color c = anger01 < 0.45f
                    ? Color.Lerp(SkinNormal, SkinFlush, anger01 / 0.45f)
                    : Color.Lerp(SkinFlush, SkinFurious, (anger01 - 0.45f) / 0.55f);
                if (skinMat.HasProperty("_BaseColor")) skinMat.SetColor("_BaseColor", c);
                if (skinMat.HasProperty("_EmissionColor")) skinMat.SetColor("_EmissionColor", c * (anger01 * 0.45f));
            }
            float browDeg = Mathf.Lerp(12f, 34f, anger01);
            if (browL != null) browL.localEulerAngles = new Vector3(0f, 0f, -browDeg);
            if (browR != null) browR.localEulerAngles = new Vector3(0f, 0f, browDeg);

            if (angerVein != null)
            {
                bool showVein = anger01 > 0.35f;
                if (angerVein.activeSelf != showVein) angerVein.SetActive(showVein);
                if (showVein)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 20f) * 0.28f;
                    angerVein.transform.localScale = Vector3.one * pulse;
                }
            }
            if (angerSteam != null)
            {
                var em = angerSteam.emission;
                em.rateOverTime = anger01 > 0.5f ? Mathf.Lerp(5f, 24f, (anger01 - 0.5f) / 0.5f) : 0f;
            }

            if (head != null)
            {
                float jitter = anger01 > 0.3f ? Mathf.Sin(Time.time * 40f) * (anger01 - 0.3f) * 5.5f : 0f;
                head.localEulerAngles = new Vector3(14f, jitter, 0f);
            }
        }

        static Vector3 NextWaypoint(Vector3 cur, Vector3 target)
        {
            var corner = new Vector3(-13.1f, 3.63f, 4.0f);
            var officeDoor = new Vector3(-13.1f, 3.66f, -9.2f);
            bool tgtFront = target.z > 2.8f;
            bool tgtOffice = target.z < -8.2f;

            // Ins Büro hinein: erst auf dem linken Laufsteg bis vor die Tür, dann hinein
            if (tgtOffice)
            {
                if (cur.x > -12.6f && cur.z > 2.8f) return corner;
                if (cur.z > -8.6f) return officeDoor;
                return target;
            }
            // Aus dem Büro heraus: erst zurück durch die offene Tür auf den linken Laufsteg
            if (cur.z < -8.2f && cur.x > -12.6f)
                return officeDoor;

            // Zwischen Front-Laufsteg (z = 4.0) und linkem Laufsteg (x = -13.1) ohne Hängenbleiben an der Ecke (D189)
            if (!tgtFront && cur.x > -12.6f) return corner;
            if (tgtFront && cur.z < 3.6f) return corner;
            return target;
        }
    }
}
