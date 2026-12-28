using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Wählt das Ziel mit der kleinsten Wertung in Reichweite (wie Prototyp pickTarget) und führt
    /// die Aktion aus, wenn die Leertaste lange genug gehalten wurde. Danach muss man loslassen.
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        IInteractable current;
        Transform camTf;
        string holdKey;
        float held;
        bool holding, consumed;

        void Start()
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) camTf = cam.transform;
            else if (Camera.main != null) camTf = Camera.main.transform;
        }

        /// <summary>Aktuelles Ziel oder null.</summary>
        public IInteractable Current => current;
        /// <summary>Eingabeart des aktuellen Ziels (Linksklick oder F).</summary>
        public InteractAction CurrentAction => current != null ? current.Action : InteractAction.Use;
        public string PromptText { get; private set; }
        public bool CanUse { get; private set; }
        /// <summary>Minispiel aktiv: nicht laufen oder springen (D218).</summary>
        public bool MovementLocked => current is Interactable i && i.LocksPlayer;
        /// <summary>Fortschritt des Haltebalkens 0..1.</summary>
        public float Progress { get; private set; }
        /// <summary>Wird gerade eine mögliche Aktion gehalten (für die Hände)?</summary>
        public bool IsHoldingActive => holding && !consumed && current != null && CanUse;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.PlayerControlEnabled)
            {
                Clear();
                holding = false;
                return;
            }

            var pos = transform.position;
            current = PickTarget(new Vector2(pos.x, -pos.z));
            if (current == null)
            {
                Clear();
            }
            else
            {
                current.GetPrompt(out var text, out var ok, out var hold);
                PromptText = text;
                CanUse = ok;

                // Alles einheitlich mit Linksklick bedienen/aufheben/einsetzen (F bleibt Fallback für Tests, D207)
                bool pressed = InputReader.UseHeld || InputReader.InteractHeld;
                if (pressed) holding = true;
                else
                {
                    holding = false;
                    consumed = false;
                }

                if (holding && ok && !consumed)
                {
                    if (holdKey != current.Key)
                    {
                        holdKey = current.Key;
                        held = 0f;
                    }
                    held += gm.Clock.DeltaTime;
                    if (hold <= 0.02f || held >= hold)
                    {
                        current.Execute();
                        consumed = true;
                        held = 0f;
                    }
                }
                else held = 0f;

                Progress = ok && holding && !consumed && hold > 0.05f ? Mathf.Clamp01(held / hold) : 0f;
            }
        }

        IInteractable PickTarget(Vector2 p)
        {
            IInteractable best = null;
            float bestScore = float.MaxValue;
            var list = Interactable.All;
            bool hasCam = camTf != null;
            Vector3 camPos = hasCam ? camTf.position : Vector3.zero;
            Vector3 camFwd = hasCam ? camTf.forward : Vector3.forward;

            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (!LevelLogic.StationOn(item.Key)) continue;
                if (!item.TryGetScore(p, out var s)) continue;
                if (item.LocksPlayer) return item;

                // Fadenkreuz-Blickrichtung stark gewichten, damit man exakt das trifft, worauf man zielt (D207)
                if (hasCam)
                {
                    Vector3 to = item.FocusWorldPos - camPos;
                    float dist = to.magnitude;
                    if (dist > 0.05f)
                    {
                        float dot = Vector3.Dot(camFwd, to / dist);
                        // Ziele unter dem Fadenkreuz (dot ~ 1) gewinnen klar; Ziele hinter dem Rücken werden stark abgewertet
                        s = s * 0.35f + (1f - dot) * 4.5f;
                        if (dot < 0.25f) s += 4f;
                    }
                }
                if (s < bestScore)
                {
                    bestScore = s;
                    best = item;
                }
            }
            return best;
        }

        void Clear()
        {
            current = null;
            PromptText = null;
            CanUse = false;
            Progress = 0f;
            held = 0f;
        }
    }
}
