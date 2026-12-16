using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Physischer Klon-Knopf direkt an der Klon-Station links am Band (D171): Kuh oder Huhn per Linksklick klonen.
    /// Zielwahl über den seitlichen Abstand zum jeweiligen Knopf.
    /// </summary>
    public class CloneButton : Interactable
    {
        public const float CowLocalX = -0.45f;
        public const float HenLocalX = 0.45f;

        [SerializeField] AnimalKind kind;
        [SerializeField] Transform cap;

        Vector3 capBase;
        float pressTimer;

        public override string Key => kind == AnimalKind.Cow ? "clone.cow" : "clone.hen";

        public void Setup(AnimalKind animalKind, Transform buttonCap = null)
        {
            kind = animalKind;
            cap = buttonCap;
        }

        void Start()
        {
            if (cap != null) capBase = cap.localPosition;
        }

        void LateUpdate()
        {
            if (cap == null || pressTimer <= 0f) return;
            var gm = GM;
            if (gm == null) return;
            pressTimer = Mathf.Max(0f, pressTimer - gm.Clock.DeltaTime);
            float t = pressTimer / 0.25f;
            cap.localPosition = capBase + Vector3.down * (0.045f * Mathf.Sin(t * Mathf.PI));
        }

        float LocalX => kind == AnimalKind.Cow ? CowLocalX : HenLocalX;
        public override Vector3 FocusWorldPos => transform.TransformPoint(new Vector3(LocalX, 1.02f, -0.72f));

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || Layout == null) return false;
            // Spieler steht vor der Klon-Station (vor dem Förderband)
            if (Mathf.Abs(p.x - Layout.x) > 2.2f || p.y < 0.6f || p.y > 4.2f) return false;
            score = Mathf.Abs(p.x - (Layout.x + LocalX));
            return true;
        }

        Chamber cachedChamber;
        Chamber GetChamber() => cachedChamber != null ? cachedChamber : (cachedChamber = Object.FindAnyObjectByType<Chamber>());

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var chamber = GetChamber();
            var s = State;
            var cfg = Cfg;
            // Im normalen Modus (nicht Kreativ/Level): Plan 1 erst nur Kuh, Hühner ab Plan 2 (D178)
            if (kind == AnimalKind.Hen && !s.creativeMode && !s.levelMode && s.planIdx < 1)
            {
                canUse = false;
                text = Texts.Get("ui.prompts.cloneHenLocked");
                holdTime = DisabledHold;
                return;
            }
            float cost = OrderLogic.CloneCost(cfg, kind);
            bool ready = chamber != null && chamber.State == AnimalState.Empty && !s.beltBroken && !s.contaminated && s.blackoutTimer <= 0f;
            canUse = ready && s.Money >= cost;

            string key = kind == AnimalKind.Cow ? "ui.prompts.cloneCow" : "ui.prompts.cloneHen";
            if (!ready && chamber != null && chamber.State != AnimalState.Empty)
                text = Texts.Get("ui.prompts.cloneBusy");
            else if (s.contaminated)
                text = Texts.Get("ui.prompts.chamberContaminated");
            else if (s.beltBroken)
                text = Texts.Get("ui.errors.beltBrokenRepair");
            else if (s.Money < cost)
                text = Texts.Format("ui.prompts.cloneNoMoney", ("cost", Mathf.RoundToInt(cost)));
            else
                text = Texts.Format(key, ("cost", Mathf.RoundToInt(cost)));

            holdTime = canUse ? cfg.interaction.hold.lever : DisabledHold;
        }

        public override void Execute()
        {
            var chamber = GetChamber();
            if (chamber == null) return;
            if (chamber.Clone(kind).Report(GM))
            {
                pressTimer = 0.25f;
                if (AudioService.Instance != null) AudioService.Instance.Play("latch", 0.7f);
            }
        }
    }
}
