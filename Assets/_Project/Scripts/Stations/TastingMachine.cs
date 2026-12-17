using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Verkostungsautomat (D201/D213): Zweistufiger Ablauf wie ein echter Automat:
    /// 1) Serum-Tank aus dem Inventar einfüllen (Linksklick) -> Maschine gibt unten einen Shake in Serumfarbe aus.
    /// 2) Fertigen Shake aus der Ablage nehmen &amp; trinken (Linksklick halten) -> löst die 4×4-Ego-Effekte aus.
    /// </summary>
    public class TastingMachine : Interactable
    {
        enum Stage { Idle, Dispensing, Ready }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        const float DispenseDuration = 0.75f;

        Stage stage = Stage.Idle;
        Serum dispensedSerum;
        float dispenseTimer;
        Transform cupTf;
        Transform liquidTf;
        Renderer liquidRenderer;
        Vector3 cupRestPos;
        Vector3 liquidRestScale = Vector3.one;
        Material liquidMat;
        Color shakeColor = Color.green;

        public override InteractAction Action => InteractAction.Carry;

        void Start()
        {
            FindCupVisuals();
            ResetMachine();
        }

        void FindCupVisuals()
        {
            if (cupTf != null) return;
            foreach (var tf in GetComponentsInChildren<Transform>(true))
            {
                if (tf.name == "TasteCup")
                {
                    cupTf = tf;
                    cupRestPos = tf.localPosition;
                    liquidTf = tf.Find("Liquid");
                    if (liquidTf != null)
                    {
                        liquidRestScale = liquidTf.localScale;
                        liquidRenderer = liquidTf.GetComponent<Renderer>();
                    }
                    break;
                }
            }
        }

        public void ResetMachine()
        {
            FindCupVisuals();
            stage = Stage.Idle;
            dispensedSerum = null;
            dispenseTimer = 0f;
            if (cupTf != null)
            {
                cupTf.localPosition = cupRestPos;
                cupTf.gameObject.SetActive(false);
            }
        }

        public static void ResetAll()
        {
            foreach (var tm in FindObjectsByType<TastingMachine>(FindObjectsSortMode.None))
                tm.ResetMachine();
        }

        void Update()
        {
            if (stage == Stage.Idle || cupTf == null) return;

            if (stage == Stage.Dispensing)
            {
                dispenseTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(dispenseTimer / DispenseDuration);
                float ease = 1f - (1f - u) * (1f - u);
                cupTf.localPosition = cupRestPos + new Vector3(0f, Mathf.Lerp(0.15f, 0f, ease), Mathf.Lerp(0.10f, 0f, ease));
                if (liquidTf != null)
                {
                    float fill = Mathf.Clamp(u * 1.15f, 0.05f, 1f);
                    liquidTf.localScale = new Vector3(liquidRestScale.x, liquidRestScale.y * fill, liquidRestScale.z);
                }
                if (dispenseTimer <= 0f)
                {
                    stage = Stage.Ready;
                    cupTf.localPosition = cupRestPos;
                    if (liquidTf != null) liquidTf.localScale = liquidRestScale;
                    AudioService.Instance?.Play("ding", 1.15f, 0.85f);
                }
            }
            else if (stage == Stage.Ready && liquidMat != null)
            {
                float pulse = 0.85f + 0.35f * Mathf.Sin(Time.time * 4.5f);
                if (liquidMat.HasProperty(EmissionId))
                    liquidMat.SetColor(EmissionId, shakeColor * pulse);
            }
        }

        static string Formula(Serum s) => s.IsUltimate ? s.ultimateId : $"{s.dose.A}-{s.dose.B}-{s.dose.C}";

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            if (stage == Stage.Dispensing)
            {
                text = "Shake wird zubereitet ...";
                canUse = false;
                holdTime = DisabledHold;
                return;
            }
            if (stage == Stage.Ready && dispensedSerum != null)
            {
                text = $"Shake nehmen & trinken ({Formula(dispensedSerum)})";
                canUse = true;
                holdTime = Cfg.interaction.hold.tasting;
                return;
            }

            var serum = PultTankLogic.SelectedSerum(State) ?? (State.serums.Count > 0 ? State.serums[0] : null);
            if (serum == null)
            {
                text = "Verkostung – Serum-Tank im Inventar wählen (1–6)";
                canUse = false;
                holdTime = DisabledHold;
                return;
            }
            text = $"Serum einfüllen ({Formula(serum)})";
            canUse = true;
            holdTime = Cfg.interaction.hold.lever;
        }

        public override void Execute()
        {
            if (stage == Stage.Dispensing) return;

            if (stage == Stage.Ready && dispensedSerum != null)
            {
                var drunk = dispensedSerum;
                ResetMachine();

                var fx = SerumTastingLogic.Evaluate(drunk);
                PlayerSerumEffects.Instance?.Apply(fx);

                var kind = fx.ultimate || fx.soberCure ? ToastKind.Good
                    : fx.neutralized ? ToastKind.Info
                    : fx.effB >= 2 ? ToastKind.Bad
                    : ToastKind.Info;
                EventBus.RaiseToast(fx.toast, kind);
                EventBus.RaiseStation("tasting");
                return;
            }

            // Schritt 1: Serum aus dem Inventar in den Automaten einfüllen -> Shake wird ausgegeben
            if (PultTankLogic.SelectedSerum(State) == null && State.serums.Count > 0)
                State.selectedSerum = 0;
            var serum = PultTankLogic.SelectedSerum(State);
            if (serum == null) return;

            if (!State.creativeMode && State.selectedSerum >= 0 && State.selectedSerum < State.serums.Count)
                State.serums.RemoveAt(State.selectedSerum);
            EventBus.RaiseSerumRackChanged();

            FindCupVisuals();
            dispensedSerum = serum;
            shakeColor = SerumTexts.Color(serum, Cfg);
            ApplyShakeColor(shakeColor);

            stage = Stage.Dispensing;
            dispenseTimer = DispenseDuration;
            if (cupTf != null)
            {
                cupTf.localPosition = cupRestPos + new Vector3(0f, 0.15f, 0.10f);
                cupTf.gameObject.SetActive(true);
            }
            AudioService.Instance?.Play("latch", 0.95f, 0.85f);
        }

        void ApplyShakeColor(Color col)
        {
            if (liquidRenderer == null) return;
            if (liquidMat == null)
            {
                liquidMat = new Material(liquidRenderer.sharedMaterial);
                liquidRenderer.sharedMaterial = liquidMat;
            }
            if (liquidMat.HasProperty(BaseColorId)) liquidMat.SetColor(BaseColorId, col);
            if (liquidMat.HasProperty(EmissionId)) liquidMat.SetColor(EmissionId, col * 0.9f);
        }
    }
}
