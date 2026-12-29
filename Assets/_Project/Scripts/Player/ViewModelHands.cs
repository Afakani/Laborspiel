using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Ego-Hände (Prototyp animVM, Spritze optional): wippen beim Laufen, atmen im Stand, beugen sich beim Halten
    /// einer Aktion vor und stoßen beim Spritzen nach vorn (Thrust, ab Phase 5 für das Gegenmittel).
    /// </summary>
    public class ViewModelHands : MonoBehaviour
    {
        [SerializeField] FirstPersonController controller;
        [SerializeField] InteractionSystem interaction;
        [SerializeField] Transform rightHand;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform plunger;
        [SerializeField] GameObject carriedTank;
        [SerializeField] Renderer carriedLiquid;
        [SerializeField] GameObject[] cuffParts = new GameObject[0];

        Vector3 rightBase, leftBase, plungerBase;
        Vector3 rightEulerBase;
        Quaternion leftRotBase;
        float hold, thrust;
        Serum lastCarried;
        Material carriedMat;

        const float PunchWindup = 0.12f, PunchHit = 0.2f, PunchHold = 0.27f, PunchEnd = 0.6f;
        float punch = -1f;
        bool punchLeft;
        System.Action punchHit;

        /// <summary>Faustschlag nach vorn; onHit kommt im Moment des Treffers. Mit Tank in der Hand schlägt die linke Faust.</summary>
        public void Punch(System.Action onHit)
        {
            punch = 0f;
            punchHit = onHit;
            punchLeft = carriedTank != null && carriedTank.activeSelf;
        }

        /// <summary>Ausholen, zuschlagen, kurz stehen lassen, zurückziehen.</summary>
        void TickPunch(float dt)
        {
            if (punch < 0f) return;
            punch += dt;
            if (punch >= PunchHit && punchHit != null)
            {
                var hit = punchHit;
                punchHit = null;
                hit();
            }
            float side = punchLeft ? -1f : 1f;
            var hand = punchLeft ? leftHand : rightHand;
            var home = punchLeft ? leftBase : rightBase;
            var back = home + new Vector3(0.07f * side, 0.05f, -0.2f);
            var front = new Vector3(0.02f * side, 0.1f, 0.8f);
            // Unterarm kommt schräg von unten außen, damit man die Faust und nicht den Ärmel sieht
            var aim = Quaternion.LookRotation(front - new Vector3(0.42f * side, -0.5f, 0.3f));
            var rest = hand.localRotation;
            if (punch < PunchWindup)
                hand.localPosition = Vector3.Lerp(home, back, Mathf.SmoothStep(0f, 1f, punch / PunchWindup));
            else if (punch < PunchHold)
            {
                float u = Mathf.Clamp01((punch - PunchWindup) / (PunchHit - PunchWindup));
                hand.localPosition = Vector3.Lerp(back, front, u * u);
                hand.localRotation = Quaternion.Slerp(rest, aim, u);
            }
            else
            {
                float u = Mathf.SmoothStep(0f, 1f, (punch - PunchHold) / (PunchEnd - PunchHold));
                hand.localPosition = Vector3.Lerp(front, home, u);
                hand.localRotation = Quaternion.Slerp(aim, punchLeft ? leftRotBase : Quaternion.Euler(rightEulerBase), u);
            }
            if (punch >= PunchEnd) punch = -1f;
        }

        bool cuffed;

        public void SetupCuffs(GameObject[] parts) => cuffParts = parts;

        /// <summary>Handschellen an oder ab (D229): beide Fäuste eng zusammen vor dem Bauch, kein Tank in der Hand.</summary>
        public void SetCuffed(bool on)
        {
            cuffed = on;
            punch = -1f;
            punchHit = null;
            foreach (var p in cuffParts) p.SetActive(on);
            if (on && carriedTank != null) carriedTank.SetActive(false);
        }

        void TickCuffed()
        {
            float dt = Time.unscaledDeltaTime, k = 1f - Mathf.Exp(-9f * dt);
            float bob = controller.IsMoving ? Mathf.Sin(controller.BobPhase) * 0.012f : Mathf.Sin(Time.unscaledTime * 1.4f) * 0.003f;
            rightHand.localPosition = Vector3.Lerp(rightHand.localPosition, new Vector3(0.095f, -0.2f + bob, 0.52f), k);
            leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, new Vector3(-0.095f, -0.2f + bob, 0.52f), k);
            // Unterarme laufen nach außen unten zum Körper
            rightHand.localRotation = Quaternion.Slerp(rightHand.localRotation, Quaternion.Euler(-24f, -16f, 0f), k);
            leftHand.localRotation = Quaternion.Slerp(leftHand.localRotation, Quaternion.Euler(-24f, 16f, 0f), k);
        }

        /// <summary>Spritzbewegung auslösen (Dauer in Sekunden).</summary>
        public void Thrust(float seconds) => thrust = Mathf.Max(thrust, seconds);

        void Start()
        {
            rightBase = rightHand.localPosition;
            leftBase = leftHand.localPosition;
            if (plunger != null) plungerBase = plunger.localPosition;
            rightEulerBase = rightHand.localEulerAngles;
            leftRotBase = leftHand.localRotation;
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (cuffed)
            {
                TickCuffed();
                return;
            }
            var h = gm.Config.player.hands;
            float dt = gm.Clock.DeltaTime;
            float t = gm.Clock.Time;
            float k = Mathf.Min(1f, dt * h.smoothing);

            thrust = Mathf.Max(0f, thrust - dt);
            float th = thrust > 0f ? 1f : 0f;
            hold = interaction.IsHoldingActive ? interaction.Progress : 0f;

            bool moving = controller.IsMoving;
            float phase = controller.BobPhase;
            float bob = moving ? Mathf.Sin(phase) * h.bob : 0f;
            float sway = moving ? Mathf.Cos(phase * 0.5f) * h.sway : 0f;

            // z ist in Unity nach vorn positiv, im Prototyp negativ
            var rTarget = rightBase + new Vector3(-hold * h.holdX + sway, hold * h.holdY + bob + Mathf.Sin(t * 1.4f) * h.idleAmp, th * h.thrustZ + hold * h.holdZ);
            rightHand.localPosition = Vector3.Lerp(rightHand.localPosition, rTarget, k);
            var rEuler = rightEulerBase + new Vector3(-(hold * h.holdTiltDeg - th * h.thrustTiltDeg), 0f, 0f);
            rightHand.localRotation = Quaternion.Slerp(rightHand.localRotation, Quaternion.Euler(rEuler), k);

            var lTarget = leftBase + new Vector3(-sway, -bob + Mathf.Sin(t * 1.2f + 1f) * h.idleAmp, 0f);
            leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, lTarget, k);

            TickPunch(dt);

            if (plunger != null) plunger.localPosition = Vector3.Lerp(plunger.localPosition, plungerBase + new Vector3(0f, 0f, th * h.thrustZ * 0.27f), k);

            // Getragener Serum-Tank sichtbar in der rechten Faust, sobald ein belegter Inventar-Slot gewählt ist (D177)
            if (carriedTank != null && gm.State != null)
            {
                var sel = PultTankLogic.SelectedSerum(gm.State);
                bool has = sel != null;
                if (carriedTank.activeSelf != has) carriedTank.SetActive(has);
                if (has && !ReferenceEquals(sel, lastCarried) && carriedLiquid != null)
                {
                    lastCarried = sel;
                    if (carriedMat == null) carriedMat = new Material(carriedLiquid.sharedMaterial);
                    var col = SerumTexts.Color(sel, gm.Config);
                    if (carriedMat.HasProperty("_BaseColor")) carriedMat.SetColor("_BaseColor", col);
                    if (carriedMat.HasProperty("_EmissionColor")) carriedMat.SetColor("_EmissionColor", col * 1.1f);
                    carriedLiquid.sharedMaterial = carriedMat;
                }
            }
        }
    }
}
