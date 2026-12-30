using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Easter Egg (D227/D228): Oben auf dem Laufsteg kann man den Direktor schlagen. Die Faust fliegt, er kippt um, liegt
    /// benommen da und rappelt sich auf. Erst dann kommen Spruch und Wut; beim dritten Mal ruft er die Stasi.
    /// </summary>
    public class DirectorPoke : Interactable
    {
        const string Key0 = "ui.directorPunch.";
        const float Reach = 2.4f;

        int ArrestAt => Cfg.anger.punchArrestAt;

        UpperDirectorController ctrl;
        FirstPersonController player;
        ViewModelHands hands;
        int hits;
        GameState hitState;
        bool swinging, reactionPending;

        public override string Key => "director.poke";
        public override InteractAction Action => InteractAction.Use;
        public override Vector3 FocusWorldPos => transform.position + Vector3.up * 1.6f;

        void Awake() => ctrl = GetComponent<UpperDirectorController>();

        void Update()
        {
            if (!reactionPending || ctrl.IsDown) return;
            reactionPending = false;
            // Endet die Schicht, während er liegt, verfällt die Reaktion
            var dc = DayCycle.Instance;
            if (dc == null || dc.Mode == DayMode.Play) React();
        }

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || State == null || swinging || ctrl.IsDown || ctrl.OnStairs) return false;
            var dc = DayCycle.Instance;
            if (dc != null && dc.Mode != DayMode.Play) return false;
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (player == null) return false;
            // Nur auf gleicher Höhe und in Armreichweite
            if (Mathf.Abs(player.transform.position.y - transform.position.y) > 1.8f) return false;
            float dist = Vector3.Distance(player.transform.position, transform.position);
            if (dist > Reach) return false;
            score = dist * 0.5f;
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            canUse = !swinging && !ctrl.IsDown;
            ResetForNewGame();
            text = Texts.Get(Key0 + "prompts[" + Mathf.Clamp(hits, 0, ArrestAt - 1) + "]");
            holdTime = 0f;
        }

        public override void Execute()
        {
            if (swinging || ctrl.IsDown) return;
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (player == null) return;
            if (hands == null) hands = FindAnyObjectByType<ViewModelHands>();
            swinging = true;
            AudioService.Instance?.Play("whoosh", 1.3f, 0.6f);
            if (hands != null) hands.Punch(OnHit);
            else OnHit();
        }

        void OnHit()
        {
            swinging = false;
            ResetForNewGame();
            hits++;
            reactionPending = true;
            ctrl.KnockDown(player.transform.position);
            AudioService.Instance?.Play("stamp", 0.75f, 1f);
            AudioService.Instance?.Play("director_grunt", 1.35f, 1f);
        }

        /// <summary>Neues Spiel: Die alten Schläge sind vergessen.</summary>
        void ResetForNewGame()
        {
            if (hitState == State) return;
            hitState = State;
            hits = 0;
        }

        /// <summary>Er steht wieder: Spruch, sichtbarer Wutanfall und beim letzten Schlag die Stasi (in jedem Spielmodus, D231).</summary>
        void React()
        {
            var cfg = Cfg;
            EventBus.RaiseDirectorSpeak(Texts.Get(Key0 + "lines[" + Mathf.Clamp(hits - 1, 0, ArrestAt - 1) + "]"));
            if (hits >= ArrestAt)
            {
                hits = 0;
                State.AddAnger(cfg.anger.max, cfg);
                DayCycle.Instance?.CallStasi();
                return;
            }
            float gain = hits == 1 ? cfg.anger.punchFirst : cfg.anger.punchSecond;
            State.AddAnger(gain, cfg);
            ctrl.StartFury(cfg.anger.punchFurySec);
            EventBus.RaiseToast(hits == 1 ? Texts.Format(Key0 + "toastFirst", ("n", gain)) : Texts.Get(Key0 + "toastSecond"), ToastKind.Bad);
        }
    }
}
