using System;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lochkarte am Mischprüfer (auf Wunsch, D197): Nach jedem Mischen stanzt der PC die Dosis auf eine Karte, die aus
    /// dem Schlitz ragt. Am PC Linksklick halten schiebt sie ein und stellt die Hebel auf die letzte Mischung; gemischt
    /// wird erst mit MISCHEN, verbraucht wird nichts. Zielwahl wie bei den Hebeln über den seitlichen Abstand.
    /// </summary>
    public class MixingRecipeCard : Interactable
    {
        /// <summary>Karte wurde eingelesen (für die Einschub-Animation am PC).</summary>
        public static event Action Recalled;

        public override string Key => "mixing.recipeCard";

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = Mathf.Abs(p.x - (Layout.x + MixingControls.TerminalX));
            return State.lastMix.HasValue && !MixingStation.IsRackMode(State, Cfg) && MixingStation.InZone(Cfg, p);
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var s = State;
            var d = s.lastMix ?? Dose.Zero;
            canUse = MixingLogic.CanRecall(s);
            string key = canUse ? "ui.prompts.mixRecall"
                : s.mix.Key == d.Key ? "ui.prompts.mixRecallSet"
                : s.mixOutput != null ? "ui.prompts.mixRecallOutput"
                : MixingLogic.IsMixing(s) ? "ui.prompts.mixRecallBusy"
                : "ui.prompts.mixRecallShort";
            text = Texts.Format(key, ("a", d.A), ("b", d.B), ("c", d.C));
            holdTime = canUse ? Cfg.interaction.hold.mixRecall : DisabledHold;
        }

        public override void Execute()
        {
            if (!MixingLogic.TryRecall(State, Cfg).Report(GM)) return;
            Recalled?.Invoke();
            if (AudioService.Instance != null) AudioService.Instance.Play("click", 1.1f);
        }
    }
}
