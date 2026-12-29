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
        float furyTimer;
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

        /// <summary>Tobt so lange mit knallrotem Kopf und Dampf und starrt den Spieler an (nach einem Schlag, D231).</summary>
        public void StartFury(float seconds)
        {
            furyTimer = seconds;
            speakTimer = Mathf.Max(speakTimer, seconds);
            stayTimer = Mathf.Max(stayTimer, seconds);
            gruntTimer = 0.9f;
            PlayGrunt(1f);
            FindAnyObjectByType<CameraShake>()?.Add(GameManager.Instance.Config.fx.shakeBelt * 0.6f);
        }

        // Umfallen nach einem Schlag (D228): Kopf ruckt, er kippt nach hinten, liegt benommen da und rappelt sich auf
        const float ReelSec = 0.14f, FallSec = 0.5f, LieSec = 2.4f, RiseSec = 1.0f, BodyLength = 2.7f, CapFlySec = 0.8f;
        const int StarCount = 5;
        float downT = -1f;
        bool landed;
        Vector3 fallDir, downFrom, downTo, capFrom, capTo;
        Quaternion capBaseRot;
        Transform[] stars;
        Material starMat;

        /// <summary>Liegt er gerade am Boden (Schlag bis wieder aufgestanden)?</summary>
        public bool IsDown => downT >= 0f;

        /// <summary>Faustschlag getroffen: Er fällt vom Spieler weg, immer längs des Laufstegs und nie über das Geländer.</summary>
        public void KnockDown(Vector3 attacker)
        {
            if (IsDown || rageCinematic) return;
            var away = transform.position - attacker;
            bool front = transform.position.z > 2.8f;
            fallDir = front ? new Vector3(away.x >= 0f ? 1f : -1f, 0f, 0f) : new Vector3(0f, 0f, away.z >= 0f ? 1f : -1f);
            downFrom = downTo = transform.position;
            if (front) downTo.x = Mathf.Clamp(downTo.x + fallDir.x * BodyLength, -13.6f, 11.5f) - fallDir.x * BodyLength;
            else downTo.z = Mathf.Clamp(downTo.z + fallDir.z * BodyLength, -15.2f, 4.6f) - fallDir.z * BodyLength;
            downT = 0f;
            landed = false;
            if (officerCap != null)
            {
                capFrom = officerCap.position;
                capTo = downTo + fallDir * (BodyLength + 0.55f) + Vector3.up * 0.06f;
                officerCap.SetParent(transform.parent, true);
            }
        }

        void RestoreCap()
        {
            if (officerCap == null || head == null) return;
            officerCap.SetParent(head, false);
            officerCap.localPosition = capBasePos;
            officerCap.localRotation = capBaseRot;
            officerCap.localScale = Vector3.one;
        }

        void StopDown()
        {
            if (downT < 0f) return;
            downT = -1f;
            RestoreCap();
            ShowStars(false);
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            stayTimer = Mathf.Max(stayTimer, 5f);
        }

        void TickDown(float dt)
        {
            downT += dt;
            float fallEnd = ReelSec + FallSec, lieEnd = fallEnd + LieSec, end = lieEnd + RiseSec;
            if (downT >= end) { StopDown(); return; }

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-fallDir), Mathf.Min(1f, dt * 16f));
            transform.position = Vector3.Lerp(downFrom, downTo, Mathf.Clamp01(downT / fallEnd));

            float pitch, limp, kick = 0f, headX = -20f, headZ = 0f;
            if (downT < ReelSec)
            {
                float u = downT / ReelSec;
                pitch = -10f * u; limp = u * 0.3f; headX = -38f * u;
            }
            else if (downT < fallEnd)
            {
                float u = (downT - ReelSec) / FallSec;
                pitch = Mathf.Lerp(-10f, -88f, u * u); limp = Mathf.Lerp(0.3f, 1f, u); kick = u * 40f; headX = -38f + 26f * u;
            }
            else if (downT < lieEnd)
            {
                if (!landed)
                {
                    landed = true;
                    AudioService.Instance?.Play("boom", 1.6f, 0.45f);
                    FindAnyObjectByType<CameraShake>()?.Add(GameManager.Instance.Config.fx.shakeBelt * 0.5f);
                }
                float t = downT - fallEnd;
                pitch = -88f + Mathf.Abs(Mathf.Sin(t * 11f)) * 9f * Mathf.Exp(-t * 5f);
                limp = 1f;
                kick = 40f * Mathf.Exp(-t * 4f) + (Mathf.Sin(t * 9f) > 0.8f ? 7f : 0f);
                headX = -8f; headZ = Mathf.Sin(t * 3.2f) * 16f;
            }
            else
            {
                float u = Mathf.SmoothStep(0f, 1f, (downT - lieEnd) / RiseSec);
                pitch = -88f * (1f - u); limp = 1f - u; kick = Mathf.Sin(u * Mathf.PI) * 45f;
                headZ = Mathf.Sin(u * 18f) * 8f * (1f - u);
                if (u > 0.55f && officerCap != null && officerCap.parent != head) { RestoreCap(); AudioService.Instance?.Play("click", 0.7f, 0.6f); }
            }

            // Drehpunkt sind die Füße; im Liegen hebt ihn der Bauchumfang vom Gitter ab
            body.localEulerAngles = new Vector3(pitch, 0f, 0f);
            body.localPosition = new Vector3(0f, 0.42f * Mathf.Clamp01(-pitch / 88f), 0f);
            if (armL != null) armL.localEulerAngles = new Vector3(-25f * limp, 0f, Mathf.Lerp(12f, -78f, limp));
            if (armR != null) armR.localEulerAngles = new Vector3(-25f * limp, 0f, Mathf.Lerp(-12f, 78f, limp));
            if (legL != null) legL.localEulerAngles = new Vector3(-kick, 0f, -8f * limp);
            if (legR != null) legR.localEulerAngles = new Vector3(-kick * 0.6f, 0f, 8f * limp);
            if (head != null) head.localEulerAngles = new Vector3(headX, 0f, headZ);
            if (mouth != null) mouth.localScale = new Vector3(1.1f, 3f, 1f);

            // Die Mütze fliegt im Bogen davon und bleibt liegen, bis er sie wieder aufsetzt
            if (officerCap != null && officerCap.parent != head)
            {
                float c = Mathf.Clamp01(downT / CapFlySec);
                officerCap.position = Vector3.Lerp(capFrom, capTo, c) + Vector3.up * (Mathf.Sin(c * Mathf.PI) * 0.9f);
                officerCap.rotation = Quaternion.LookRotation(-fallDir) * Quaternion.Euler(-540f * c, 0f, 0f) * Quaternion.Euler(c >= 1f ? 180f : 0f, 0f, 0f);
            }

            bool dizzy = downT >= fallEnd && downT < lieEnd + RiseSec * 0.7f;
            ShowStars(dizzy);
            if (dizzy && head != null)
                for (int i = 0; i < StarCount; i++)
                {
                    float a = downT * 4.5f + i * Mathf.PI * 2f / StarCount;
                    stars[i].position = head.position + new Vector3(Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a * 2f) * 0.05f, Mathf.Sin(a) * 0.5f);
                    stars[i].rotation = Quaternion.Euler(0f, downT * 200f, 45f);
                }
        }

        /// <summary>Kreisende goldene Sternchen über dem Kopf (kleine gekreuzte Würfel, einmalig erzeugt).</summary>
        void ShowStars(bool on)
        {
            if (stars == null)
            {
                if (!on || skinMat == null) return;
                starMat = new Material(skinMat);
                var gold = new Color(1f, 0.78f, 0.25f);
                starMat.SetColor("_BaseColor", gold);
                starMat.EnableKeyword("_EMISSION");
                starMat.SetColor("_EmissionColor", gold * 1.2f);
                stars = new Transform[StarCount];
                for (int i = 0; i < StarCount; i++)
                {
                    stars[i] = new GameObject("DizzyStar").transform;
                    stars[i].SetParent(transform, true);
                    foreach (float roll in new[] { 0f, 45f })
                    {
                        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(part.GetComponent<Collider>());
                        part.transform.SetParent(stars[i], false);
                        part.transform.localEulerAngles = new Vector3(0f, 0f, roll);
                        part.transform.localScale = new Vector3(0.09f, 0.09f, 0.03f);
                        part.GetComponent<Renderer>().sharedMaterial = starMat;
                    }
                }
            }
            foreach (var s in stars)
                if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on);
        }

        void OnDestroy()
        {
            if (skinMat != null) Destroy(skinMat);
            if (starMat != null) Destroy(starMat);
        }

        /// <summary>Der Direktor tobt bei der Festnahme, wo er gerade steht, und schreit den Spieler an (D194/D229).</summary>
        public void StartRageCinematic()
        {
            StopDown();
            rageCinematic = true;
            speakTimer = 10f;
            if (player == null)
            {
                var fps = FindAnyObjectByType<FirstPersonController>();
                if (fps != null) player = fps.transform;
            }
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
            if (head != null) officerCap = head.Find("OfficerCap");
            if (officerCap != null)
            {
                capBasePos = officerCap.localPosition;
                capBaseRot = officerCap.localRotation;
            }
            transform.position = Spots[0];
        }

        void OnEnable() => EventBus.DirectorSpeak += OnSpeak;
        void OnDisable() => EventBus.DirectorSpeak -= OnSpeak;

        void OnSpeak(string line)
        {
            float spoken = AudioService.Instance != null ? AudioService.Instance.SpeechLength(line) : 0f;
            speakTimer = spoken > 0f ? spoken : 4.2f;
            if (spotIdx == 3) spotIdx = 2;
            var gm = GameManager.Instance;
            float anger01 = gm != null && gm.State != null ? Mathf.Clamp01(gm.State.anger / Mathf.Max(1f, gm.Config.anger.max)) : 0f;
            if (spoken <= 0f) PlayGrunt(anger01);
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
                if (player != null)
                {
                    var toPlayer = player.position - transform.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toPlayer);
                }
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

            if (IsDown)
            {
                TickDown(dt);
                return;
            }

            if (player == null)
            {
                var fps = FindAnyObjectByType<FirstPersonController>();
                if (fps != null) player = fps.transform;
            }

            float anger01 = Mathf.Clamp01(gm.State.anger / Mathf.Max(1f, gm.Config.anger.max));
            furyTimer = Mathf.Max(0f, furyTimer - dt);
            if (furyTimer > 0f) anger01 = 1f;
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
            bool walking = dist > 0.14f && furyTimer <= 0f;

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
