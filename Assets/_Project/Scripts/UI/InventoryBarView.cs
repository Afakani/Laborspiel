using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// 6-Slot-Inventarleiste unten mittig im HUD (D172): zeigt getragene Serum-Tanks mit Farbe und Formel.
    /// Auswahl über Tasten 1–6 oder Mausrad. Nur im laufenden Spiel sichtbar.
    /// </summary>
    public class InventoryBarView : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Image[] frames = new Image[6];
        [SerializeField] Image[] swatches = new Image[6];
        [SerializeField] TMP_Text[] labels = new TMP_Text[6];
        [SerializeField] Image clipboardFrame;

        static readonly Color SelectedFrame = new Color(1f, 0.82f, 0.29f, 1f);
        static readonly Color NormalFrame = new Color(0.28f, 0.31f, 0.28f, 0.9f);
        static readonly Color EmptySwatch = new Color(0.12f, 0.13f, 0.12f, 0.45f);

        int lastSelected = -1;
        int lastCount = -1;
        bool dirty = true;

        public void Setup(GameObject barRoot, Image[] slotFrames, Image[] slotSwatches, TMP_Text[] slotLabels, Image clipFrame = null)
        {
            root = barRoot;
            frames = slotFrames;
            swatches = slotSwatches;
            labels = slotLabels;
            clipboardFrame = clipFrame;
        }

        void OnEnable()
        {
            EventBus.SerumRackChanged += MarkDirty;
            dirty = true;
        }

        void OnDisable() => EventBus.SerumRackChanged -= MarkDirty;

        void MarkDirty() => dirty = true;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || root == null) return;
            var dc = DayCycle.Instance;
            bool show = dc == null || dc.Mode == DayMode.Play;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;

            var s = gm.State;
            if (gm.PlayerControlEnabled)
            {
                var kb = Keyboard.current;
                // Im Verhör gehören die Zahlentasten den Antworten
                if (kb != null && s.inspection?.question == null && !InspectorActs.JustAnswered)
                {
                    if (kb.digit1Key.wasPressedThisFrame) Select(s, 0);
                    else if (kb.digit2Key.wasPressedThisFrame) Select(s, 1);
                    else if (kb.digit3Key.wasPressedThisFrame) Select(s, 2);
                    else if (kb.digit4Key.wasPressedThisFrame) Select(s, 3);
                    else if (kb.digit5Key.wasPressedThisFrame) Select(s, 4);
                    else if (kb.digit6Key.wasPressedThisFrame) Select(s, 5);
                }
                var mouse = Mouse.current;
                if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (scroll > 0.1f) { PultTankLogic.ScrollSlot(s, -1); dirty = true; }
                    else if (scroll < -0.1f) { PultTankLogic.ScrollSlot(s, 1); dirty = true; }
                }
            }

            if (dirty || lastSelected != s.selectedSerum || lastCount != s.serums.Count)
                Refresh(gm);
            if (clipboardFrame != null)
                clipboardFrame.color = ClipboardView.IsRaised ? SelectedFrame : NormalFrame;
        }

        void Select(GameState s, int idx)
        {
            PultTankLogic.SelectSlot(s, idx);
            dirty = true;
        }

        void Refresh(GameManager gm)
        {
            dirty = false;
            var s = gm.State;
            var cfg = gm.Config;
            lastSelected = s.selectedSerum;
            lastCount = s.serums.Count;

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null) continue;
                bool active = i == s.selectedSerum;
                frames[i].color = active ? SelectedFrame : NormalFrame;
                if (i < s.serums.Count)
                {
                    var serum = s.serums[i];
                    swatches[i].color = SerumTexts.Color(serum, cfg);
                    string tag = serum.IsUltimate ? "ULT" : serum.dose.Key;
                    if (serum.IsConcentrated) tag += "+";
                    if (serum.frozen) tag += "*";
                    labels[i].text = tag;
                }
                else
                {
                    swatches[i].color = EmptySwatch;
                    labels[i].text = "";
                }
            }
        }
    }
}
