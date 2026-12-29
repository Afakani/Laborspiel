using System;

namespace PlanErfuellt
{
    /// <summary>Kleidungsstück des Direktors mit wählbaren Farben (Texte ui.wardrobe.parts.<id>).</summary>
    [Serializable]
    public class OutfitPartConfig
    {
        /// <summary>cap, coat, pants, trim</summary>
        public string id;
        /// <summary>Farben als #RRGGBB, die erste ist die Dienstuniform</summary>
        public string[] colors = new string[0];
    }
}
