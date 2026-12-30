using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Pipette neben der Kaviardose auf dem Schreibtisch (D242): Serum in den Kaviar mischen. Der Direktor mutiert, das Serum bleibt.</summary>
    public class DirectorSpice : Interactable
    {
        const float Reach = 2.2f;

        public override string Key => "desk.spice";
        public override Vector3 FocusWorldPos => transform.position;

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || State == null || State.levelMode || State.planIdx + 1 < Cfg.directorActs.laterFromPlan) return false;
            // Spielerposition kommt in Prototyp-Koordinaten (z gespiegelt)
            float d = Vector2.Distance(p, new Vector2(transform.position.x, -transform.position.z));
            if (d > Reach) return false;
            score = d;
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var acts = FindAnyObjectByType<DirectorActs>();
            bool busy = acts != null && acts.Spiced;
            canUse = !busy && State.caviar > 0 && State.serums.Count > 0;
            text = Texts.Get(busy ? "ui.prompts.spiceBusy" : State.caviar <= 0 ? "ui.prompts.deskNone" : State.serums.Count == 0 ? "ui.prompts.spiceNoSerum" : "ui.prompts.spice");
            holdTime = canUse ? Cfg.interaction.hold.desk : DisabledHold;
        }

        public override void Execute()
        {
            var dose = State.serums.Count > 0 ? State.serums[Mathf.Clamp(State.selectedSerum, 0, State.serums.Count - 1)].dose : Dose.Zero;
            if (!WishLogic.SpiceCaviar(State, Cfg, Random.value, out bool caught).Report(GM)) return;
            var director = FindAnyObjectByType<Director>();
            var ctrl = FindAnyObjectByType<UpperDirectorController>();
            if (caught)
            {
                GM.Toast("ui.toasts.spiceCaught", ToastKind.Bad, ("n", Mathf.RoundToInt(Cfg.directorActs.spiceAnger)));
                if (director != null) director.SayAny("director.spiceCaught");
                if (ctrl != null) ctrl.StartFury(Cfg.anger.punchFurySec);
            }
            else
            {
                GM.Toast("ui.toasts.spiceOk", ToastKind.Good, ("n", Mathf.RoundToInt(Cfg.sideRooms.desk.angerReduce)));
                if (director != null) director.SayAny("director.spiceEat");
                if (ctrl != null) ctrl.CelebrateCaviar();
                FindAnyObjectByType<DirectorActs>()?.Spice(dose);
            }
            EventBus.RaiseStation("desk");
        }
    }
}
