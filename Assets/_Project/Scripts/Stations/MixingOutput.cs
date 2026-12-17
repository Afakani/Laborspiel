using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Auslass der Mischstation: Das fertige Serum wird aus dem Kessel auf die Ablage geworfen und liegt dort,
    /// bis man es (E halten) entnimmt. Erst dann steckt es im Regal; bis dahin ist Mischen gesperrt.
    /// Zielwahl wie bei den Hebeln über den seitlichen Abstand zur Ablage.
    /// </summary>
    public class MixingOutput : Interactable
    {
        public override string Key => "mixing.output";
        public override InteractAction Action => InteractAction.Use;
        public override Vector3 FocusWorldPos => transform.TransformPoint(new Vector3(MixingControls.OutputX, 1.48f, -0.35f));

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = Mathf.Abs(p.x - (Layout.x + MixingControls.OutputX));
            return State.mixOutput != null && !MixingStation.IsRackMode(State, Cfg) && MixingStation.InZone(Cfg, p);
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var s = State;
            canUse = MixingLogic.CanTakeOutput(s, Cfg);
            string name = s.mixOutput != null ? SerumTexts.Name(s.mixOutput, Cfg, Texts, s) : "";
            text = Texts.Format(canUse ? "ui.prompts.takeSerum" : "ui.prompts.takeSerumFull", ("name", name));
            holdTime = canUse ? Cfg.interaction.hold.mixStart : DisabledHold;
        }

        public override void Execute()
        {
            if (!MixingLogic.TakeOutput(State, Cfg).Report(GM)) return;
            // Aufgenommenen Tank automatisch im Inventar auswählen, damit man ihn sofort in der Hand sieht (D208)
            if (State.serums.Count > 0) State.selectedSerum = State.serums.Count - 1;
            EventBus.RaiseSerumRackChanged();
            if (AudioService.Instance != null) AudioService.Instance.Play("ding", 0.6f);
        }
    }
}
