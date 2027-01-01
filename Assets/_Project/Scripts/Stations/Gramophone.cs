using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Grammophon als Propaganda-Radio (D154/D204): Kurbel halten → echte Schellack-Platte (Titel in radio.records, D262) für musicSec
    /// mit Anlauf-/Ausleier-Effekt, kurzes Klicken wechselt die Platte, dazu alle lineEverySec eine Durchsage.
    /// </summary>
    public class Gramophone : Interactable
    {
        System.Collections.Generic.IReadOnlyList<string> TrackNames => Texts.GetList("radio.records");

        float lineTimer;
        int trackIdx;

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            if (StationLogic.MusicPlaying(State))
            {
                string next = TrackNames[(trackIdx + 1) % TrackNames.Count];
                text = Texts.Format("ui.prompts.gramophoneSwap", ("name", next), ("sec", Mathf.CeilToInt(State.musicLeft)));
                canUse = true;
                holdTime = 0.12f;
                return;
            }
            text = $"{Texts.Get("ui.prompts.gramophoneCrank")} ({TrackNames[trackIdx]})";
            canUse = true;
            holdTime = Cfg.machinesFixed.gramophone.crankSec;
        }

        public override void Execute()
        {
            bool wasPlaying = StationLogic.MusicPlaying(State);
            if (wasPlaying)
            {
                trackIdx = (trackIdx + 1) % TrackNames.Count;
                State.musicLeft = Cfg.machinesFixed.gramophone.musicSec;
                AudioService.Instance?.SetGramophoneTrack(trackIdx, true);
                EventBus.RaiseToast(Texts.Format("ui.toasts.gramophoneSwapped", ("name", TrackNames[trackIdx])), ToastKind.Info);
                EventBus.RaiseStation("gramophone");
                return;
            }
            if (!StationLogic.Crank(State, Cfg).Report(GM)) return;
            AudioService.Instance?.SetGramophoneTrack(trackIdx, true);
            EventBus.RaiseToast(Texts.Format("ui.toasts.gramophonePlays", ("name", TrackNames[trackIdx])), ToastKind.Good);
            lineTimer = 0f;
            EventBus.RaiseStation("gramophone");
            if (Random.value < Cfg.machinesFixed.gramophone.directorCommentChance)
            {
                var director = FindAnyObjectByType<Director>();
                if (director != null) director.SayAny("director.gramophone");
                lineTimer = Cfg.machinesFixed.gramophone.lineEverySec * 0.5f;
            }
        }

        /// <summary>Durchsagen, solange die Musik läuft.</summary>
        void Update()
        {
            var gm = GM;
            if (gm == null || !StationLogic.MusicPlaying(gm.State)) return;
            lineTimer -= gm.Clock.DeltaTime;
            if (lineTimer > 0f) return;
            lineTimer = gm.Config.machinesFixed.gramophone.lineEverySec;
            EventBus.RaiseRadioSpeak(gm.Texts.Pick("radio.lines"));
        }
    }
}
