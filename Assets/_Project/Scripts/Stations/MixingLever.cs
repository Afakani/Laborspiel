using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Lage der Bedienelemente an der Mischstation (lokales x). Gleiche Werte für Modell und Zielwahl.</summary>
    public static class MixingControls
    {
        /// <summary>Hebel A-17, B-08, C-04: stehen direkt vor ihren Tanks (gleiches x wie die Tanks)</summary>
        public static readonly float[] LeverX = { -1.0f, -0.2f, 0.6f };
        public const float StartX = 1.3f;
        public const float ResetX = -1.7f;
        /// <summary>Mischprüfer-PC mit dem Lochkarten-Schlitz (Rezeptkarte der letzten Mischung)</summary>
        public const float TerminalX = 3.15f;
        /// <summary>Ablage am Kessel, auf der das fertige Serum liegt</summary>
        public const float OutputX = 2.62f;
        /// <summary>Lampen pro Hebel (= mixing.sliderMax)</summary>
        public const int LampsPerLever = 8;
    }

    /// <summary>
    /// Bedienelement der Mischstation (ersetzt das frühere Panel): Hebel 0..2 geben +1 Dosis, der Knopf
    /// MISCHEN startet, RESET stellt alle Hebel zurück. Zielwahl wie bei den übrigen Stationen über den
    /// seitlichen Abstand: Wer vor dem Hebel A steht, bedient A.
    /// </summary>
    public class MixingLever : Interactable
    {
        public enum Kind { Lever, Start, Reset }

        [SerializeField] Kind kind;
        [SerializeField] int index;

        public Kind Control => kind;
        public int Index => index;

        public override string Key => "mixing." + kind + index;

        public void Setup(Kind k, int i)
        {
            kind = k;
            index = i;
        }

        float LocalX => kind == Kind.Lever ? MixingControls.LeverX[index] : kind == Kind.Start ? MixingControls.StartX : MixingControls.ResetX;
        public override Vector3 FocusWorldPos => transform.TransformPoint(new Vector3(LocalX, 1.08f, -0.15f));

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = Mathf.Abs(p.x - (Layout.x + LocalX));
            return !MixingStation.IsRackMode(State, Cfg) && MixingStation.InZone(Cfg, p);
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var s = State;
            var cfg = Cfg;
            var hold = cfg.interaction.hold;
            switch (kind)
            {
                case Kind.Lever:
                {
                    var sub = cfg.substances[index];
                    int n = s.mix[index];
                    canUse = n < MixingLogic.MaxDose(s, cfg, index);
                    text = Texts.Format(canUse ? "ui.prompts.lever" : "ui.prompts.leverFull",
                        ("name", sub.displayName.ToUpperInvariant()), ("code", sub.code), ("n", n), ("max", MixingLogic.MaxDose(s, cfg, index)));
                    holdTime = canUse ? hold.lever : DisabledHold;
                    return;
                }
                case Kind.Start:
                    canUse = MixingLogic.CanMix(s, cfg);
                    if (MixingLogic.IsMixing(s)) text = Texts.Format("ui.mixing.mixing", ("sec", Mathf.CeilToInt(s.mixTimer)));
                    else if (s.mixOutput != null) text = Texts.Get("ui.prompts.mixOutputPending");
                    else text = Texts.Get(s.mix.Total == 0 ? "ui.prompts.mixStartEmpty" : "ui.prompts.mixStart");
                    holdTime = canUse ? hold.mixStart : DisabledHold;
                    return;
                default:
                    canUse = s.mix.Total > 0;
                    text = Texts.Get("ui.prompts.mixReset");
                    holdTime = canUse ? hold.mixReset : DisabledHold;
                    return;
            }
        }

        public override void Execute()
        {
            switch (kind)
            {
                case Kind.Lever:
                    if (MixingLogic.TryAddDose(State, Cfg, index).Report(GM) && AudioService.Instance != null)
                        AudioService.Instance.Play("crank", 0.5f);
                    break;
                case Kind.Start:
                    MixingSystem.StartMix();
                    break;
                default:
                    MixingLogic.ResetDoses(State);
                    break;
            }
        }
    }
}
