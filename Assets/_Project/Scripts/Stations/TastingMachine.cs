using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Verkostungsautomat (D201): Eigenes Serum aus dem gewählten Inventar-Slot selbst verkosten!
    /// Löst je nach Mischung (A = Wachstum, B = Laktation, C = Stabilisator, bis 4×4) lustige Ego-Effekte aus
    /// (Größe, Verlangsamung, Kotzen, Regenbogen-Bildschirm). Ab Plan 1 frei nutzbar.
    /// </summary>
    public class TastingMachine : Interactable
    {
        public override InteractAction Action => InteractAction.Carry;

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var serum = PultTankLogic.SelectedSerum(State);
            if (serum == null)
            {
                text = "Verkostung – Serum-Tank im Inventar wählen (1–6)";
                canUse = false;
                holdTime = DisabledHold;
                return;
            }
            string formula = serum.IsUltimate ? serum.ultimateId : $"{serum.dose.A}-{serum.dose.B}-{serum.dose.C}";
            text = $"Serum selbst verkosten ({formula})";
            canUse = true;
            holdTime = Cfg.interaction.hold.tasting;
        }

        public override void Execute()
        {
            var serum = PultTankLogic.SelectedSerum(State);
            if (serum == null) return;
            // Tank aus dem Inventar verbrauchen (im Kreativ-Modus bleibt der Tank erhalten)
            if (!State.creativeMode && State.selectedSerum >= 0 && State.selectedSerum < State.serums.Count)
                State.serums.RemoveAt(State.selectedSerum);

            var fx = SerumTastingLogic.Evaluate(serum);
            PlayerSerumEffects.Instance?.Apply(fx);

            var kind = fx.ultimate || fx.soberCure ? ToastKind.Good
                : fx.neutralized ? ToastKind.Info
                : fx.effB >= 2 ? ToastKind.Bad
                : ToastKind.Info;
            EventBus.RaiseToast(fx.toast, kind);
            EventBus.RaiseStation("tasting");
        }
    }
}
