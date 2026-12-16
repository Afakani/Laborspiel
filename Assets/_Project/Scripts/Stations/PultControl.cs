using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Direkte physische Bedienelemente am kompakten Pult (D171/D186, alle mit Linksklick):
    /// Spray-PC (Serum sprühen), großer roter VERNICHTUNG-Knopf (mit Druck-Animation) und WEITER-Hebel.
    /// Zielwahl über den seitlichen Abstand in der Pult-Zone.
    /// </summary>
    public class PultControl : Interactable
    {
        public enum Kind { Stop, Gas, Advance }

        public const float GasLocalX = -0.20f;     // Retro-Klotz-PC zum Serum-Sprühen
        public const float StopLocalX = 0.62f;     // Großer roter VERNICHTUNG-Pilzknopf
        public const float AdvanceLocalX = 1.22f;  // Einzelner WEITER-Hebel

        [SerializeField] Kind kind;
        [SerializeField] Transform pressCap;

        float pressTimer;
        Vector3 capBasePos;
        bool hasBasePos;
        Chamber cachedChamber;
        Chamber GetChamber() => cachedChamber != null ? cachedChamber : (cachedChamber = Object.FindAnyObjectByType<Chamber>());

        public Kind Control => kind;
        public override string Key => "pult." + kind;

        public void Setup(Kind k, Transform cap = null)
        {
            kind = k;
            pressCap = cap;
        }

        void Awake()
        {
            if (pressCap != null)
            {
                capBasePos = pressCap.localPosition;
                hasBasePos = true;
            }
        }

        void LateUpdate()
        {
            if (pressCap == null || pressTimer <= 0f) return;
            if (!hasBasePos) { capBasePos = pressCap.localPosition; hasBasePos = true; }
            pressTimer = Mathf.Max(0f, pressTimer - Time.deltaTime);
            float dip = Mathf.Sin((pressTimer / 0.28f) * Mathf.PI) * 0.045f;
            pressCap.localPosition = capBasePos + new Vector3(0f, -dip, 0f);
        }

        float LocalX => kind == Kind.Stop ? StopLocalX : kind == Kind.Gas ? GasLocalX : AdvanceLocalX;
        public override Vector3 FocusWorldPos => transform.TransformPoint(new Vector3(LocalX, 1.15f, -0.04f));

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || Layout == null) return false;
            if (!InAbsZone(p, Cfg.layout.pultZone)) return false;
            score = Mathf.Abs(p.x - (Layout.x + LocalX));
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var chamber = GetChamber();
            var s = State;
            var cfg = Cfg;
            var st = chamber != null ? chamber.State : AnimalState.Empty;
            var hold = cfg.interaction.hold;

            switch (kind)
            {
                case Kind.Stop:
                    if (s.contaminated)
                    {
                        canUse = s.cleanTimer <= 0f;
                        text = s.cleanTimer > 0f
                            ? Texts.Format("ui.pult.cleaning", ("sec", Mathf.CeilToInt(s.cleanTimer)))
                            : Texts.Get("ui.prompts.pultClean");
                        holdTime = canUse ? hold.pult : DisabledHold;
                    }
                    else
                    {
                        canUse = st == AnimalState.Ok || st == AnimalState.Unstable;
                        text = Texts.Get(canUse ? "ui.prompts.pultStop" : "ui.prompts.pultStopEmpty");
                        holdTime = canUse ? hold.lever : DisabledHold;
                    }
                    return;

                case Kind.Gas:
                {
                    bool inChamber = st == AnimalState.Ok || st == AnimalState.Unstable;
                    bool hasTank = s.pultTank != null;
                    canUse = inChamber && hasTank && !s.contaminated && s.blackoutTimer <= 0f;
                    if (!inChamber) text = Texts.Get("ui.prompts.pultGasNoAnimal");
                    else if (!hasTank) text = Texts.Get("ui.prompts.pultGasNoSerum");
                    else text = Texts.Format("ui.prompts.pultGas", ("name", SerumTexts.Name(s.pultTank, cfg, Texts, s)));
                    holdTime = canUse ? hold.lever : DisabledHold;
                    return;
                }

                default: // Advance (Weiter)
                    if (s.contaminated)
                    {
                        canUse = s.cleanTimer <= 0f;
                        text = s.cleanTimer > 0f
                            ? Texts.Format("ui.pult.cleaning", ("sec", Mathf.CeilToInt(s.cleanTimer)))
                            : Texts.Get("ui.prompts.pultClean");
                        holdTime = canUse ? hold.pult : DisabledHold;
                    }
                    else
                    {
                        canUse = (st == AnimalState.Ok || st == AnimalState.Unstable) && !s.beltBroken && s.blackoutTimer <= 0f;
                        text = Texts.Get(canUse ? "ui.prompts.pultAdvance" : "ui.prompts.pultAdvanceDisabled");
                        holdTime = canUse ? hold.lever : DisabledHold;
                    }
                    return;
            }
        }

        public override void Execute()
        {
            var chamber = GetChamber();
            if (chamber == null) return;
            var s = State;

            switch (kind)
            {
                case Kind.Stop:
                    pressTimer = 0.28f;
                    AudioService.Instance?.Play("latch", 0.72f, 0.9f);
                    if (s.contaminated) chamber.Clean().Report(GM);
                    else chamber.NotStop().Report(GM);
                    break;

                case Kind.Gas:
                    if (s.pultTank != null && chamber.SprayPultTank().Report(GM))
                    {
                        AudioService.Instance?.Play("latch", 1.25f, 0.75f);
                        EventBus.RaiseLeverPulled(0);
                    }
                    break;

                default:
                    if (s.contaminated) chamber.Clean().Report(GM);
                    else if (chamber.SendToProcessing().Report(GM))
                        EventBus.RaiseLeverPulled(2);
                    break;
            }
        }
    }
}
