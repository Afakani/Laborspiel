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

        [Header("Augenlider (Grad: 0 = halb zu, negativ = offen)")]
        [SerializeField] Transform[] lids = new Transform[0];
        [SerializeField] float lidCalm = 4f, lidAngry = -32f, lidClosed = 75f;
        [SerializeField] float blinkMin = 2f, blinkMax = 5.5f, blinkSec = 0.14f;
        float blinkIn = 3f;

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

        // ---------- Schnittstelle für DirectorActs (D242) ----------

        [Header("Requisiten der Haltungen")]
        [SerializeField] GameObject phone;
        [SerializeField] Transform napBubble;

        /// <summary>Weg vom vorderen Laufsteg die Treppe hinunter.</summary>
        static readonly Vector3[] Stairs = { new Vector3(12.9f, 3.63f, 4.0f), new Vector3(12.9f, 3.63f, 3.1f), new Vector3(12.9f, 0f, -2.4f) };
        const float FrontXMin = -12f, FrontXMax = 11f, FollowDist = 5f, PupilMove = 0.02f;

        DirectorPose pose;
        float poseLeft, poseTime, watchX;
        int saluteStamps;
        float? callX;
        System.Collections.Generic.List<Vector3> guide;
        float guideSpeed;
        Vector3? lookAt;
        Transform[] pupils = new Transform[0];
        Vector3[] pupilRest;

        public DirectorPose Pose => pose;
        public bool Furious => furyTimer > 0f;
        public bool Speaking => speakTimer > 0f;
        /// <summary>Größe des Kopfs (Serum im Kaviar).</summary>
        public float HeadScale { get; set; } = 1f;
        /// <summary>Hautfarbe durch Serum, Deckkraft = Stärke (D266).</summary>
        public Color SkinTint { get; set; } = Color.clear;
        public Vector3[] StairsDown => Stairs;
        /// <summary>Auf der Treppe kann man ihn nicht umhauen, er läge in der Luft.</summary>
        public bool OnStairs => transform.position.y > 0.05f && transform.position.y < 3.5f;
        public bool GuideDone => guide != null && guide.Count == 0;

        public void SetupProps(GameObject phoneGo, Transform bubble)
        {
            phone = phoneGo;
            napBubble = bubble;
        }

        public void SetPose(DirectorPose p, float seconds)
        {
            // Nach dem Wettsalutieren sitzt die Mütze wieder richtig
            if (pose == DirectorPose.Salute && officerCap != null && officerCap.parent == head) RestoreCap();
            pose = p;
            saluteStamps = 0;
            poseLeft = seconds;
            poseTime = 0f;
            if (phone != null) phone.SetActive(p == DirectorPose.Phone);
            if (napBubble != null) napBubble.gameObject.SetActive(p == DirectorPose.Nap);
            if (body != null)
            {
                body.localScale = Vector3.one;
                body.localPosition = Vector3.zero;
            }
        }

        /// <summary>Steht er vorn am Geländer? Sonst macht er sich auf den Weg dorthin.</summary>
        public bool CallToFront()
        {
            if (spotIdx > 1) spotIdx = 0;
            return transform.position.z > 3.8f && transform.position.y > 3.5f;
        }

        /// <summary>Stellt ihn vorn am Geländer an eine bestimmte Stelle (x), null = wieder frei (D246).</summary>
        public void CallTo(float? x)
        {
            callX = x;
            if (x.HasValue) CallToFront();
        }

        /// <summary>Steht er dort, wo er hinbestellt wurde?</summary>
        public bool AtCall => callX.HasValue && Mathf.Abs(transform.position.x - callX.Value) < 0.3f && transform.position.z > 3.8f && transform.position.y > 3.5f;

        /// <summary>Geführter Weg (Kontrollgang) statt der normalen Runde auf dem Laufsteg.</summary>
        public void Guide(System.Collections.Generic.List<Vector3> points, float speed)
        {
            guide = points;
            guideSpeed = speed;
        }

        public void EndGuide()
        {
            guide = null;
            lookAt = null;
            spotIdx = 1;
            watchX = FrontXMax;
            stayTimer = 6f;
        }

        /// <summary>Beim Kontrollgang diesen Punkt ansehen statt des Spielers (null = Spieler).</summary>
        public void LookAt(Vector3? point) => lookAt = point;

        /// <summary>Schichtbeginn: wieder vorn am Geländer, nichts im Gang.</summary>
        public void ResetPlace()
        {
            StopDown();
            SetPose(DirectorPose.None, 0f);
            guide = null;
            lookAt = null;
            callX = null;
            spotIdx = 0;
            stayTimer = 9f;
            watchX = Spots[0].x;
            HeadScale = 1f;
            SkinTint = Color.clear;
            transform.position = Spots[0];
        }

        /// <summary>Geht den geführten Weg auch über die Treppe. Liefert, ob er gerade läuft.</summary>
        bool TickGuide(float dt)
        {
            if (guide.Count == 0) return false;
            var d = guide[0] - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, guide[0], guideSpeed * dt);
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), Mathf.Min(1f, dt * 7f));
            if ((guide[0] - transform.position).sqrMagnitude < 0.0004f) guide.RemoveAt(0);
            walkPhase += dt * guideSpeed * 3.2f;
            return true;
        }

        /// <summary>Arm so drehen, dass die Hand zu einem Punkt (Koordinaten des Rumpfs) zeigt.</summary>
        static void AimArm(Transform arm, Vector3 target)
        {
            if (arm != null) arm.localRotation = Quaternion.FromToRotation(HandDir, target - arm.localPosition);
        }

        static readonly Vector3 HandDir = new Vector3(0f, -0.74f, 0.05f);

        /// <summary>Haltung über die normale Bewegung legen.</summary>
        void ApplyPose(float dt)
        {
            if (pose == DirectorPose.None) return;
            poseLeft -= dt;
            poseTime += dt;
            if (poseLeft <= 0f)
            {
                SetPose(DirectorPose.None, 0f);
                return;
            }
            float t = poseTime;
            void Arms(Vector3 l, Vector3 r)
            {
                if (armL != null) armL.localEulerAngles = l;
                if (armR != null) armR.localEulerAngles = r;
            }
            void Mouth(float open) { if (mouth != null) mouth.localScale = new Vector3(1f, open, 1f); }
            void Head(float x, float y, float z) { if (head != null) head.localEulerAngles = new Vector3(x, y, z); }
            switch (pose)
            {
                case DirectorPose.Laugh:
                    float ha = Mathf.Abs(Mathf.Sin(t * 11f));
                    body.localPosition = new Vector3(0f, ha * 0.06f, 0f);
                    body.localEulerAngles = new Vector3(-6f - ha * 5f, 0f, 0f);
                    // Hände vorn auf dem wackelnden Bauch
                    AimArm(armL, new Vector3(-0.2f, 1f + ha * 0.08f, 0.75f));
                    AimArm(armR, new Vector3(0.2f, 1f + ha * 0.08f, 0.75f));
                    Head(-14f - ha * 8f, 0f, Mathf.Sin(t * 3f) * 5f);
                    Mouth(2.4f + ha * 2f);
                    SetLids(lidClosed * 0.7f);
                    break;
                case DirectorPose.Duck:
                    float down = Mathf.Clamp01(Mathf.Min(t * 7f, poseLeft * 3f));
                    body.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.12f, 0.58f, 1.12f), down);
                    body.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 45f) * 1.5f);
                    Arms(new Vector3(-165f * down, 0f, 22f), new Vector3(-165f * down, 0f, -22f));
                    Head(20f, 0f, 0f);
                    SetLids(lidAngry);
                    break;
                case DirectorPose.HoldNose:
                    Arms(new Vector3(Mathf.Sin(t * 12f) * 35f - 60f, 0f, 25f), Vector3.zero);
                    AimArm(armR, head.localPosition + new Vector3(0.03f, -0.09f, 0.4f));
                    body.localEulerAngles = new Vector3(-10f, 0f, 0f);
                    Head(-4f, Mathf.Sin(t * 9f) * 14f, 0f);
                    Mouth(0.5f);
                    SetLids(lidClosed * 0.6f);
                    break;
                case DirectorPose.WindUp:
                    // Letztes Viertel: Der Arm schnellt nach vorn
                    float swing = poseLeft < 0.3f ? Mathf.Lerp(-40f, -205f, poseLeft / 0.3f) : Mathf.Lerp(-90f, -205f, Mathf.Clamp01(t * 2.5f)) + Mathf.Sin(t * 30f) * 5f;
                    Arms(new Vector3(-75f, 0f, 10f), new Vector3(swing, 0f, -8f));
                    body.localEulerAngles = new Vector3(poseLeft < 0.3f ? 12f : -10f, 0f, 0f);
                    SetLids(lidAngry);
                    break;
                case DirectorPose.Nap:
                    float breath = Mathf.Sin(t * 1.7f);
                    body.localEulerAngles = new Vector3(5f + breath * 1.5f, 0f, Mathf.Sin(t * 0.6f) * 4f);
                    Arms(new Vector3(4f, 0f, 6f), new Vector3(4f, 0f, -6f));
                    Head(30f + breath * 4f, 0f, 9f);
                    Mouth(1.2f + Mathf.Max(0f, breath) * 1.4f);
                    SetLids(lidClosed);
                    if (napBubble != null) napBubble.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.15f, breath * 0.5f + 0.5f);
                    if (gruntTimer > 4f) gruntTimer = 0.5f;
                    break;
                case DirectorPose.Phone:
                    body.localEulerAngles = new Vector3(-3f, 0f, Mathf.Sin(t * 38f) * 0.8f);
                    // Er salutiert mit links, obwohl es niemand sehen kann
                    AimArm(armL, head.localPosition + new Vector3(-0.3f, 0.16f, 0.24f));
                    if (armR != null) armR.localEulerAngles = new Vector3(4f, 0f, 3f);
                    // Hörer zwischen Schulter und Ohr geklemmt, dazu eifriges Nicken
                    Head(-2f + Mathf.Abs(Mathf.Sin(t * 5f)) * 9f, 0f, -11f);
                    if (legL != null) legL.localEulerAngles = Vector3.zero;
                    if (legR != null) legR.localEulerAngles = Vector3.zero;
                    SetLids(lidAngry);
                    break;
                case DirectorPose.Salute:
                    // Weit ausholen, Hand an die Mütze, aufstampfen; sein Gegenüber macht es im Gegentakt (D246)
                    float beats = SaluteShow.Beats(t, false), up = SaluteShow.Hand(beats), knee = SaluteShow.Knee(beats), hit = SaluteShow.Impact(beats);
                    var low = armR.localPosition + new Vector3(0.12f, -0.7f, 0.1f);
                    var wide = armR.localPosition + new Vector3(1.5f, 0.1f, 0.5f);
                    var brow = head.localPosition + new Vector3(0.3f, 0.16f, 0.24f);
                    AimArm(armR, Vector3.Lerp(Vector3.Lerp(low, wide, up), Vector3.Lerp(wide, brow, up), up));
                    if (armL != null) armL.localEulerAngles = new Vector3(4f + knee * 35f, 0f, 3f);
                    body.localPosition = new Vector3(0f, knee * 0.13f, 0f);
                    body.localScale = new Vector3(1f + hit * 0.1f, 1f - hit * 0.13f, 1f + hit * 0.1f);
                    body.localEulerAngles = new Vector3(-9f * up + knee * 6f, 0f, Mathf.Sin(t * 30f) * Mathf.Min(1.5f, t * 0.2f));
                    if (legL != null) legL.localEulerAngles = new Vector3(-80f * knee, 0f, 0f);
                    if (legR != null) legR.localEulerAngles = Vector3.zero;
                    Head((speakTimer > 0f ? 4f : 10f) - 14f * up, 0f, 0f);
                    if (officerCap != null && officerCap.parent == head)
                    {
                        officerCap.localPosition = capBasePos + Vector3.up * SaluteShow.CapHop(beats);
                        officerCap.localRotation = Quaternion.Euler(0f, SaluteShow.CapSpin(beats), 0f) * capBaseRot;
                    }
                    if (SaluteShow.Stamps(beats) > saluteStamps)
                    {
                        saluteStamps = SaluteShow.Stamps(beats);
                        AudioService.Instance?.PlayAt("stasi_boot", transform.position, 0.8f, 1f);
                        FindAnyObjectByType<CameraShake>()?.Add(GameManager.Instance.Config.fx.shakeBelt * 0.35f);
                    }
                    SetLids(lidAngry);
                    break;
            }
        }

        /// <summary>Pupillen folgen dem Spieler (oder dem Punkt, den er gerade prüft).</summary>
        void TrackEyes()
        {
            if (head == null || pupils.Length == 0) return;
            var target = lookAt ?? (player != null ? player.position + Vector3.up * 1.6f : head.position + head.forward);
            var d = head.InverseTransformPoint(target).normalized;
            for (int i = 0; i < pupils.Length; i++)
                pupils[i].localPosition = pupilRest[i] + new Vector3(Mathf.Clamp(d.x * 0.045f, -PupilMove, PupilMove), Mathf.Clamp(d.y * 0.045f, -PupilMove, PupilMove), 0f);
        }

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
            bool front = transform.position.z > 2.8f || transform.position.y < 1f;
            SetPose(DirectorPose.None, 0f);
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

            SetLids(landed && downT < lieEnd ? lidClosed * 0.6f : lidAngry);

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
            SetPose(DirectorPose.None, 0f);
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
            Transform lBrow, Transform rBrow, Transform mouthTf, GameObject veinGo, ParticleSystem steamPs, Renderer[] skins, Transform[] eyelids)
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
            lids = eyelids;
        }

        /// <summary>Lider: ruhig halb geschlossen, mit der Wut aufgerissen, dazwischen Blinzeln.</summary>
        void SetLids(float anger01, float dt)
        {
            blinkIn -= dt;
            if (blinkIn < -blinkSec) blinkIn = Random.Range(blinkMin, blinkMax);
            SetLids(blinkIn < 0f ? lidClosed : Mathf.Lerp(lidCalm, lidAngry, anger01));
        }

        void SetLids(float deg)
        {
            foreach (var l in lids)
                if (l != null) l.localEulerAngles = new Vector3(deg, 0f, 0f);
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
            if (head != null)
            {
                var found = new System.Collections.Generic.List<Transform>();
                foreach (var t in head.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Pupil") found.Add(t);
                pupils = found.ToArray();
                pupilRest = System.Array.ConvertAll(pupils, p => p.localPosition);
            }
            watchX = Spots[0].x;
            transform.position = Spots[0];
        }

        void OnEnable() => EventBus.DirectorSpeak += OnSpeak;
        void OnDisable() => EventBus.DirectorSpeak -= OnSpeak;

        void OnSpeak(string line)
        {
            float spoken = AudioService.Instance != null ? AudioService.Instance.SpeechLength(line) : 0f;
            speakTimer = spoken > 0f ? spoken : 4.2f;
            if (pose == DirectorPose.Nap) SetPose(DirectorPose.None, 0f);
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
                SetLids(1f, dt);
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
                if (pose == DirectorPose.Nap)
                {
                    // Schnarchen: sehr tief und langsam
                    AudioService.Instance?.PlayAt("director_grunt", transform.position, 0.45f, 0.8f);
                }
                else if (anger01 >= 0.08f) PlayGrunt(anger01);
                float minGap = Mathf.Lerp(15f, 1.7f, Mathf.Pow(anger01, 0.75f));
                float maxGap = Mathf.Lerp(22f, 3.2f, Mathf.Pow(anger01, 0.75f));
                gruntTimer = pose == DirectorPose.Nap ? 3.7f : Random.Range(minGap, maxGap);
            }

            var target = Spots[spotIdx];
            // Vorn am Geländer stellt er sich dorthin, wo er die Station des Spielers sieht
            if (spotIdx < 2)
            {
                if (player != null && Mathf.Abs(Mathf.Clamp(player.position.x, FrontXMin, FrontXMax) - watchX) > FollowDist)
                    watchX = Mathf.Clamp(player.position.x, FrontXMin, FrontXMax);
                target.x = callX ?? watchX;
                if (callX.HasValue) stayTimer = Mathf.Max(stayTimer, 1f);
            }
            var cur = transform.position;
            var next = NextWaypoint(cur, target);
            var delta = next - cur;
            delta.y = 0f;
            float dist = delta.magnitude;
            bool walking = dist > 0.14f && furyTimer <= 0f && pose == DirectorPose.None;

            if (guide != null)
            {
                walking = furyTimer <= 0f && pose == DirectorPose.None && TickGuide(dt);
                if (!walking && (lookAt.HasValue || player != null))
                {
                    var toP = (lookAt ?? player.position) - transform.position;
                    toP.y = 0f;
                    if (toP.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP.normalized), Mathf.Min(1f, dt * 4.5f));
                }
            }
            else if (walking)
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
                if (lookAt.HasValue || player != null)
                {
                    var toP = (lookAt ?? player.position) - transform.position;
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
                // Mit Aufnahme nach ihrer Lautstärke (D260), sonst auf und zu
                float loud = AudioService.Instance != null ? AudioService.Instance.SpeechMouth() : -1f;
                float open = loud >= 0f ? 0.7f + loud * 3.5f : yelling ? 1.4f + Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 2.8f : 0.7f + anger01 * 0.6f;
                mouth.localScale = new Vector3(1f, open, 1f);
            }

            // Diegetische Wut: Gesicht läuft stufenlos tief knallrot an, Brauen steil, Ader pulsiert, Dampf aus den Ohren
            if (skinMat != null)
            {
                Color c = anger01 < 0.45f
                    ? Color.Lerp(SkinNormal, SkinFlush, anger01 / 0.45f)
                    : Color.Lerp(SkinFlush, SkinFurious, (anger01 - 0.45f) / 0.55f);
                if (SkinTint.a > 0f) c = Color.Lerp(c, new Color(SkinTint.r, SkinTint.g, SkinTint.b), SkinTint.a);
                if (skinMat.HasProperty("_BaseColor")) skinMat.SetColor("_BaseColor", c);
                if (skinMat.HasProperty("_EmissionColor")) skinMat.SetColor("_EmissionColor", c * (anger01 * 0.45f));
            }
            SetLids(anger01, dt);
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
                // Unten in der Halle ist er auf Augenhöhe, oben schaut er herab
                head.localEulerAngles = new Vector3(transform.position.y < 1f ? 2f : 14f, jitter, 0f);
                head.localScale = Vector3.one * Mathf.MoveTowards(head.localScale.x, HeadScale, dt * 0.6f);
            }
            ApplyPose(dt);
            TrackEyes();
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
