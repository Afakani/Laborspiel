using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Mischstation (GDD 6.2), Regal-Teil: Während einer Kontrolle mit verdächtigem (oder abgedecktem) Regal
    /// kann man das Serum-Regal abdecken/aufdecken (GDD 9). Das Mischen selbst machen die MixingLever
    /// (3 Hebel, MISCHEN-Knopf, Reset); außerhalb der Kontrolle ist diese Komponente kein Ziel.
    /// </summary>
    public class MixingStation : Interactable
    {
        /// <summary>Gilt gerade der Regal-Modus (Kontrolle läuft, Regal verdächtig oder schon abgedeckt)?</summary>
        public static bool IsRackMode(GameState s, GameConfig cfg) =>
            s.inspection != null && (s.rackHidden || InspectionLogic.RackSuspicious(s, cfg));

        /// <summary>Liegt der Punkt (Prototyp-Koordinaten) vor der Mischstation?</summary>
        public static bool InZone(GameConfig cfg, Vector2 p)
        {
            var z = cfg.interaction.mixingZone;
            return p.x >= z.xMin && p.x < z.xMax && p.y >= z.zMin && p.y < z.zMax;
        }

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = Mathf.Abs(p.x - Layout.x);
            return IsRackMode(State, Cfg) && InZone(Cfg, p);
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            canUse = true;
            text = Texts.Get(State.rackHidden ? "ui.prompts.rackShow" : "ui.prompts.rackHide");
            holdTime = Cfg.interaction.hold.rackHide;
        }

        public override void Execute()
        {
            State.rackHidden = !State.rackHidden;
            GM.Toast(State.rackHidden ? "ui.toasts.rackHidden" : "ui.toasts.rackOpen", State.rackHidden ? ToastKind.Good : ToastKind.Info);
        }
    }
}
