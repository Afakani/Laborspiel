using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Reine Logik für die 6-Slot-Inventarleiste und den physischen Serum-Tank-Steckplatz am Pult (D172).
    /// Keine Unity-Szenenabhängigkeit, voll per EditMode-Tests abgedeckt.
    /// </summary>
    public static class PultTankLogic
    {
        public const int SlotCount = 6;

        /// <summary>Gibt das aktuell gewählte Serum im Inventar zurück oder null, wenn der Slot leer ist.</summary>
        public static Serum SelectedSerum(GameState s)
        {
            if (s == null || s.selectedSerum < 0 || s.selectedSerum >= s.serums.Count) return null;
            return s.serums[s.selectedSerum];
        }

        /// <summary>Wählt einen Inventar-Slot (0..SlotCount-1).</summary>
        public static void SelectSlot(GameState s, int slot)
        {
            if (s == null) return;
            s.selectedSerum = Mathf.Clamp(slot, 0, SlotCount - 1);
        }

        /// <summary>Wechselt den gewählten Slot per Mausrad (+1/-1, umlaufend).</summary>
        public static void ScrollSlot(GameState s, int delta)
        {
            if (s == null || delta == 0) return;
            int next = (s.selectedSerum + delta) % SlotCount;
            if (next < 0) next += SlotCount;
            s.selectedSerum = next;
        }

        /// <summary>Kann der aktuell gewählte Tank ins Pult eingesetzt werden?</summary>
        public static bool CanInsert(GameState s) => s != null && s.pultTank == null && SelectedSerum(s) != null;

        /// <summary>Kann der eingesetzte Pult-Tank zurück ins Inventar genommen werden?</summary>
        public static bool CanRemove(GameState s, GameConfig cfg)
        {
            int max = cfg != null ? cfg.mixing.rackSize : SlotCount;
            return s != null && s.pultTank != null && s.serums.Count < max;
        }

        /// <summary>Setzt das gewählte Serum aus dem Inventar in den Pult-Steckplatz ein.</summary>
        public static bool TryInsertSelected(GameState s)
        {
            if (!CanInsert(s)) return false;
            s.pultTank = s.serums[s.selectedSerum];
            s.serums.RemoveAt(s.selectedSerum);
            if (s.serums.Count > 0 && s.selectedSerum >= s.serums.Count)
                s.selectedSerum = s.serums.Count - 1;
            return true;
        }

        /// <summary>Entnimmt den eingesetzten Pult-Tank zurück ins Inventar.</summary>
        public static bool TryRemoveToInventory(GameState s, GameConfig cfg)
        {
            if (!CanRemove(s, cfg)) return false;
            s.serums.Add(s.pultTank);
            s.pultTank = null;
            s.selectedSerum = s.serums.Count - 1;
            return true;
        }
    }
}
