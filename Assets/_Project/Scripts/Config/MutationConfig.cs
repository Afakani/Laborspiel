using System;

namespace PlanErfuellt
{
    /// <summary>Eine sichtbare Laune der Natur am Tier (D232).</summary>
    [Serializable]
    public class MutationConfig
    {
        /// <summary>Kurzname; Teile am Modell in AnimalMutations, Name in Texte_de.json unter mutations</summary>
        public string id;
        /// <summary>cow, hen oder both</summary>
        public string animal;
        /// <summary>Nur eine Mutation je Gruppe gleichzeitig (leer = frei)</summary>
        public string group;
        /// <summary>Nötige Dosis Wachstum im Tier</summary>
        public int minA;
        /// <summary>Nötige Dosis Laktation im Tier</summary>
        public int minB;
        /// <summary>Nötige Dosis Stabilität im Tier</summary>
        public int minC;
        /// <summary>Gewicht beim Auslosen</summary>
        public float weight;
    }
}
