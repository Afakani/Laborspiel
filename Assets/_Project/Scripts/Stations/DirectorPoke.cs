using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Easter Egg (D227): Oben auf dem Geländer kann man den Direktor per Linksklick anboxen/ärgern.
    /// 1. &amp; 2. Mal: Er brüllt wütend, läuft knallrot an und Wut steigt stark.
    /// 3. Mal: Er ruft sofort persönlich die Stasi!
    /// </summary>
    public class DirectorPoke : Interactable
    {
        static readonly string[] Lines =
        {
            "GENOSSE! HÄNDE WEG VON DER PARTEIFÜHRUNG!",
            "NOCH EINMAL UND ICH RUFE PERSÖNLICH DIE STASI!",
            "DAS WAR'S! STASI! AB NACH SIBIRIEN!"
        };

        UpperDirectorController ctrl;
        int pokeCount;
        float cooldown;

        public override string Key => "director.poke";
        public override InteractAction Action => InteractAction.Use;
        public override Vector3 FocusWorldPos => transform.position + Vector3.up * 1.45f;

        void Awake()
        {
            ctrl = GetComponent<UpperDirectorController>();
        }

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
        }

        public void ResetPokes() => pokeCount = 0;

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || State == null) return false;
            var dc = DayCycle.Instance;
            if (dc != null && dc.Mode != DayMode.Play) return false;
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc == null) return false;
            // Nur wenn der Spieler oben auf dem Geländer nahe am Direktor steht
            if (Mathf.Abs(fpc.transform.position.y - transform.position.y) > 1.8f) return false;
            float dist = Vector3.Distance(fpc.transform.position, transform.position);
            if (dist > 3.0f) return false;
            score = dist * 0.5f;
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            canUse = cooldown <= 0f;
            text = pokeCount == 0
                ? "Direktor anboxen (riskant!)"
                : pokeCount == 1
                    ? "Direktor NOCHMAL anboxen (sehr riskant!)"
                    : "Direktor zum 3. Mal anboxen (STASI-GEFAHR!)";
            holdTime = 0f;
        }

        public override void Execute()
        {
            if (cooldown > 0f) return;
            cooldown = 1.2f;
            var s = State;
            var cfg = Cfg;
            int idx = Mathf.Clamp(pokeCount, 0, Lines.Length - 1);
            pokeCount++;

            if (ctrl != null) ctrl.OnPoked();
            AudioService.Instance?.Play("director_grunt", 1.15f + idx * 0.08f, 1.0f);
            EventBus.RaiseDirectorSpeak(Lines[idx]);

            if (pokeCount >= 3 && !s.creativeMode)
            {
                s.AddAnger(cfg.anger.max, cfg);
                EventBus.RaiseDirectorRageArrest();
                return;
            }

            float angerGain = pokeCount == 1 ? 15f : 22f;
            if (!s.creativeMode) s.AddAnger(angerGain, cfg);
            EventBus.RaiseToast(pokeCount == 1 ? "Direktor ist empört! (+15 Wut)" : "Direktor kocht vor Wut! Noch einmal und die Stasi kommt!", ToastKind.Bad);
        }
    }
}
