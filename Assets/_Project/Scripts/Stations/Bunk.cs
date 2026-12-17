namespace PlanErfuellt
{
    /// <summary>Stockbett im Schlafraum: mit erfülltem Plan die Schicht früher beenden (RoomLogic.Sleep) oder Einführung abschließen (D212).</summary>
    public class Bunk : Interactable
    {
        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            if (TutorialLogic.IsStep(State, Cfg, "sleep"))
            {
                canUse = true;
                text = Texts.Get("ui.prompts.bedTutorial");
                holdTime = Cfg.interaction.hold.bed;
                return;
            }
            canUse = State.quota != null && State.quota.met;
            text = Texts.Get(canUse ? "ui.prompts.bed" : "ui.prompts.bedNotMet");
            holdTime = canUse ? Cfg.interaction.hold.bed : DisabledHold;
        }

        public override void Execute()
        {
            if (TutorialLogic.IsStep(State, Cfg, "sleep"))
            {
                EventBus.RaiseStation("bed");
                if (DayCycle.Instance != null) DayCycle.Instance.FinishTutorialAndStartDay1();
                return;
            }
            if (!RoomLogic.Sleep(State).Report(GM)) return;
            GM.Toast("ui.toasts.bedEarly", ToastKind.Good);
            EventBus.RaiseStation("bed");
        }
    }
}
