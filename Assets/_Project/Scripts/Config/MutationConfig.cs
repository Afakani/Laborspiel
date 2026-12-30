using System;

namespace PlanErfuellt
{
    /// <summary>Eine sichtbare Veränderung am Tier (D235).</summary>
    [Serializable]
    public class MutationConfig
    {
        /// <summary>Kurzname; Teile am Modell in AnimalMutations, Name in Texte_de.json unter mutations</summary>
        public string id;
        /// <summary>cow, hen oder both</summary>
        public string animal;
        /// <summary>Nur eine Mutation je Gruppe gleichzeitig, spätere Einträge gehen vor (leer = frei)</summary>
        public string group;
        /// <summary>Nötige Dosis Wachstum im Tier</summary>
        public int minA;
        /// <summary>Nötige Dosis Laktation im Tier</summary>
        public int minB;
        /// <summary>Nötige Dosis Stabilität im Tier</summary>
        public int minC;
        /// <summary>Größe auf der höchsten Stufe (1 = wächst nicht weiter)</summary>
        public float grow;
        /// <summary>Wird ausgelost statt fest zur Dosis zu gehören</summary>
        public bool surprise;
        /// <summary>Gewicht beim Auslosen der Überraschung</summary>
        public float weight;
    }
}
